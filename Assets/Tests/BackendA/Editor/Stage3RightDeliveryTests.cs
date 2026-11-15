using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
public sealed class Stage3RightDeliveryTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3RightDeliveryTests),63);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage3RightDeliveryTests));
    [UnityTearDown] public IEnumerator Exit(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator NormalAllThreeRightDoorsAcceptFAndRealBags(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return Journey(false);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator PracticeAllThreeRightDoorsAcceptFAndRealBags(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return Journey(true);yield return new ExitPlayMode();}
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready){float end=Time.realtimeSinceStartup+45;while(!ready() && Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(ready(),"오른쪽 현관 연결 대기 시간 초과");}
    static IEnumerator PressF(Stage1DeliveryController c,Keyboard keyboard)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));InputSystem.Update();c.SendMessage("Update");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
    }
    static IEnumerator Journey(bool practice)
    {
        Application.runInBackground=true;Time.captureFramerate=60;GameplayLoadingBridge.SceneLoader=Load;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        yield return Load(practice?"Stage3_Delivery_Practice":"Stage3_Delivery");var flow=GameFlowController.EnsureExists();
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && flow.CanAcceptActions);yield return null;yield return null;
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        yield return TutorialTestActions.FinishStage3Encounter();
        int emptyDoor=-1;
        for(int i=0;i<5;i++)if(Array.IndexOf(run.Batch.Rooms,101+i)<0){emptyDoor=i;break;}
        Assert.GreaterOrEqual(emptyDoor,0);int originalBags=run.Batch.Delivery.BagCount;
        c.player.position=new Vector3(c.doors[emptyDoor].position.x,c.player.position.y,0);c.playerBody.linearVelocity=Vector2.zero;yield return null;
        c.OpenInteraction();yield return null;
        Assert.IsTrue(c.firstPerson.IsOpen,"배달 없는 집도 기존 현관 메뉴는 유지한다");
        Assert.IsFalse(c.firstPerson.notice.gameObject.activeSelf,"배달 없음 말풍선은 표시하지 않는다");
        Assert.AreEqual(originalBags,run.Batch.Delivery.BagCount);c.Close();yield return null;
        // 오른쪽 세 현관을 검증하는 고정 입력. 실제 회차의 무작위 주문 추첨은 별도 검사한다.
        var data=AssetDatabase.LoadAssetAtPath<DeliveryStageData>("Assets/Sprites/Stage3/Delivery/Stage3BasicOrders.asset");
        var batch=new Stage1Batch(37,"right-regression-"+run.AttemptToken);
        var rightOrders=data.NeighborhoodProfiles().Where(o=>Array.IndexOf(data.addresses,o.destinationId)>=2).ToArray();
        Assert.IsTrue(batch.InitializeStage(rightOrders,data.addresses));
        typeof(Stage1Run).GetProperty("Batch",BindingFlags.Public|BindingFlags.Instance).SetValue(run,batch);run.SelectedOrder=0;
        for(int i=0;i<3;i++)Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="regression-bag-"+i,contents=batch.Delivery.ReadOrder(batch.OrderIds[i]).expected},run.AttemptToken));
        var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        int completed=0;
        foreach(int i in new[]{2,4,3}) {
            c.player.position=new Vector3(c.doors[i].position.x,c.player.position.y,0);c.playerBody.linearVelocity=Vector2.zero;yield return null;
            Assert.IsTrue(c.CanStartInteraction,"실제 보도 높이에서 F 반경: "+data.addresses[i]);
            yield return PressF(c,keyboard);Assert.IsTrue(c.firstPerson.IsOpen,data.addresses[i]+" F로 현관 열기");Assert.AreEqual(data.addresses[i],c.ActiveDestinationId);
            int orderIndex=Array.IndexOf(batch.Rooms,101+i);
            var order=batch.Delivery.ReadOrder(batch.OrderIds[orderIndex]);
            if((order.required&DeliveryAction.Door)!=0)Assert.IsTrue(c.ActivateInteractionSlot(3));
            else {Assert.IsTrue(c.ActivateInteractionSlot((order.required&DeliveryAction.Bell)!=0?2:1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));}
            c.SelectBag("regression-bag-"+orderIndex);c.OpenConfirmation();c.Confirm();
            Assert.IsTrue(c.LastResult.Success,data.addresses[i]+" 실제 음식/요청/집 판정");Assert.AreEqual(++completed,flow.Session.CompletedOrders);
            if(completed==3)yield return Until(()=>flow.IsStageClearPending);
            else {yield return Until(()=>c.ReactionFinished);c.AcknowledgeResult();yield return null;}
        }
        Assert.AreEqual(0,batch.Delivery.BagCount);Assert.AreEqual(24000,flow.Session.ChapterRevenue);Assert.IsTrue(flow.IsStageClearPending);
        InputSystem.RemoveDevice(keyboard);Time.captureFramerate=0;
    }
}
