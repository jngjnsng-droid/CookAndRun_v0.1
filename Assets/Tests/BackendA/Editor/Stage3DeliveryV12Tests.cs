using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
public sealed class Stage3DeliveryV12Tests
{
    static readonly System.Collections.Generic.List<Color32[]> review=new System.Collections.Generic.List<Color32[]>();
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3DeliveryV12Tests),63);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage3DeliveryV12Tests));
    [UnityTearDown] public IEnumerator Cleanup(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [Test] public void AllDoorsUseEightRegisteredFramesWithoutProjection()
    {
        var art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>("Assets/Sprites/Stage3/Delivery/Stage3DeliveryArt.asset");
        foreach(var h in art.houses) {
            Assert.AreEqual(8,h.doors.Length);Assert.AreEqual(8,h.hinges.Length);Assert.AreEqual(8,h.doorPoseScales.Length);
            StringAssert.Contains("V12/Environment/",AssetDatabase.GetAssetPath(h.doors[0]));
            for(int f=0;f<8;f++)Assert.AreEqual(h.doorScale,h.doorPoseScales[f],.0001f,"한 문짝에는 닫힌 문 기준 배율 하나만 사용");
            Assert.AreEqual(451.5f,h.npcOpaque[0].height*h.npcScale*h.framingScale,.1f,"기존 전신 높이에서 발 기준 5% 확대");
            Assert.AreEqual(h.foot,h.closeFoot,"단일문 발 고정 호환 등록값");
        }
        var gate=art.houses[4];Assert.AreEqual(8,gate.leftDoors.Length);Assert.AreEqual(16,gate.doubleClose.Length);
        StringAssert.Contains("both_open",AssetDatabase.GetAssetPath(gate.background));
        foreach(var name in new[]{"Stage3_Delivery","Stage3_Delivery_Practice"}) {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var c=Object.FindFirstObjectByType<Stage1DeliveryController>();Assert.IsNotNull(c.firstPerson.stage3LeftDoor);
            Assert.AreSame(c.firstPerson,c.view.firstPerson,"저장된 공통 View의 실제 1인칭 참조");
            Assert.IsNull(c.firstPerson.door.GetComponent<DeliveryDoorProjection>());
            Assert.AreEqual(name.EndsWith("Practice"),Object.FindFirstObjectByType<Stage1Run>().practiceMode);
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    }
    [UnityTest] public IEnumerator PracticeInventoryHudSequentialGatesAndSaveIsolation()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Journey();yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        review.Clear();
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();string saved=PlayerPrefs.GetString(PlayerProgressStore.DefaultKey);
        yield return Load("Stage3_Delivery_Practice");yield return Until(()=>Stage1Run.Instance?.Batch!=null && flow.CanAcceptActions);
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var p=c.firstPerson;
        Assert.IsTrue(flow.IsDeliveryPractice);Assert.AreEqual(3,run.Batch.Delivery.BagCount);Assert.AreEqual("Stage3_Delivery_Practice",run.DeliveryScene);
        run.EnsureStarted();Assert.AreEqual(3,run.Batch.Delivery.BagCount,"재진입/초기화 중복 공급 없음");
        SetDoorFixture(run);yield return TutorialTestActions.FinishStage3Encounter();
        for(int i=0;i<5;i++) {
            c.player.position=c.doors[i].position;c.playerBody.linearVelocity=Vector2.zero;yield return null;c.OpenInteraction();yield return null;yield return null;
            var details=run.hud.ordersPanel.transform.Find("OrderViewport/Details");
            if(i==2 || i==3)Assert.IsFalse(run.hud.ordersPanel.activeSelf,"주문 없는 현관은 카드 전체 숨김");
            else {Assert.IsTrue(run.hud.ordersPanel.activeSelf);StringAssert.Contains(run.Address(i)+"번지",details.Find("Destination").GetComponent<Text>().text);Assert.IsNotNull(details.Find("FoodIcon_0"));Assert.IsNull(details.Find("CookingHeading"));Assert.IsNull(details.Find("SpecialRequest"));Assert.IsNotNull(details.Find("DeliveryHeading"));}
            Assert.AreEqual(0,run.hud.HeaderRect.GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(0,c.view.receiptButton.GetComponent<CanvasGroup>().alpha);
            var root=(RectTransform)c.view.transform;var orderRect=DeliveryUiLayout.Bounds(run.hud.ordersPanel.transform as RectTransform,root);
            Assert.IsFalse(orderRect.Overlaps(DeliveryUiLayout.Bounds(c.view.actionArea.transform as RectTransform,root)),"주문과 버튼 분리");
            Assert.Greater(orderRect.width,orderRect.height,"요청과 배달 조건이 보이는 확장 주문 카드");
            Assert.IsTrue(c.ActivateInteractionSlot(i==4?2:1));
            Assert.AreEqual(DeliveryCustomerState.Emerging,c.CustomerState);
            Assert.IsFalse(c.view.actionArea.activeSelf,"Input hidden during opening");
            yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);yield return null;yield return null;
            Assert.AreEqual(7,p.RightDoorFrame);Assert.IsTrue(p.npc.gameObject.activeSelf);
            var body=OpaqueBounds(p.npc,p.composition);
            Assert.GreaterOrEqual(body.yMin,p.stage3Art.houses[i].npcOpening.yMin-1,"Feet clear the NPC clip");
            if(i<4) {
                var leaf=OpaqueBounds(p.door,p.composition);
                Assert.Less(body.xMax,leaf.xMin+2,"Waiting body clears the open door");
            }
            if(run.hud.ordersPanel.activeSelf)Assert.IsFalse(orderRect.Overlaps(p.Stage3FaceBounds(root)),"큰 주민 얼굴과 주문 카드 분리");
            Assert.IsFalse(DeliveryUiLayout.Bounds((RectTransform)c.view.actionButtons[3].transform,root).Overlaps(p.Stage3FaceBounds(root)),"직접 전달 버튼과 얼굴 분리");
            Assert.Greater(((RectTransform)c.view.actionArea.transform).anchoredPosition.x,0,"Shared menu is lower right");
            Capture(c.view);
            if(i==0){
                Assert.IsTrue(c.ActivateInteractionSlot(1));yield return null;yield return null;
                var window=DeliveryUiLayout.Bounds(c.view.window.transform as RectTransform,root);
                var face=p.Stage3FaceBounds(root);
                Assert.IsFalse(window.Overlaps(face),"가방 창과 실제 NPC 얼굴 분리");Assert.IsFalse(window.Overlaps(orderRect),"가방 창과 주문 카드 분리");
                Assert.Less(window.center.x,0,"Bag and confirmation are lower left");
                c.SelectBag(run.Batch.Delivery.BagIds.First());yield return null;yield return null;
                var contents=DeliveryUiLayout.Bounds(c.view.tooltip.transform as RectTransform,root);
                Assert.Greater(contents.center.x,0,"Contents are lower right");Assert.IsFalse(contents.Overlaps(window));Capture(c.view);
                Assert.IsFalse(contents.Overlaps(p.Stage3FaceBounds(root)),"봉투 내용과 얼굴 분리");
                c.OpenConfirmation();yield return null;yield return null;
                Assert.Less(DeliveryUiLayout.Bounds(c.view.window.transform as RectTransform,root).center.x,0,"Bag and confirmation are lower left");Capture(c.view);
                c.Confirm();bool seen=false;float stop=Time.realtimeSinceStartup+40;
                while(!c.ReactionFinished && Time.realtimeSinceStartup<stop){if(p.Phase==DeliveryPresentationPhase.Turning && p.VisibleNpcFrame==8 && !seen){seen=true;Assert.Less(Vector2.Distance(p.npc.rectTransform.anchoredPosition,p.stage3Art.houses[0].closeFoot),1);}yield return null;}
                Assert.IsTrue(c.ReactionFinished && seen);Assert.IsTrue(c.LastResult.Success);c.AcknowledgeResult();
            }
            c.Close();yield return Until(()=>c.CanStartInteraction);Assert.AreEqual(2,run.Batch.Delivery.BagCount);
        }
        // 비대면 선택창도 같은 배치를 사용한다. 호출 이력은 보존하고 이 검사는 봉투를 소비하지 않는다.
        c.player.position=c.doors[1].position;yield return null;c.OpenInteraction();yield return null;yield return null;
        Assert.IsTrue(run.hud.ordersPanel.activeSelf,"주문 없는 집 이후 현재 주문 카드 복구");
        StringAssert.Contains("12번지",run.hud.ordersPanel.GetComponentInChildren<Stage1OrderBoard>().GetComponentsInChildren<Text>().First(t=>t.name=="Destination").text);
        var stored=run.Batch.Delivery.BagIds.Select(id=>run.Batch.Delivery.ReadBag(id)).ToArray();
        foreach(var bag in stored)Assert.IsTrue(run.Batch.Delivery.RemoveBag(bag.id));yield return null;yield return null;
        Assert.IsTrue(run.hud.ordersPanel.activeSelf,"빈 가방이어도 해당 집 주문은 표시");
        foreach(var bag in stored)Assert.IsTrue(run.Batch.Delivery.AddBag(bag));
        Assert.IsTrue(c.ActivateInteractionSlot(3));c.SelectBag(run.Batch.Delivery.BagIds.First());yield return null;yield return null;
        Capture(c.view);c.Close();yield return Until(()=>c.CanStartInteraction);
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[2]);
        string bagId=run.Batch.Delivery.BagIds.First(id=>DeliveryJudge.Compare(order,run.Batch.Delivery.ReadBag(id).contents,order.required).Count==0);
        var wrong=run.Batch.Delivery.ReadBag(bagId);wrong.contents.burgers[0].ingredients[0].count++;
        wrong.contents.burgers[0].layers.Add(wrong.contents.burgers[0].ingredients[0].id);
        Assert.AreNotEqual(wrong.contents.burgers[0].ingredients[0].count,run.Batch.Delivery.ReadOrder(order.orderId).expected.burgers[0].ingredients[0].count,"깊은 복사");
        Assert.IsTrue(run.Batch.Delivery.RemoveBag(bagId));Assert.IsTrue(run.Batch.Delivery.AddBag(wrong));
        c.player.position=c.doors[4].position;yield return null;c.OpenInteraction();yield return null;
        Assert.IsTrue(c.ActivateInteractionSlot(2));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        Assert.AreEqual(7,p.LeftDoorFrame);Assert.AreEqual(7,p.RightDoorFrame);
        yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));c.SelectBag(bagId);c.OpenConfirmation();c.Confirm();
        bool first=false,second=false,contact1=false,contact2=false;float end=Time.realtimeSinceStartup+40;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<end) {
            if(p.DoubleGatePose>=0) {
                Assert.IsTrue(p.EnvelopeOwnedByNpc);Assert.GreaterOrEqual(p.DoubleGatePose,8,"화난 표정 유지");
                if(p.DoubleGatePose==10){contact1=true;Assert.AreEqual(7,p.RightDoorFrame);}
                if(p.DoubleGatePose==14){contact2=true;Assert.AreEqual(7,p.LeftDoorFrame);Assert.AreEqual(0,p.RightDoorFrame);}
                if(p.RightDoorFrame>0 && p.RightDoorFrame<7){first=true;Assert.AreEqual(7,p.LeftDoorFrame);}
                if(p.LeftDoorFrame>0 && p.LeftDoorFrame<7){second=true;Assert.AreEqual(0,p.RightDoorFrame);}
            }
            yield return null;
        }
        Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(first && second && contact1 && contact2);
        Assert.IsTrue(p.DoorIsClosed);Assert.IsTrue(p.ExitFullyOccluded);Assert.IsFalse(p.npc.gameObject.activeSelf);Assert.IsFalse(p.IsOpen);
        Assert.AreEqual(15,p.DoubleGatePose);Assert.AreEqual(1,run.Batch.Delivery.BagCount);
        Assert.AreEqual(saved,PlayerPrefs.GetString(PlayerProgressStore.DefaultKey),"연습 실패/정산이 저장을 바꾸지 않음");
        Assert.AreEqual(1,run.hud.HeaderRect.GetComponent<CanvasGroup>().alpha);c.AcknowledgeResult();
        for(int i=flow.Session.CompletedOrders;i<3;i++)Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(run.AttemptToken,3,"practice-save-probe-"+i,8000)));
        flow.PublishStage1Settlement();Assert.IsFalse(flow.IsStageClearPending);
        Assert.IsFalse(flow.Session.LastResult.Passed,"연습에서도 앞선 오배달을 성공으로 계산하지 않는다.");
        Assert.AreEqual(2,flow.Session.AccurateOrders);
        yield return null;StringAssert.Contains("연습 결과",run.hud.resultText.text);StringAssert.DoesNotContain("해금되었습니다",run.hud.resultText.text);
        Assert.AreEqual(saved,PlayerPrefs.GetString(PlayerProgressStore.DefaultKey),"연습 마감/보상도 영구 저장 차단");
        WriteReview();
        Assert.IsTrue(flow.ReturnToStageSelection());yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        Assert.IsFalse(flow.IsDeliveryPractice);Assert.AreEqual(saved,PlayerPrefs.GetString(PlayerProgressStore.DefaultKey));
        yield return TutorialTestActions.AcceptStageIntroduction();Assert.IsTrue(flow.TrySelectStage(3));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        Assert.IsFalse(Stage1Run.Instance.practiceMode);Assert.AreEqual(0,Stage1Run.Instance.Batch.Delivery.BagCount);
    }
    [UnityTest] public IEnumerator SuccessfulDoubleGateAlsoKeepsTheSameArmAndClosesBothLeaves()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Success();yield return new ExitPlayMode();
    }
    static IEnumerator Success()
    {
        GameplayLoadingBridge.SceneLoader=Load;yield return Load("Stage3_Delivery_Practice");
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && GameFlowController.Instance.CanAcceptActions);
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        SetDoorFixture(run);yield return TutorialTestActions.FinishStage3Encounter();
        c.player.position=c.doors[4].position;yield return null;c.OpenInteraction();yield return null;
        Assert.IsTrue(c.ActivateInteractionSlot(2));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[2]);string id=run.Batch.Delivery.BagIds.First(b=>DeliveryJudge.Compare(order,run.Batch.Delivery.ReadBag(b).contents,order.required).Count==0);
        yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));c.SelectBag(id);c.OpenConfirmation();c.Confirm();
        yield return Until(()=>c.ReactionFinished);Assert.IsTrue(c.LastResult.Success);Assert.AreEqual(7,c.firstPerson.DoubleGatePose);
        Assert.IsTrue(c.firstPerson.EnvelopeOwnedByNpc);Assert.IsTrue(c.firstPerson.DoorIsClosed);Assert.IsTrue(c.firstPerson.ExitFullyOccluded);
        c.AcknowledgeResult();var previousIds=run.Batch.Delivery.BagIds.ToArray();var flow=GameFlowController.Instance;
        // 300초 대기를 생략하되 마지막 시간 만료와 종료 통지는 실제 Flow LateUpdate를 거친다.
        flow.Session.AdvanceTime(flow.Session.RemainingSeconds-.000001);yield return Until(()=>run.Ended);
        run.Retry();yield return Until(()=>SceneManager.GetActiveScene().name=="Stage3_Delivery_Practice" && flow.CanAcceptActions && run.Batch.Delivery.BagCount==3);
        Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.IsFalse(run.Batch.Delivery.BagIds.Intersect(previousIds).Any(),"새 회차 고유 ID와 정해진 수량만 재공급");
    }
    [UnityTest] public IEnumerator AllFiveEntrancesKeepOneDoorScaleAndStationaryFeetWhileClosing()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return MotionJourney();yield return new ExitPlayMode();
    }
    static IEnumerator MotionJourney()
    {
        review.Clear();GameplayLoadingBridge.SceneLoader=Load;yield return Load("Stage3_Delivery_Practice");
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && GameFlowController.Instance.CanAcceptActions);
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var p=c.firstPerson;
        yield return TutorialTestActions.FinishStage3Encounter();
        for(int pass=0;pass<6;pass++) {
            int i=pass==5?1:pass;bool success=pass==5 || (i!=1 && i!=3);
            var h=p.stage3Art.houses[i];c.player.position=c.doors[i].position;c.playerBody.linearVelocity=Vector2.zero;
            yield return null;c.OpenInteraction();yield return null;yield return null;
            var seen=new System.Collections.Generic.HashSet<int>{0};
            Assert.IsTrue(c.ActivateInteractionSlot(i==4?2:1));
            while(c.CustomerState!=DeliveryCustomerState.Available) {
                seen.Add(p.RightDoorFrame);AssertDoorScale(p.door,h.doorScale);AssertDoorVisible(p.door,p.overlay);
                if(i==4)AssertDoorScale(p.stage3LeftDoor,h.leftPoseScales[0]);
                yield return null;
            }
            seen.Add(7);Assert.AreEqual(8,seen.Count,"모든 열림 키포즈를 실제 재생");yield return null;yield return null;
            Assert.IsFalse(GameObject.Find("광장 도둑").GetComponent<SpriteRenderer>().enabled,"현관 안에서는 바깥 도둑 원화가 겹치지 않는다.");
            var root=(RectTransform)c.view.transform;var body=OpaqueBounds(p.npc,p.composition);
            Assert.GreaterOrEqual(body.yMin,h.npcOpening.yMin-1);Assert.LessOrEqual(body.yMax,h.npcOpening.yMax+1);
            if(i<4)Assert.Less(body.xMax,OpaqueBounds(p.door,p.composition).xMin+2,"확대된 전신과 열린 문 분리");
            if(Stage1Run.Instance.hud.ordersPanel.activeSelf) {
                var card=DeliveryUiLayout.Bounds((RectTransform)Stage1Run.Instance.hud.ordersPanel.transform,root);
                var face=p.Stage3FaceBounds(root);
                if(card.Overlaps(face)){Capture(c.view);WriteReview("OrderFaceOverlap");}
                Assert.IsFalse(card.Overlaps(face),h.address+" 주문="+card+" 얼굴="+face);
            }
            if(pass<5)Capture(c.view);
            c.view.Hide();bool finished=false;var captured=new System.Collections.Generic.HashSet<int>();
            p.StartCoroutine(Play(p.Deliver(PresentationResult(success),"등록 확인"),()=>finished=true));
            float end=Time.realtimeSinceStartup+40;
            while(!finished && Time.realtimeSinceStartup<end) {
                if(p.Phase==DeliveryPresentationPhase.Turning || p.Phase==DeliveryPresentationPhase.ClosingDoor) {
                    Vector2 expected=i<4?h.foot:p.DoubleGatePose%8>=5?h.leftCloseFoot:h.foot;
                    if(p.Phase==DeliveryPresentationPhase.ClosingDoor) {
                        Assert.Less(Vector2.Distance(expected,p.npc.rectTransform.anchoredPosition),.01f,"당기는 동안 발 고정");
                        AssertDoorScale(p.door,h.doorScale);
                        AssertDoorVisible(p.door,p.overlay);if(i==4)AssertDoorVisible(p.stage3LeftDoor,p.overlay);
                        int key=i==4?(p.RightDoorFrame==0?100+p.LeftDoorFrame:p.RightDoorFrame):p.RightDoorFrame;
                        if(i==1) {
                            Assert.AreEqual(success?9:12,p.VisibleNpcFrame,"12번지는 첫 당김 뒤 준비 자세로 되감지 않음");
                            Assert.IsTrue(p.EnvelopeOwnedByNpc);Assert.AreEqual(Vector3.one,p.npc.rectTransform.localScale);
                        }
                        if((i==1 && (key==6 || key==5 || key==3)) || (i==4 && key==100))
                            if(captured.Add(key))Capture(c.view);
                    }
                    if(!success)Assert.GreaterOrEqual(p.VisibleNpcFrame,10,"일반 문 실패 표정도 끝까지 유지");
                }
                yield return null;
            }
            if(!finished || !p.DoorIsClosed || !p.DoorHandleContacted || !p.ExitFullyOccluded)WriteReview("IncompleteMotionReview");
            Assert.IsTrue(finished,h.address+" presentation finished");Assert.IsTrue(p.DoorIsClosed,h.address+" door closed");
            Assert.IsTrue(p.DoorHandleContacted,h.address+" hand contact");Assert.IsTrue(p.ExitFullyOccluded,h.address+" fully occluded");
            c.Close();yield return Until(()=>c.CanStartInteraction);
        }
        WriteReview("DoorMotionReview");
    }
    static void SetDoorFixture(Stage1Run run)
    {
        // 배치/문 애니메이션 검사는 빨간 문·파란 문·양문에 고정한다. 레시피는 최신 원본을 복사한다.
        var data=run.stageData;var profiles=data.NeighborhoodProfiles();
        var batch=new Stage1Batch(37,"door-layout-"+run.AttemptToken);
        Assert.IsTrue(batch.InitializeStage(new[]{profiles[0],profiles[1],profiles[4]},data.addresses));
        typeof(Stage1Run).GetProperty("Batch").SetValue(run,batch);run.SelectedOrder=0;
        for(int i=0;i<3;i++)Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="door-layout-bag-"+i,contents=batch.Delivery.ReadOrder(batch.OrderIds[i]).expected},run.AttemptToken));
        run.NotifyChanged();
    }
    static IEnumerator Play(IEnumerator routine,Action done){yield return routine;done();}
    static void AssertDoorScale(Image image,float expected)
    {
        Assert.AreEqual(expected,image.rectTransform.sizeDelta.x/image.sprite.rect.width,.0001f);
        Assert.AreEqual(expected,image.rectTransform.sizeDelta.y/image.sprite.rect.height,.0001f);
    }
    static void AssertDoorVisible(Image image,GameObject overlay)
    {
        var root=(RectTransform)overlay.transform;var b=OpaqueBounds(image,root);
        Assert.GreaterOrEqual(b.yMin,root.rect.yMin-1,"열린 문 하단을 화면으로 자르지 않음");
        Assert.LessOrEqual(b.yMax,root.rect.yMax+1,"열린 문 상단을 화면으로 자르지 않음");
    }
    static DeliveryResult PresentationResult(bool success)
    {
        var session=new DeliverySession();var meal=new Meal();meal.foods.Add(new Amount("cola","콜라"));
        var order=new DeliveryOrder{orderId="pose",customerId="pose",destinationId="10",expected=meal,required=DeliveryAction.Hand};
        Assert.IsTrue(session.AddOrder(order));var actual=new Meal();actual.foods.Add(new Amount(success?"cola":"fries",success?"콜라":"감자튀김"));
        Assert.IsTrue(session.AddBag(new Bag{id="pose",contents=actual}));
        Assert.IsTrue(session.TryDeliver("pose","pose",DeliveryAction.Hand,session.Revision,true,out var result,out var reason),reason);return result;
    }
    // FullRect 스프라이트의 투명 셀 여백을 문 실루엣으로 오인하지 않도록 실제 표시 알파를 측정한다.
    static Rect OpaqueBounds(Image image,RectTransform root)
    {
        var sprite=image.sprite;var cell=sprite.rect;var pixels=sprite.texture.GetPixels32();
        int x0=(int)cell.width,y0=(int)cell.height,x1=-1,y1=-1;
        for(int y=0;y<cell.height;y++)for(int x=0;x<cell.width;x++)
            if(pixels[((int)cell.y+y)*sprite.texture.width+(int)cell.x+x].a>=128){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);}
        var area=image.rectTransform.rect;var scale=area.size/cell.size;
        var lower=area.min+Vector2.Scale(new Vector2(x0,y0),scale);
        return DeliveryUiLayout.Bounds(image.rectTransform,new Rect(lower,Vector2.Scale(new Vector2(x1-x0+1,y1-y0+1),scale)),root);
    }
    internal static void BeginReview(){review.Clear();}
    internal static void Capture(TutorialDeliveryView view)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null || review.Count>=16)return;
        const int width=640,height=360;var camera=Camera.main;var target=new RenderTexture(width,height,24);var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        var roots=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas && c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var cameras=roots.Select(c=>c.worldCamera).ToArray();var distances=roots.Select(c=>c.planeDistance).ToArray();var scales=roots.Select(c=>c.scaleFactor).ToArray();
        var scalers=roots.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();var enabled=scalers.Select(c=>c!=null && c.enabled).ToArray();
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try {
            camera.targetTexture=target;
            for(int i=0;i<roots.Length;i++){roots[i].renderMode=RenderMode.ScreenSpaceCamera;roots[i].worldCamera=camera;roots[i].planeDistance=1;if(scalers[i]!=null){scalers[i].enabled=false;roots[i].scaleFactor=Mathf.Sqrt(width/scalers[i].referenceResolution.x*height/scalers[i].referenceResolution.y);}}
            Canvas.ForceUpdateCanvases();view.firstPerson.SendMessage("LateUpdate");
            foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None))hud.RefreshResponsiveLayout();
            view.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();
            foreach(var text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))text.SetAllDirty();Canvas.ForceUpdateCanvases();
            camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();review.Add(image.GetPixels32());
        } finally {
            for(int i=0;i<roots.Length;i++){roots[i].renderMode=RenderMode.ScreenSpaceOverlay;roots[i].worldCamera=cameras[i];roots[i].planeDistance=distances[i];roots[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;Object.DestroyImmediate(image);Object.DestroyImmediate(target);
            // 검토 카메라에서 원래 Game View로 돌아온 실제 사각형에 말풍선 배치를 다시 맞춘다.
            Canvas.ForceUpdateCanvases();view.firstPerson.SendMessage("LateUpdate");
            foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None))hud.RefreshResponsiveLayout();
            view.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();
        }
    }
    internal static void WriteReview(string name="UiReview")
    {
        if(review.Count==0)return;int rows=(review.Count+3)/4;var image=new Texture2D(2560,rows*360,TextureFormat.RGB24,false);
        for(int i=0;i<review.Count;i++)image.SetPixels32(i%4*640,(rows-1-i/4)*360,640,360,review[i]);image.Apply();
        System.IO.Directory.CreateDirectory("UserSettings/Stage3SpeechBell");System.IO.File.WriteAllBytes("UserSettings/Stage3SpeechBell/"+name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);review.Clear();
    }
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready){float end=Time.realtimeSinceStartup+40;while(!ready() && Time.realtimeSinceStartup<end){TutorialTestActions.ClickBriefingIfVisible();yield return null;}Assert.IsTrue(ready(),"v1.2 배달 준비 시간 초과");}
}
