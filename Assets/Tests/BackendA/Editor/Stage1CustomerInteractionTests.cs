using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CookAndRun.Audio;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public sealed class Stage1CustomerInteractionTests
{
    [SetUp] public void PreserveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage1CustomerInteractionTests));
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage1CustomerInteractionTests));
    const string Root="Assets/Sprites/stage1/DeliveryInteractionV1/";
    static IEnumerator Load()
    {
        var operation=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Delivery_Practice.unity",new LoadSceneParameters(LoadSceneMode.Single));
        while(!operation.isDone)yield return null;
        yield return Until(()=>Object.FindFirstObjectByType<Stage1DeliveryController>()!=null && Stage1Run.Instance!=null && Stage1Run.Instance.Batch!=null && Stage1Run.Instance.Batch.OrderIds.Length==3);
        yield return null;yield return null;
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+25;
        while(!ready() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(ready(),"표시/입력 종료 제한 시간");
    }
    static void Capture(string name,int width=1280,int height=720)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage1InteractionReview/RevisionCaptures/"+name+".png",width,height});
    }
    [UnityTest] public IEnumerator DoorsAutomaticallyShowOnlyTheirOrdersAndNeverReceipts()
    {
        yield return new EnterPlayMode();yield return Load();
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;
        c.playerBody.simulated=false;
        Assert.IsFalse(c.view.receiptButton.gameObject.activeSelf);
        Assert.IsFalse(run.hud.ordersPanel.activeSelf);
        Assert.IsTrue(run.hud.orders.gameObject.activeInHierarchy,"배달 이동 중 왼쪽 위 요청사항 버튼 유지");
        int selection=run.SelectedOrder;double seconds=GameFlowController.Instance.Session.RemainingSeconds;
        run.hud.orders.onClick.Invoke();yield return null;yield return null;
        Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy);Assert.IsTrue(run.hud.ordersClose.gameObject.activeSelf);
        var tabs=run.hud.ordersPanel.transform.Find("Orders");Assert.IsTrue(tabs.gameObject.activeSelf);
        var buttons=tabs.GetComponentsInChildren<UnityEngine.UI.Button>();Assert.AreEqual(3,buttons.Length);
        buttons[2].onClick.Invoke();yield return null;
        Assert.AreEqual(selection,run.SelectedOrder,"조회 탭은 실제 전달 주문을 바꾸지 않는다");
        yield return new WaitForSecondsRealtime(.12f);
        Assert.Less(GameFlowController.Instance.Session.RemainingSeconds,seconds,"수동 주문 조회 중 시간 진행");
        Capture("ManualDeliveryRequests",960,540);
        run.hud.CloseOrders();yield return null;yield return null;
        Assert.IsFalse(run.hud.ordersPanel.activeSelf);Assert.IsTrue(run.hud.orders.gameObject.activeSelf);
        // 수동 주문 선택 없이 다섯 집을 왕복하고 직전 집의 표시가 남지 않는지 확인한다.
        foreach(int room in new[]{105,102,104,101,103,105}) {
            c.player.position=c.doors[room-101].position;yield return null;yield return null;
            c.OpenInteraction();yield return null;yield return null;
            Assert.IsTrue(c.firstPerson.IsOpen);
            int index=Array.IndexOf(run.Batch.Rooms,room);
            Assert.AreEqual(index>=0,run.hud.ordersPanel.activeInHierarchy,"현관 "+room);
            Assert.IsFalse(c.view.receiptButton.gameObject.activeSelf);Assert.IsFalse(c.view.IsReceiptOpen);
            Assert.IsFalse(c.selectedReceiptLabel.gameObject.activeSelf);
            c.OpenTravelReceipt();c.view.receiptEntry.onClick.Invoke();
            Assert.IsFalse(c.view.IsReceiptOpen,"구버전 콜백도 창을 열지 않는다");
            if(index>=0) {
                Assert.AreEqual(index,run.SelectedOrder,"현관에 해당하는 주문 자동 선택");
                var destination=run.hud.ordersPanel.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t=>t.name=="Destination");
                Assert.AreEqual("배달지: "+room+"호",destination.text);
                Assert.IsFalse(run.hud.ordersPanel.transform.Find("Orders").gameObject.activeSelf);
                Assert.IsFalse(run.hud.ordersClose.gameObject.activeSelf);
                Capture("AutoRequests"+room,960,540);
                FlowPause(true);yield return null;Assert.IsFalse(run.hud.ordersPanel.activeSelf);
                FlowPause(false);yield return null;yield return null;Assert.IsTrue(run.hud.ordersPanel.activeSelf);
            } else Capture("NoOrder"+room,960,540);
            c.Close();yield return null;yield return null;Assert.IsFalse(run.hud.ordersPanel.activeSelf);
            Assert.IsTrue(run.hud.orders.gameObject.activeSelf,"현관을 닫으면 수동 조회 버튼 복원");
            Assert.AreEqual(0,GameFlowController.Instance.Session.CompletedOrders);
        }
        yield return new ExitPlayMode();
    }
    static void FlowPause(bool value)=>GameFlowController.Instance.SetPaused(value);
    [Test] public void EveryCustomerHasAllPosesAndBothScenesUseTheSavedArt()
    {
        var art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(Root+"Stage1DeliveryArt.asset");Assert.NotNull(art);
        CollectionAssert.AreEqual(new[]{"grandmother","man","woman"},art.customers.Select(c=>c.id));
        foreach(var customer in art.customers) {
            Assert.AreEqual(16,customer.poses.Length);Assert.AreEqual(16,customer.opaque.Length);
            foreach(var s in customer.poses){Assert.NotNull(s);Assert.AreEqual(FilterMode.Point,s.texture.filterMode);}
            Assert.AreNotSame(customer.poses[0],customer.poses[1]);Assert.AreNotSame(customer.poses[5],customer.poses[6]);
            Assert.AreNotSame(customer.poses[9],customer.poses[13]);
            Assert.IsTrue(AssetDatabase.GetAssetPath(customer.poses[0]).EndsWith(customer.id+"_front_8.png"));
        }
        Assert.AreEqual(8,art.doors.Length);Assert.NotNull(art.background);Assert.NotNull(art.playerHands.cutscenePack);
        foreach(string scene in new[]{"Stage1_Delivery","Stage1_Delivery_Practice"}) {
            EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity");var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
            art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(Root+"Stage1DeliveryArt.asset");
            Assert.AreSame(art,c.firstPerson.stage1Art);Assert.AreSame(c.firstPerson,c.view.firstPerson);
            Assert.IsFalse(c.firstPerson.IsOpen);Assert.AreEqual(1,Object.FindObjectsByType<Stage1DeliveryController>(FindObjectsSortMode.None).Length);
        }
    }
    static DeliveryResult Result(bool success,bool doorstep)
    {
        var session=new DeliverySession();string id=Guid.NewGuid().ToString();
        var meal=new Meal();meal.foods.Add(new Amount("cola","콜라"));
        var order=new DeliveryOrder{orderId=id,customerId="test",destinationId="105",expected=meal,required=doorstep?DeliveryAction.Door:DeliveryAction.Hand};
        Assert.IsTrue(session.AddOrder(order));var actual=new Meal();actual.foods.Add(new Amount(success?"cola":"fries",success?"콜라":"감자튀김"));
        Assert.IsTrue(session.AddBag(new Bag{id="bag",contents=actual}));
        Assert.IsTrue(session.TryDeliver(id,"bag",order.required,session.Revision,true,out var result,out var reason),reason);Assert.AreEqual(success,result.Success);return result;
    }
    [UnityTest] public IEnumerator AllThreeNpcsReceiveReactAndCloseWithTheCorrectEmotion()
    {yield return new EnterPlayMode();yield return PoseJourney();yield return new ExitPlayMode();}
    static IEnumerator PoseJourney()
    {
        yield return Load();var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var p=c.firstPerson;
        c.enabled=false;Time.captureDeltaTime=.05f;
        for(int actor=0;actor<3;actor++)foreach(bool success in new[]{true,false}) {
            p.SelectStage1Customer(actor);p.Open(false);
            yield return p.Call(success?DeliveryAction.Knock:DeliveryAction.Bell);
            Assert.IsFalse(p.DoorIsClosed);Assert.IsTrue(p.npc.gameObject.activeSelf);
            if(success)Assert.AreEqual(2,p.KnockContacts);else Assert.AreEqual(1,p.BellSoundCount);
            Assert.IsFalse(p.NpcBagVisible);Capture(actor+"-Waiting-"+success);
            bool blink=false;float idleUntil=Time.time+4.1f;
            while(Time.time<idleUntil){blink|=p.VisibleNpcFrame==1;yield return null;}Assert.IsTrue(blink,"대기 중 눈 감기 프레임");
            var result=Result(success,false);var routine=p.Deliver(result,GameAudio.ReactionLine(success),actor==1?NpcVoice.Male:NpcVoice.Female);
            bool done=false;var seen=new HashSet<int>();
            p.StartCoroutine(Run(routine,()=>done=true));
            float deadline=Time.realtimeSinceStartup+25;
            while(!done && Time.realtimeSinceStartup<deadline) {
                bool first=seen.Add(p.VisibleNpcFrame);
                if(first && actor==1 && (p.VisibleNpcFrame==2||p.VisibleNpcFrame==3||p.VisibleNpcFrame==9||p.VisibleNpcFrame==13||p.VisibleNpcFrame==10||p.VisibleNpcFrame==14))
                    Capture(actor+"-Pose-"+p.VisibleNpcFrame+"-"+success);
                if(p.NpcBagVisible)Assert.IsFalse(p.envelope.gameObject.activeSelf,"원화와 별도 봉투 중복 금지");
                if(p.Phase==DeliveryPresentationPhase.Reacting) {
                    Assert.AreEqual(success?5:6,p.VisibleNpcFrame);
                    if(seen.Add(100))Capture(actor+"-Reaction-"+success);
                }
                if(p.Phase==DeliveryPresentationPhase.ClosingDoor){Assert.IsTrue(p.DoorHandleContacted);Assert.GreaterOrEqual(p.VisibleNpcFrame,success?10:14);}
                yield return null;
            }
            Assert.IsTrue(done,"수령/반응/문 닫기 연출 종료");
            Assert.Contains(2,seen.ToList());Assert.Contains(3,seen.ToList());Assert.Contains(success?9:13,seen.ToList());
            Assert.IsTrue(p.DoorIsClosed);Assert.IsTrue(p.ExitFullyOccluded);Assert.IsFalse(p.npc.gameObject.activeSelf);
            Capture(actor+"-Closed-"+success);p.Close();
        }
        p.SelectStage1Customer(-1);p.Open(false);yield return p.Call(DeliveryAction.Bell);
        Assert.IsTrue(p.DoorIsClosed);Assert.IsFalse(p.npc.gameObject.activeSelf);p.Close();
    }
    static IEnumerator Run(IEnumerator routine,Action finished){yield return routine;finished();}
    [UnityTest] public IEnumerator RealOrdersConsumeAndSettleOnceThenReturnToTheNextDelivery()
    {yield return new EnterPlayMode();yield return OrderJourney();yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator CanClearFromTheSecondDeliveryResult()
    {yield return new EnterPlayMode();yield return OrderJourney(finishEarly: true);yield return new ExitPlayMode();}
    static IEnumerator OrderJourney(bool finishEarly = false)
    {
        yield return Load();var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;var f=GameFlowController.Instance;
        c.playerBody.simulated=false;Time.captureDeltaTime=.05f;
        for(int i=0;i<3;i++) {
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);int room=run.Batch.Rooms[i];
            c.player.position=c.doors[room-101].position;yield return null;c.OpenInteraction();yield return null;
            Assert.IsTrue(c.firstPerson.IsOpen);
            Assert.AreEqual(room - 101, c.firstPerson.Stage1CustomerIndex, "현관 응대는 주문 탭 순서와 무관하게 해당 호수의 주민을 표시한다.");
            if((order.required&DeliveryAction.Hand)!=0) {
                Assert.IsTrue(c.ActivateInteractionSlot((order.required&DeliveryAction.Bell)!=0?2:1));
                Assert.IsFalse(c.ActivateInteractionSlot(1));
                yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
                c.ChooseDelivery(DeliveryAction.Hand);
            } else c.ChooseDelivery(DeliveryAction.Door);
            string bag=run.Batch.Delivery.BagIds.First(id=>DeliveryJudge.Compare(order,run.Batch.Delivery.ReadBag(id).contents,order.required).Count==0);
            c.SelectBag(bag);c.OpenConfirmation();int count=c.RemainingBags,settled=f.Session.CompletedOrders;
            c.Confirm();c.Confirm();Assert.NotNull(c.LastResult);Assert.IsTrue(c.LastResult.Success,string.Join(";",c.LastResult.Reasons));
            Assert.AreEqual(count-1,c.RemainingBags);Assert.AreEqual(settled+1,f.Session.CompletedOrders);
            Assert.AreEqual((i+1)*8000,f.Session.ChapterRevenue);
            if(i==2)break; // 목표를 채운 마지막 배달은 다음 주문 대신 자동 엔딩으로 이어진다.
            yield return Until(()=>c.ReactionFinished);Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(c.firstPerson.DoorIsClosed);
            Assert.AreEqual(i == 1, c.view.secondary.gameObject.activeSelf);
            if (i == 1 && finishEarly)
            {
                Assert.IsTrue(c.view.secondary.interactable);
                Assert.AreEqual("여기서 클리어", c.view.secondaryLabel.text);
                Assert.AreEqual("계속 배달", c.view.primaryLabel.text);
                var panel = (RectTransform)c.view.window.transform;
                var finishButton = DeliveryUiLayout.Bounds((RectTransform)c.view.secondary.transform, panel);
                var continueButton = DeliveryUiLayout.Bounds((RectTransform)c.view.primary.transform, panel);
                Assert.IsFalse(finishButton.Overlaps(continueButton));
                c.view.secondary.onClick.Invoke();
                Assert.IsTrue(f.IsStageClearPending);
                Assert.IsTrue(f.Session.LastResult.Passed);
                Assert.AreEqual(2, f.Session.LastResult.CompletedOrders);
                Assert.AreEqual(16000, f.Session.LastResult.NetRevenue);
                Assert.IsFalse(f.TryFinishAfterMinimumOrders(run.AttemptToken));
                yield break;
            }
            c.view.primary.onClick.Invoke();yield return null;
        }
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.AreEqual(3,f.Session.CompletedOrders);
        Assert.IsTrue(f.IsStageClearPending);Assert.IsFalse(run.NextBatch());
        long wallet=f.Session.Wallet;
        yield return null;
        Assert.IsTrue(run.Ended);Assert.IsTrue(f.Session.LastResult.Passed);Assert.AreEqual(wallet,f.Session.Wallet);
        Assert.IsFalse(c.firstPerson.IsOpen);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
    }
    [UnityTest]
    public IEnumerator SpaceAcknowledgesStageOneDeliveryResultWithoutSettlingAgain()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(VerifyStageOneResultShortcut())) yield return frame;
        yield return new ExitPlayMode();
    }

    static IEnumerator VerifyStageOneResultShortcut()
    {
        yield return Load();
        var c = Object.FindFirstObjectByType<Stage1DeliveryController>();
        Assert.IsNotNull(c);
        Time.captureDeltaTime = .05f;
        var batch = Stage1Run.Instance.Batch;
        c.playerBody.simulated = false;
        c.player.position = c.doors[batch.Rooms[0] - 101].position;
        yield return null;
        c.OpenInteraction();
        yield return null;
        c.ChooseDelivery(DeliveryAction.Door);
        c.SelectBag(batch.Delivery.BagIds[0]);
        c.OpenConfirmation();
        c.Confirm();
        yield return Until(() => c.ReactionFinished);
        int settled = GameFlowController.Instance.Session.CompletedOrders;
        var shortcut = c.view.primary.transform.Find("NextDeliveryShortcut").GetComponent<Text>();
        Assert.AreEqual("스페이스바", shortcut.text);
        Assert.IsTrue(shortcut.gameObject.activeInHierarchy);
        Assert.Greater(shortcut.rectTransform.anchorMin.x, .5f);
        Capture("ResultShortcut", 960, 540);
        AcknowledgeWithSpace(c);
        Assert.IsNull(c.LastResult);
        Assert.IsFalse(shortcut.gameObject.activeInHierarchy);
        Assert.AreEqual(settled, GameFlowController.Instance.Session.CompletedOrders);
        yield return null;
    }

    static void AcknowledgeWithSpace(Stage1DeliveryController controller)
    {
        var original = InputSystem.settings;
        var settings = Object.Instantiate(original);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            InputSystem.Update();
            Assert.IsTrue(keyboard.spaceKey.wasPressedThisFrame);
            controller.SendMessage("Update");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = original;
            Object.Destroy(settings);
        }
    }
    [UnityTest] public IEnumerator PauseAndDisableStopTheCallWithoutLeavingInputLocked()
    {yield return new EnterPlayMode();yield return AbortJourney();yield return new ExitPlayMode();}
    static IEnumerator AbortJourney()
    {
        yield return Load();var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;var f=GameFlowController.Instance;
        c.playerBody.simulated=false;c.player.position=c.doors[run.Batch.Rooms[1]-101].position;yield return null;
        c.OpenInteraction();yield return null;yield return null;
        Assert.AreEqual(1,c.firstPerson.Stage1CustomerIndex,"선택 주문0과 다른 실제 현관의 남성 NPC");
        Capture("MismatchedReceipt-1280",1280,720);Capture("MismatchedReceipt-Portrait",720,1280);
        yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));yield return null;
        Assert.IsFalse(c.playerMovement.enabled);f.SetPaused(true);var phase=c.firstPerson.Phase;int frame=c.firstPerson.VisibleHandFrame;
        yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(phase,c.firstPerson.Phase);Assert.AreEqual(frame,c.firstPerson.VisibleHandFrame);f.SetPaused(false);
        c.enabled=false;yield return null;Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(c.playerMovement.enabled);
        c.enabled=true;yield return null;c.OpenInteraction();Assert.IsTrue(c.firstPerson.IsOpen);
        c.Close();yield return null;Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(c.playerMovement.enabled);
        Assert.AreEqual(0,f.Session.CompletedOrders);Assert.AreEqual(3,c.RemainingBags);
    }
    [UnityTest] public IEnumerator EveryDoorStartsWithThreeChoicesAndWrongRoomResidentAcceptsHandoff()
    {yield return new EnterPlayMode();yield return AllDoorsJourney();yield return new ExitPlayMode();}
    static IEnumerator AllDoorsJourney()
    {
        yield return Load();var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;
        c.playerBody.simulated=false;Time.captureDeltaTime=.05f;
        int orderIndex=run.SelectedOrder,emptyRoom=Enumerable.Range(101,5).First(r=>!run.Batch.Rooms.Contains(r));
        for(int room=101;room<=105;room++) {
            c.player.position=c.doors[room-101].position;yield return null;c.OpenInteraction();yield return null;
            for(int b=0;b<3;b++)Assert.IsTrue(c.view.actionButtons[b].gameObject.activeSelf,"모든 호수의 최초 세 행동: "+room);
            Assert.IsFalse(c.view.actionButtons[3].gameObject.activeSelf);Assert.IsTrue(c.firstPerson.DoorIsClosed);
            Assert.IsTrue(c.ActivateInteractionSlot(room%2==0?2:1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
            Assert.IsTrue(c.firstPerson.npc.gameObject.activeSelf);
            int matching=Array.IndexOf(run.Batch.Rooms,room);
            if(matching>=0)orderIndex=matching;
            Assert.AreEqual(orderIndex,run.SelectedOrder);
            if(room==emptyRoom)Capture("UnorderedRoomResident");
            c.Close();yield return null;c.OpenInteraction();yield return null;
            for(int b=0;b<3;b++)Assert.IsTrue(c.view.actionButtons[b].gameObject.activeSelf,"재진입도 세 행동");
            c.Close();yield return null;
        }
        c.player.position=c.doors[emptyRoom-101].position;yield return null;c.OpenInteraction();yield return null;
        Assert.IsTrue(c.ActivateInteractionSlot(1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        string bagId = run.Batch.Delivery.BagIds[0];
        run.SetBagNote(bagId, "105");
        c.ChooseDelivery(DeliveryAction.Hand);
        yield return null;
        var taggedSlot = c.view.slots.Single(slot => slot.BagId == bagId);
        Assert.AreEqual("105호", taggedSlot.label.text);
        Assert.IsTrue(taggedSlot.label.gameObject.activeInHierarchy);
        var labelPlate = taggedSlot.label.transform.parent;
        Assert.AreEqual("BagTag", labelPlate.name);
        Assert.IsNotNull(labelPlate.GetComponent<UnityEngine.UI.Image>().sprite);
        Capture("BagAddressLabel");
        c.SelectBag(bagId);c.OpenConfirmation();int bags=c.RemainingBags;
        c.Confirm();yield return Until(()=>c.ReactionFinished);
        Assert.NotNull(c.LastResult);Assert.IsFalse(c.LastResult.Success);Assert.AreEqual(bags-1,c.RemainingBags);
        Assert.AreEqual(100,GameFlowController.Instance.Session.SettledOrders.Last().AppliedPenaltyPercent);
        c.AcknowledgeResult();yield return null;
        c.player.position=c.doors[run.Batch.Rooms[orderIndex]-101].position;yield return null;c.OpenInteraction();yield return null;
        for(int b=0;b<3;b++)Assert.IsTrue(c.view.actionButtons[b].gameObject.activeSelf,"완료된 주문의 집도 세 행동");
        Assert.AreEqual(orderIndex,run.SelectedOrder);
        Assert.IsFalse(c.ActivateInteractionSlot(2),"완료된 집에서 다른 주문을 호출하지 않는다");
        c.ChooseDelivery(DeliveryAction.Door);Assert.IsFalse(c.view.bagArea.activeInHierarchy);
        c.Close();
    }
    [UnityTest] public IEnumerator DoorstepBagIsFullyVisibleBesideTheDoorAndPersistsInCorridor()
    {yield return new EnterPlayMode();yield return DoorstepJourney();yield return new ExitPlayMode();}
    static IEnumerator DoorstepJourney()
    {
        yield return Load();var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;var p=c.firstPerson;
        c.playerBody.simulated=false;Time.captureDeltaTime=.05f;int room=run.Batch.Rooms[0];
        c.player.position=c.doors[room-101].position;yield return null;c.OpenInteraction();yield return null;
        c.ChooseDelivery(DeliveryAction.Door);c.SelectBag(run.Batch.Delivery.BagIds[0]);c.OpenConfirmation();c.Confirm();
        yield return Until(()=>p.Phase==DeliveryPresentationPhase.Reacting);
        Assert.IsTrue(p.BagGrounded);Assert.IsTrue(p.envelope.gameObject.activeSelf);Assert.IsFalse(p.npc.gameObject.activeSelf);
        Assert.AreSame(Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").Food("bag"),p.envelope.sprite,"사용자가 지정한 옆면이 온전한 공용 봉투를 사용한다.");
        var rect=p.envelope.rectTransform;var pixels=new Rect(Vector2.zero,p.envelope.sprite.rect.size);
        Assert.AreEqual(rect.rect.width/p.envelope.sprite.rect.width,rect.rect.height/p.envelope.sprite.rect.height,.001f,"봉투 원화 비율 보존");
        var local=new Rect(Vector2.Scale(pixels.min/p.envelope.sprite.rect.size-rect.pivot,rect.rect.size),
            Vector2.Scale(pixels.size/p.envelope.sprite.rect.size,rect.rect.size));
        var root=(RectTransform)p.overlay.transform;
        var visible=DeliveryUiLayout.Bounds(rect,local,root);
        Assert.Greater(local.height,90,"투명 셀 여백이 아닌 실제 봉투 높이를 확인한다.");
        Assert.GreaterOrEqual(visible.yMin,root.rect.yMin+15,"봉투 밑면이 화면에 잘리지 않는다.");
        Assert.LessOrEqual(visible.xMax,root.rect.xMax);Assert.GreaterOrEqual(visible.xMin,root.rect.xMin);
        Assert.GreaterOrEqual(rect.anchoredPosition.x+local.xMin,p.stage1Art.doorway.xMax,"봉투가 문 옆 바닥에 놓인다.");
        Assert.Greater(rect.GetSiblingIndex(),p.door.transform.GetSiblingIndex());
        Assert.Less(p.groundShadow.transform.GetSiblingIndex(),rect.GetSiblingIndex());
        Assert.IsFalse(visible.Overlaps(DeliveryUiLayout.Bounds(p.noticeBubble.rectTransform,root)),"배달 안내가 봉투를 가리지 않는다.");
        Capture("DoorstepBag-Closeup");yield return Until(()=>c.ReactionFinished);c.AcknowledgeResult();yield return null;yield return null;
        Assert.IsTrue(c.doorBags[room-101].enabled);Capture("DoorstepBag-Corridor");
    }
    [UnityTearDown] public IEnumerator Cleanup(){Time.captureDeltaTime=0;Time.timeScale=1;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
}
