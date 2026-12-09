using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using CookAndRun.Audio;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
public sealed class Stage3TugPlayTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3TugPlayTests),63);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage3TugPlayTests));
    [UnityTearDown] public IEnumerator Exit(){GameplayLoadingBridge.SceneLoader=null;if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator NormalFirstPassHeldWinExistingBagAndRoundTrip(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return Journey(false);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator PracticeFirstPassHeldWinExistingBagAndImmediateGameOver(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return Journey(true);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator PoleHoldUsesActualPoleContact(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return TerrainJourney(ThiefClimbKind.Pole);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator WallHoldStandsOnActualWallTop(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return TerrainJourney(ThiefClimbKind.Wall);yield return new ExitPlayMode();}
    [UnityTest]
    public IEnumerator ChaseKeepsFinalRunFramesMovingWhileOrdersAreBlocked()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();
        foreach(var frame in StudioTestSteps.Frames(ChaseRunJourney()))yield return frame;
        yield return new ExitPlayMode();
    }
    static IEnumerator ChaseRunJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        yield return Load("Stage3_Delivery_Practice");
        var flow=GameFlowController.EnsureExists();
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && flow.CanAcceptActions);
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        yield return null;yield return null;
        float plaza=Mathf.Lerp(c.doors[1].position.x,c.doors[2].position.x,.52f);
        c.player.position=new Vector3(plaza,c.player.position.y,0);
        yield return Until(()=>run.Tug.Phase==ThiefEncounterPhase.Chasing);
        Assert.IsFalse(flow.CanAcceptActions,"도둑 추격 중 주문 입력은 금지");
        var presentation=c.player.GetComponent<CourierRunPresentation>();
        Assert.IsNotNull(presentation);
        var chase=c.GetComponent<Stage3TugView>();
        // 실제 키보드 입력 없는 자동 검사에서는 이동 입력 갱신이 매 프레임 정지 포즈를 덮지 않게 한다.
        // 추격 상태·표시·일시정지는 실제 씬 코드를 실행하고 달리기 입력 상태만 고정한다.
        typeof(Stage3TugView).GetField("movementEnabled",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(chase,false);
        c.playerMovement.enabled=false;
        var frames=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<1800 && frames.Count<6;i++)
        {
            c.playerAnimator.SetBool("isWalking",true);c.playerAnimator.SetFloat("SpeedY",1);
            c.playerAnimator.Play("Run",0,.2f);c.playerAnimator.Update(0);
            chase.SendMessage("LateUpdate");
            presentation.SetMovementSpeed(7);presentation.SendMessage("LateUpdate");
            Assert.IsTrue(presentation.IsUsingRunFrames);
            frames.Add(presentation.RunRenderer.sprite.name);
            Assert.AreSame(c.player.GetComponent<SpriteRenderer>().sprite.texture,presentation.RunRenderer.sprite.texture,"옷만 기존 텍스처");
            yield return null;
        }
        Assert.AreEqual(6,frames.Count,"실제 추격 씬에서도 결승의 6컷 전체 재생");
        GameplayLoadingBridge.SceneLoader=null;
    }
    static IEnumerator TerrainJourney(ThiefClimbKind kind)
    {
        Time.captureFramerate=60;Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        yield return Load("Stage3_Delivery_Practice");var flow=GameFlowController.EnsureExists();
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && flow.CanAcceptActions);yield return null;yield return null;
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var map=Camera.main.GetComponent<Stage1CameraFollow>().map;
        float ground=c.player.GetComponent<SpriteRenderer>().bounds.min.y+c.player.GetComponent<SpriteRenderer>().bounds.size.y*.12f;
        double x=map.bounds.min.x+map.bounds.size.x*(kind==ThiefClimbKind.Pole?813:1105)/2172;
        double height=map.bounds.max.y-map.bounds.size.y*(kind==ThiefClimbKind.Pole?395:433)/724-ground;
        Assert.IsTrue(flow.ConfigureStage3Climbs(run.AttemptToken,new[]{new ThiefClimbSpot(x,height,kind)}));
        float plaza=Mathf.Lerp(c.doors[1].position.x,c.doors[2].position.x,.52f);c.player.position=new Vector3(plaza,c.player.position.y,0);
        yield return Until(()=>run.Tug.Phase==ThiefEncounterPhase.Chasing);
        flow.TickStage3Encounter(run.AttemptToken,.01,run.Tug.ThiefX,false);flow.TickStage3Encounter(run.AttemptToken,.7,500,false);
        c.playerBody.simulated=false;c.player.position=new Vector3(500,c.player.position.y,0);c.playerBody.linearVelocity=Vector2.zero;
        yield return Until(()=>run.Tug.ClimbPhase==ThiefClimbPhase.Ascending);
        c.player.position=new Vector3((float)x,c.player.position.y,0);yield return null;yield return null;
        if(kind==ThiefClimbKind.Pole)Capture("PoleAscending");
        var climbingFrames=new System.Collections.Generic.HashSet<Sprite>();
        while(run.Tug.ClimbPhase==ThiefClimbPhase.Ascending){climbingFrames.Add(c.transform.Find("광장 도둑").GetComponent<SpriteRenderer>().sprite);yield return null;}
        if(kind==ThiefClimbKind.Pole)Assert.GreaterOrEqual(climbingFrames.Count,3,"전봇대는 손을 바꾸어 오르는 연속 포즈");
        yield return Until(()=>run.Tug.ClimbPhase==ThiefClimbPhase.Holding);
        Assert.AreEqual(kind,run.Tug.ClimbKind);Assert.AreEqual(height,run.Tug.JumpHeight,.001);
        c.player.position=new Vector3((float)x,c.player.position.y,0);yield return null;yield return null;
        Capture(kind==ThiefClimbKind.Pole?"PoleHold":"WallHold");
        flow.SetPaused(true);double held=run.Tug.ClimbSeconds;for(int i=0;i<10;i++)yield return null;Assert.AreEqual(held,run.Tug.ClimbSeconds);flow.SetPaused(false);
        if(kind==ThiefClimbKind.Wall) {
            yield return Until(()=>run.Tug.ClimbPhase==ThiefClimbPhase.Descending && run.Tug.ClimbSeconds>.25);
            Assert.IsTrue(run.Tug.IsJumping);Assert.Greater(Mathf.Abs((float)(run.Tug.ThiefX-x)),1);Capture("WallEscape");
        }
        Time.captureFramerate=0;
    }
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready){float end=Time.realtimeSinceStartup+45;while(!ready() && Time.realtimeSinceStartup<end){TutorialTestActions.ClickBriefingIfVisible();yield return null;}Assert.IsTrue(ready(),"실제 배달 씬 대기 시간 초과");}
    static IEnumerator Catch(Stage1DeliveryController c,Stage1Run run)
    {
        yield return Until(()=>run.Tug.Phase==ThiefEncounterPhase.Surprised);
        var reactionFrames=new System.Collections.Generic.HashSet<Sprite>();bool reactionCaptured=false,riseCaptured=false;
        while(run.Tug.Phase==ThiefEncounterPhase.Surprised) {
            var actor=c.transform.Find("가방을 지키는 배달원").GetComponent<SpriteRenderer>();reactionFrames.Add(actor.sprite);
            if(run.Tug.PhaseSeconds>=.46 && !reactionCaptured){Capture(run.practiceMode?"PracticeSurprise":"NormalSurprise");reactionCaptured=true;Assert.IsNotNull(run.hud.transform.Find("가방 탈취 말풍선").GetComponent<UnityEngine.UI.Image>().sprite);}
            if(run.Tug.PhaseSeconds>=1.74 && !riseCaptured){Capture(run.practiceMode?"PracticeGetUp":"NormalGetUp");riseCaptured=true;}
            yield return null;
        }
        Assert.GreaterOrEqual(reactionFrames.Count,14,"휘청임·착지·버티기·일어서기가 연속 포즈로 재생된다");
        yield return Until(()=>run.Tug.Phase==ThiefEncounterPhase.Chasing);
        // 실제 기존 Run 클립의 원본 프레임으로 시각 연결을 확인한다. 별도 달리기 그림은 사용하지 않는다.
        c.playerAnimator.Play("Run",0,.2f);c.playerAnimator.Update(0);
        c.GetComponent<Stage3TugView>().SendMessage("LateUpdate");
        c.player.GetComponent<DeliveryCharacterPresentation>()?.RefreshPresentation();
        Capture(run.practiceMode?"PracticeChase":"NormalChase");
        Assert.IsFalse(run.Tug.Active,"추격 시작만으로 줄다리기 시작 금지");
        Assert.IsTrue(c.player.GetComponent<SpriteRenderer>().enabled,"추격에 원래 캐릭터 Renderer 사용");
        bool jumped=false;
        for(int i=0;i<1800 && !run.Tug.Active;i++) {
            c.player.position=new Vector3(Mathf.MoveTowards(c.player.position.x,(float)run.Tug.ThiefX,10f/60),c.player.position.y,0);yield return null;
            if(run.Tug.IsJumping && run.Tug.JumpHeight>1.6 && !jumped){Capture(run.practiceMode?"PracticeJump":"NormalJump");jumped=true;}
        }
        Assert.IsTrue(jumped,"가까워지면 머리 위로 뛰어넘어 회피");
        Assert.IsTrue(run.Tug.Active,"실제로 따라잡은 뒤 줄다리기 시작");
    }
    internal static void Capture(string name,int width=1280,int height=720)
    {
        var camera=Camera.main;var target=new RenderTexture(width,height,24);
        var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas && c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
        var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        try {
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;}
            camera.targetTexture=target;Canvas.ForceUpdateCanvases();
            foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None))hud.RefreshResponsiveLayout();
            foreach(var hud in Object.FindObjectsByType<CookAndRun.Cooking.BurgerAssemblyHud>(FindObjectsSortMode.None))hud.SendMessage("LateUpdate");
            foreach(var view in Object.FindObjectsByType<TutorialDeliveryView>(FindObjectsSortMode.None))view.SendMessage("LateUpdate");
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            System.IO.Directory.CreateDirectory("UserSettings/Stage3ChaseReview");System.IO.File.WriteAllBytes("UserSettings/Stage3ChaseReview/"+name+".png",image.EncodeToPNG());Object.Destroy(image);
        } finally {
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}
            Canvas.ForceUpdateCanvases();
            foreach(var view in Object.FindObjectsByType<TutorialDeliveryView>(FindObjectsSortMode.None))view.SendMessage("LateUpdate");
            Object.Destroy(target);
        }
    }
    static int RenderCourierHeight(SpriteRenderer source)
    {
        var actor=new GameObject("Courier proportion validation");actor.layer=31;actor.transform.position=new Vector3(10000,10000,0);actor.transform.localScale=source.transform.localScale;
        var renderer=actor.AddComponent<SpriteRenderer>();renderer.sprite=source.sprite;renderer.sharedMaterial=source.sharedMaterial;
        float height=source.transform.localScale.x*245/140;
        var cameraObject=new GameObject("Courier proportion camera");var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;
        camera.orthographic=true;camera.orthographicSize=height*.7f;camera.aspect=1;camera.cullingMask=1<<31;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.allowHDR=false;
        camera.transform.position=actor.transform.position+new Vector3(0,height*.5f,-10);
        var target=new RenderTexture(320,320,24);camera.targetTexture=target;var previous=RenderTexture.active;
        var texture=new Texture2D(320,320,TextureFormat.RGBA32,false);
        try {
            camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,320,320),0,0);texture.Apply();
            var pixels=texture.GetPixels32();int bottom=320,top=-1;
            if(source.sprite.texture.name=="TugAtlas") {
                var metrics=source.sharedMaterial.GetVector("_Metrics");
                float bodyScale=108/(metrics.z-metrics.y);
                float direction=source.flipX?-1:1;
                int handX=Mathf.RoundToInt(160+(194-metrics.x)*bodyScale*direction/245*320/1.4f);
                int handY=Mathf.RoundToInt(160+((108+(metrics.y-170)*bodyScale)/245-.5f)*320/1.4f);
                Assert.Greater(pixels[handY*320+handX].a,200,"실제 출력 손이 가방 방향으로 반전되어 손 접점과 일치한다.");
            }
            for(int y=0;y<320;y++)for(int x=0;x<320;x++)if(pixels[y*320+x].a>200){bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
            return top-bottom+1;
        } finally {RenderTexture.active=previous;Object.Destroy(actor);Object.Destroy(cameraObject);Object.Destroy(target);Object.Destroy(texture);}
    }
    static IEnumerator Journey(bool practice)
    {
        Application.runInBackground=true;Time.captureFramerate=60;GameplayLoadingBridge.SceneLoader=Load;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        yield return Load(practice?"Stage3_Delivery_Practice":"Stage3_Delivery");
        var flow=GameFlowController.EnsureExists();yield return Until(()=>Stage1Run.Instance!=null && Stage1Run.Instance.Batch!=null && flow.CanAcceptActions);
        yield return null;yield return null;
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        Assert.AreEqual(practice,flow.IsDeliveryPractice);
        if(!practice)foreach(var id in run.Batch.OrderIds)Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="real-"+id,contents=run.Batch.Delivery.ReadOrder(id).expected},run.AttemptToken));
        string[] bags=run.Batch.Delivery.BagIds.ToArray();string[] orders=(string[])run.Batch.OrderIds.Clone();
        var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));yield return null;
        float plaza=Mathf.Lerp(c.doors[1].position.x,c.doors[2].position.x,.52f);
        c.player.position=new Vector3(plaza-1,c.player.position.y,0);yield return null;yield return null;
        Capture(practice?"PracticeBench":"NormalBench");
        c.player.position=new Vector3(plaza,c.player.position.y,0);c.playerBody.linearVelocity=Vector2.zero;
        yield return Until(()=>run.Tug.Encountered);Assert.AreEqual(ThiefEncounterPhase.Snatching,run.Tug.Phase);
        double encounterTime=flow.Session.RemainingSeconds;yield return Catch(c,run);
        Assert.Less(flow.Session.RemainingSeconds,encounterTime);Assert.AreEqual(0,flow.Session.CompletedOrders,"배달 전에 최초 통과로 발동");
        Assert.IsFalse(c.playerMovement.enabled);double time=flow.Session.RemainingSeconds;
        for(int i=0;i<30;i++)yield return null;Assert.Less(run.Tug.Gauge,50,"F 유지로 점수 증가 없음");Assert.Less(flow.Session.RemainingSeconds,time);
        Capture(practice?"PracticeTug":"NormalTug");
        var courier=c.transform.Find("가방을 지키는 배달원").GetComponent<SpriteRenderer>();
        var tugScale=courier.transform.localScale;
        int tugHeight=RenderCourierHeight(courier);
        Assert.That(tugHeight,Is.InRange(224,233),"줄다리기는 원본 245px 키 기준으로 실제 출력된다.");
        flow.SetPaused(true);double gauge=run.Tug.Gauge;for(int i=0;i<10;i++)yield return null;Assert.AreEqual(gauge,run.Tug.Gauge,.001);flow.SetPaused(false);
        // 실제 입력 장치의 release/press를 프레임별로 전달한다.
        for(int i=0;i<40 && run.Tug.Active;i++) {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));yield return null;
            if(run.Tug.Active)foreach(var actor in c.GetComponentsInChildren<SpriteRenderer>())
                if(actor.name=="광장 도둑" || actor.name=="가방을 지키는 배달원")Assert.AreEqual(512,actor.sprite.rect.x,"우세해도 힘든 표정 셀 유지");
        }
        Assert.AreEqual("너, 누구야?",run.hud.transform.Find("배달 가방 쟁탈 안내/F 안내").GetComponent<UnityEngine.UI.Text>().text);
        var bubble=run.hud.transform.Find("가방 탈취 말풍선");
        Assert.IsTrue(bubble.gameObject.activeSelf);Assert.AreEqual("너, 누구야?",bubble.Find("놀람 대사").GetComponent<UnityEngine.UI.Text>().text);
        Assert.IsFalse(run.hud.transform.Find("배달 가방 쟁탈 안내").gameObject.activeSelf,"대사는 기존 말풍선으로 표시한다.");
        foreach(string voice in new[]{"stage3-question","stage3-resistance","stage3-reveal"})Assert.Greater(Resources.Load<AudioClip>("Audio/CookAndRun/"+voice).length,.5f);
        Assert.IsTrue(Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a=>a.clip!=null && a.clip.name=="stage3-question" && a.isPlaying),"질문 말풍선과 캐릭터 음성이 함께 재생된다.");
        Capture(practice?"PracticeSpyQuestion":"NormalSpyQuestion");
        Assert.AreEqual(tugScale,courier.transform.localScale,"줄다리기에서 대사로 전환할 때 전체 배율이 바뀌지 않는다.");
        Assert.That(RenderCourierHeight(courier),Is.InRange(tugHeight-3,tugHeight+3),"실제 출력에서도 전후 키가 튀지 않는다.");
        float questionAt=Time.time;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return new WaitForSeconds(1.1f);
        Assert.IsFalse(run.Tug.IdentityRevealed,"질문을 읽기 전에 모자가 벗겨지지 않는다.");
        yield return Until(()=>bubble.Find("놀람 대사").GetComponent<UnityEngine.UI.Text>().text.Contains("모자 건드리지 마"));
        Assert.GreaterOrEqual(Time.time-questionAt,1.95f,"짧은 질문도 약 2초간 읽을 시간을 준다.");
        var struggleFrames=new System.Collections.Generic.HashSet<Sprite>();
        for(int i=0;i<30;i++){struggleFrames.Add(courier.sprite);Assert.AreEqual(tugScale,courier.transform.localScale);yield return null;}
        Assert.GreaterOrEqual(struggleFrames.Count,2,"팔을 뻗고 버티는 기존 자세를 번갈아 재생한다.");
        Capture(practice?"PracticeHatResistance":"NormalHatResistance");
        yield return Until(()=>run.Tug.IdentityRevealed);
        Assert.Greater(Time.time-questionAt,1.9f,"질문과 짧은 저항 이후에 모자를 벗긴다.");
        Assert.IsTrue(c.GetComponent<Stage3TugView>().IsShowing);Assert.IsFalse(c.playerMovement.enabled);
        Assert.IsTrue(c.transform.Find("벗겨진 검은 비니").GetComponent<SpriteRenderer>().enabled);
        Capture(practice?"PracticeSpyLift":"NormalSpyLift");
        CollectionAssert.AreEqual(bags,run.Batch.Delivery.BagIds);Assert.Less(flow.Session.RemainingSeconds,time);
        flow.SetPaused(true);var revealPose=c.transform.Find("가방을 지키는 배달원").GetComponent<SpriteRenderer>().sprite;
        for(int i=0;i<10;i++)yield return null;
        Assert.AreSame(revealPose,c.transform.Find("가방을 지키는 배달원").GetComponent<SpriteRenderer>().sprite);flow.SetPaused(false);
        for(int i=0;i<85;i++)yield return null;Capture(practice?"PracticeSpyReveal":"NormalSpyReveal");
        yield return Until(()=>!c.GetComponent<Stage3TugView>().IsShowing);
        Assert.IsTrue(run.Tug.Won,$"게이지 {run.Tug.Gauge}, 종료 {run.Ended}");Assert.IsTrue(c.playerMovement.enabled);CollectionAssert.AreEqual(bags,run.Batch.Delivery.BagIds);CollectionAssert.AreEqual(orders,run.Batch.OrderIds);
        if(run.Tug.IsExiting)Capture(practice?"PracticeExit":"NormalExit");
        Assert.IsTrue(run.hud.TimerRect.gameObject.activeSelf);Assert.AreEqual("중앙 타이머",run.hud.TimerRect.name);
        // 승리 뒤 실제 첫 배달의 원래 봉투를 사용한다. 10 또는 12 어느 추첨에도 적용한다.
        int slot=run.Batch.Rooms[0]-101;var order=run.Batch.Delivery.ReadOrder(orders[0]);
        c.player.position=c.doors[slot].position;c.playerBody.linearVelocity=Vector2.zero;yield return null;c.OpenInteraction();yield return null;
        if((order.required&DeliveryAction.Door)!=0)Assert.IsTrue(c.ActivateInteractionSlot(3));
        else {
            Assert.IsTrue(c.ActivateInteractionSlot((order.required&DeliveryAction.Bell)!=0?2:1));
            yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));
        }
        c.SelectBag(bags[0]);c.OpenConfirmation();c.Confirm();
        yield return Until(()=>c.firstPerson.Phase==DeliveryPresentationPhase.Reacting && c.firstPerson.Stage3ReadingSeconds>0);
        float readingSeconds=c.firstPerson.Stage3ReadingSeconds;
        Assert.GreaterOrEqual(readingSeconds,3.5f);float began=Time.time;
        yield return Until(()=>c.firstPerson.Phase!=DeliveryPresentationPhase.Reacting);
        Assert.That(Time.time-began,Is.InRange(readingSeconds-.1f,readingSeconds+.3f),"현관 대사를 읽은 뒤 문 닫기로 이어진다");
        yield return Until(()=>c.ReactionFinished);
        Assert.IsTrue(c.LastResult.Success);Assert.AreEqual(2,run.Batch.Delivery.BagCount);Assert.AreEqual(1,flow.Session.CompletedOrders);
        Assert.AreEqual(order.destinationId,c.PresentationData.order.destinationId);Assert.IsNotNull(GameAudio.ReactionClip(c.CurrentCustomerVoice,true));
        c.AcknowledgeResult();
        if(!practice) {
            Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
            CollectionAssert.AreEqual(orders,run.Batch.OrderIds);Assert.AreEqual(2,run.Batch.Delivery.BagCount);Assert.IsTrue(run.Tug.Won);Assert.IsTrue(run.Tug.IdentityRevealed);
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);
        }
        // 기존 게임 오버/재도전/선택 버튼 경로. 승리 후 명시적 실패를 요청해 새 회차를 만든다.
        Assert.IsTrue(flow.TryFailStage3(run.AttemptToken));yield return null;Assert.IsTrue(run.hud.resultPanel.activeSelf);Assert.IsFalse(flow.Session.LastResult.Passed);
        run.hud.retry.onClick.Invoke();yield return Until(()=>!run.Ended && flow.CanAcceptActions && SceneManager.GetActiveScene().name==(practice?run.DeliveryScene:"Kitchen"));
        if(!practice){Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);}
        c=Object.FindFirstObjectByType<Stage1DeliveryController>();yield return null;yield return null;
        c.player.position=new Vector3(plaza,c.player.position.y,0);yield return Until(()=>run.Tug.Encountered);yield return Catch(c,run);
        // 게이지 0의 실제 진행 경로, 배달 타이머가 남아 있어도 즉시 공통 실패 화면.
        flow.TickStage3Tug(run.AttemptToken,4,false);yield return null;
        Assert.IsTrue(run.Ended);Assert.IsFalse(flow.Session.LastResult.Passed);Assert.IsTrue(run.hud.resultPanel.activeSelf);Assert.IsTrue(run.hud.retry.gameObject.activeSelf);
        run.hud.menu.onClick.Invoke();yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select");
        InputSystem.RemoveDevice(keyboard);
        Time.captureFramerate=0;
    }
}
