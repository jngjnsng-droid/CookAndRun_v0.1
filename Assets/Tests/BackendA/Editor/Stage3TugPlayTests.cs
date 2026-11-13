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
    [UnityTearDown] public IEnumerator Exit(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator NormalFirstPassHeldWinExistingBagAndRoundTrip(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return Journey(false);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator PracticeFirstPassHeldWinExistingBagAndImmediateGameOver(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return Journey(true);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator PoleHoldUsesActualPoleContact(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return TerrainJourney(ThiefClimbKind.Pole);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator WallHoldStandsOnActualWallTop(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return TerrainJourney(ThiefClimbKind.Wall);yield return new ExitPlayMode();}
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
    static IEnumerator Until(Func<bool> ready){float end=Time.realtimeSinceStartup+45;while(!ready() && Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(ready(),"실제 배달 씬 대기 시간 초과");}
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
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            System.IO.Directory.CreateDirectory("UserSettings/Stage3ChaseReview");System.IO.File.WriteAllBytes("UserSettings/Stage3ChaseReview/"+name+".png",image.EncodeToPNG());Object.Destroy(image);
        } finally {
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}
            Object.Destroy(target);
        }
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
        Assert.AreEqual(encounterTime,flow.Session.RemainingSeconds,.001);Assert.AreEqual(0,flow.Session.CompletedOrders,"배달 전에 최초 통과로 발동");
        Assert.IsFalse(c.playerMovement.enabled);double time=flow.Session.RemainingSeconds;
        for(int i=0;i<30;i++)yield return null;Assert.Less(run.Tug.Gauge,50,"F 유지로 점수 증가 없음");Assert.AreEqual(time,flow.Session.RemainingSeconds,.001);
        Capture(practice?"PracticeTug":"NormalTug");
        flow.SetPaused(true);double gauge=run.Tug.Gauge;for(int i=0;i<10;i++)yield return null;Assert.AreEqual(gauge,run.Tug.Gauge,.001);flow.SetPaused(false);
        // 실제 입력 장치의 release/press를 프레임별로 전달한다.
        for(int i=0;i<40 && run.Tug.Active;i++) {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));yield return null;
            if(run.Tug.Active)foreach(var actor in c.GetComponentsInChildren<SpriteRenderer>())
                if(actor.name=="광장 도둑" || actor.name=="가방을 지키는 배달원")Assert.AreEqual(512,actor.sprite.rect.x,"우세해도 힘든 표정 셀 유지");
        }
        Assert.AreEqual("너, 누구야?",run.hud.transform.Find("배달 가방 쟁탈 안내/F 안내").GetComponent<UnityEngine.UI.Text>().text);
        foreach(string clip in new[]{"stage3-question","stage3-resistance","stage3-reveal"}) {
            var voice=Resources.Load<AudioClip>("Audio/CookAndRun/"+clip);Assert.IsNotNull(voice);Assert.Greater(voice.length,.5f);
        }
        float questionAt=Time.time;
        Capture(practice?"PracticeSpyQuestion":"NormalSpyQuestion");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        while(Time.time-questionAt<2.3f){Assert.IsFalse(run.Tug.IdentityRevealed,"실랑이가 끝나기 전에 모자가 벗겨지지 않는다.");yield return null;}
        StringAssert.Contains("모자 건드리지 마",run.hud.transform.Find("배달 가방 쟁탈 안내/F 안내").GetComponent<UnityEngine.UI.Text>().text);
        Capture(practice?"PracticeSpyStruggle":"NormalSpyStruggle");
        yield return Until(()=>run.Tug.IdentityRevealed);
        Assert.GreaterOrEqual(Time.time-questionAt,4.4f);
        Assert.IsTrue(c.GetComponent<Stage3TugView>().IsShowing);Assert.IsFalse(c.playerMovement.enabled);
        Assert.IsTrue(c.transform.Find("벗겨진 검은 비니").GetComponent<SpriteRenderer>().enabled);
        Capture(practice?"PracticeSpyLift":"NormalSpyLift");
        CollectionAssert.AreEqual(bags,run.Batch.Delivery.BagIds);Assert.AreEqual(time,flow.Session.RemainingSeconds,.001);
        flow.SetPaused(true);var revealPose=c.transform.Find("가방을 지키는 배달원").GetComponent<SpriteRenderer>().sprite;
        for(int i=0;i<10;i++)yield return null;
        Assert.AreSame(revealPose,c.transform.Find("가방을 지키는 배달원").GetComponent<SpriteRenderer>().sprite);flow.SetPaused(false);
        for(int i=0;i<85;i++) {
            if(run.hud.transform.Find("배달 가방 쟁탈 안내/F 안내").GetComponent<UnityEngine.UI.Text>().text.Contains("수상한 주문")) {
                var cap=c.transform.Find("벗겨진 검은 비니").GetComponent<SpriteRenderer>();
                var thief=c.transform.Find("광장 도둑").GetComponent<SpriteRenderer>();
                Assert.IsFalse(cap.bounds.Intersects(thief.bounds),"정체 확인 대사 중 벗긴 모자가 도둑을 가리지 않는다.");
            }
            yield return null;
        }
        Capture(practice?"PracticeSpyReveal":"NormalSpyReveal");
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
        Assert.AreEqual(2.5f,c.firstPerson.Stage3ReadingSeconds);float began=Time.time;
        yield return Until(()=>c.firstPerson.Phase!=DeliveryPresentationPhase.Reacting);
        Assert.That(Time.time-began,Is.InRange(2.4f,2.8f),"대사 반응은 2~3초 뒤 문 닫기로 이어진다");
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
