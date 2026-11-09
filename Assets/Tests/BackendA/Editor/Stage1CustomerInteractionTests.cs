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
    static IEnumerator OrderJourney()
    {
        yield return Load();var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;var f=GameFlowController.Instance;
        c.playerBody.simulated=false;Time.captureDeltaTime=.05f;
        for(int i=0;i<3;i++) {
            c.OpenTravelReceipt();c.SelectReceipt(i);c.view.CloseReceipts();
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);int room=run.Batch.Rooms[i];
            c.player.position=c.doors[room-101].position;yield return null;c.OpenInteraction();yield return null;
            Assert.IsTrue(c.firstPerson.IsOpen);Assert.AreEqual(i,c.firstPerson.Stage1CustomerIndex);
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
            yield return Until(()=>c.ReactionFinished);Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(c.firstPerson.DoorIsClosed);
            Assert.AreEqual((i+1)*8000,f.Session.ChapterRevenue);c.AcknowledgeResult();yield return null;
        }
        Assert.AreEqual(2,run.Batch.BatchNumber);Assert.AreEqual(3,f.Session.CompletedOrders);Assert.IsTrue(c.playerMovement.enabled);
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
            Assert.IsTrue(c.firstPerson.npc.gameObject.activeSelf);Assert.AreEqual(orderIndex,run.SelectedOrder);
            if(room==emptyRoom)Capture("UnorderedRoomResident");
            c.Close();yield return null;c.OpenInteraction();yield return null;
            for(int b=0;b<3;b++)Assert.IsTrue(c.view.actionButtons[b].gameObject.activeSelf,"재진입도 세 행동");
            c.Close();yield return null;
        }
        c.player.position=c.doors[emptyRoom-101].position;yield return null;c.OpenInteraction();yield return null;
        Assert.IsTrue(c.ActivateInteractionSlot(1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        c.ChooseDelivery(DeliveryAction.Hand);c.SelectBag(run.Batch.Delivery.BagIds[0]);c.OpenConfirmation();int bags=c.RemainingBags;
        c.Confirm();yield return Until(()=>c.ReactionFinished);
        Assert.NotNull(c.LastResult);Assert.IsFalse(c.LastResult.Success);Assert.AreEqual(bags-1,c.RemainingBags);
        Assert.AreEqual(100,GameFlowController.Instance.Session.SettledOrders.Last().AppliedPenaltyPercent);
        c.AcknowledgeResult();yield return null;
        c.player.position=c.doors[run.Batch.Rooms[orderIndex]-101].position;yield return null;c.OpenInteraction();yield return null;
        for(int b=0;b<3;b++)Assert.IsTrue(c.view.actionButtons[b].gameObject.activeSelf,"완료된 주문의 집도 세 행동");
        Assert.IsTrue(c.ActivateInteractionSlot(2));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        Assert.IsTrue(c.firstPerson.npc.gameObject.activeSelf);c.Close();
    }
    [UnityTest] public IEnumerator DoorstepBagIsLargerBesideTheDoorAndPersistsInCorridor()
    {yield return new EnterPlayMode();yield return DoorstepJourney();yield return new ExitPlayMode();}
    static IEnumerator DoorstepJourney()
    {
        yield return Load();var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;var p=c.firstPerson;
        c.playerBody.simulated=false;Time.captureDeltaTime=.05f;int room=run.Batch.Rooms[0];
        c.player.position=c.doors[room-101].position;yield return null;c.OpenInteraction();yield return null;
        c.ChooseDelivery(DeliveryAction.Door);c.SelectBag(run.Batch.Delivery.BagIds[0]);c.OpenConfirmation();c.Confirm();
        yield return Until(()=>p.Phase==DeliveryPresentationPhase.Reacting);
        Assert.IsTrue(p.BagGrounded);Assert.IsTrue(p.envelope.gameObject.activeSelf);Assert.IsFalse(p.npc.gameObject.activeSelf);
        Assert.Greater(p.envelope.rectTransform.sizeDelta.y,140);
        Assert.AreEqual(p.stage1Art.doorway.xMax+12,p.envelope.rectTransform.anchoredPosition.x-p.envelope.rectTransform.sizeDelta.x/2,.01f);
        Assert.Greater(p.noticeBubble.rectTransform.anchoredPosition.y-p.noticeBubble.rectTransform.sizeDelta.y/2,p.envelope.rectTransform.anchoredPosition.y+p.envelope.rectTransform.sizeDelta.y/2,"배달 안내가 문 옆 봉투를 가리지 않는다.");
        Capture("DoorstepBag-Closeup");yield return Until(()=>c.ReactionFinished);c.AcknowledgeResult();yield return null;yield return null;
        Assert.IsTrue(c.doorBags[room-101].enabled);Capture("DoorstepBag-Corridor");
    }
    [UnityTearDown] public IEnumerator Cleanup(){Time.captureDeltaTime=0;Time.timeScale=1;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
}
