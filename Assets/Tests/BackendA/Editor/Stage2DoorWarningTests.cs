using System;
using System.Collections;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed partial class Stage2SchoolTests
{
    [Test]public void TeacherWarningUsesStraightDistanceWithoutChangingPatrol()
    {
        foreach(int direction in new[]{-1,1}) {
            var patrol=new SchoolPatrol(-21,21,0,direction,1.4f,2.5f,4,7,19);
            var control=new SchoolPatrol(-21,21,0,direction,1.4f,2.5f,4,7,19);
            foreach(int side in new[]{-1,1}) {
                Assert.AreEqual(5,patrol.SecondsToReach(side*7f),.0001f);
                Assert.AreEqual(3,patrol.SecondsToReach(side*4.2f),.0001f);
                Assert.AreEqual(1,patrol.SecondsToReach(side*1.4f),.0001f,"발각 범위 2.5를 빼지 않는다.");
            }
            Assert.AreEqual(0,patrol.SecondsToReach(0));Assert.IsTrue(float.IsPositiveInfinity(patrol.SecondsToReach(float.NaN)));
            for(int i=0;i<100;i++) {
                patrol.SecondsToReach(8);patrol.Tick(.2f,0,0,true,false);control.Tick(.2f,0,0,true,false);
                Assert.AreEqual(control.X,patrol.X);Assert.AreEqual(control.Direction,patrol.Direction,"조회가 방향 추첨을 바꾸지 않는다.");
            }
        }
    }
    [UnityTest]public IEnumerator DoorStudentAndApproachLightUseExistingArtAndStayClearOfPayment()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return DoorWarningJourney();yield return new ExitPlayMode();
    }
    static SchoolPatrol PutTeacherAtSeconds(SchoolDeliveryController school,float seconds)
    {
        float px=school.delivery.player.position.x;int side=px>=0?-1:1;
        var patrol=new SchoolPatrol(-21,21,px+side*seconds*school.speed,side,school.speed,school.detectionRange,4,7,23);
        typeof(SchoolDeliveryController).GetProperty(nameof(SchoolDeliveryController.Patrol)).SetValue(school,patrol);
        Stage1Run.Instance.SchoolPatrol=patrol;return patrol;
    }
    static IEnumerator StartDoorStudent(bool cash,string bag,bool knock=true)
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        SetSchoolBatch(run,PaymentBatch(cash));var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);int room=int.Parse(order.destinationId);
        SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=order.expected},run.AttemptToken));
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);yield return null;
        school.enabled=true;c.OpenInteraction();PlanSchool(c,bag,order);Assert.IsTrue(c.ChooseSchoolKnock(knock));
        Assert.IsFalse(school.ApproachLight.Visible);c.OpenConfirmation();
        Assert.IsTrue(c.firstPerson.IsOpen);Assert.IsTrue(c.firstPerson.door.gameObject.activeSelf);Assert.IsTrue(c.firstPerson.DoorIsClosed);
        Assert.IsFalse(c.firstPerson.npc.gameObject.activeSelf);Assert.AreEqual(DeliveryCustomerState.Emerging,c.CustomerState);
        Assert.AreEqual(c.firstPerson.stage1Art.background,c.firstPerson.composition.Find("ApartmentEntrance").GetComponent<Image>().sprite);
        c.Confirm();Assert.AreEqual(0,GameFlowController.Instance.Session.CompletedOrders,"문이 열리는 동안 전달 확정 금지");
    }
    static IEnumerator DoorWarningJourney()
    {
        yield return StartDoorStudent(true,"warning");var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        yield return Until(()=>!c.firstPerson.DoorIsClosed);Capture("DoorStudent_Opening");
        yield return WaitSchoolStudent(c);Assert.AreEqual(2,c.firstPerson.KnockContacts);Assert.IsTrue(c.firstPerson.npc.gameObject.activeInHierarchy);
        var light=school.ApproachLight;Assert.IsTrue(light.Visible);Assert.IsTrue(c.CanEditSchoolCash);
        // 실제 제품 경고등의 경계값. 별도의 테스트 화면은 만들지 않는다.
        foreach(var pair in new[]{(5.001f,0),(5f,1),(3.001f,1),(3f,2),(0f,2),(float.PositiveInfinity,0)}) {
            light.Refresh(true,pair.Item1);Assert.AreEqual(pair.Item2,light.Level);
        }
        PutTeacherAtSeconds(school,4.6f);yield return null;yield return null;
        Assert.AreEqual(1,light.Level,"선생님이 반대쪽으로 걸어도 거리로 경고");Capture("DoorWarning_Yellow");
        PutTeacherAtSeconds(school,2.6f);yield return null;yield return null;
        Assert.AreEqual(2,light.Level);Assert.IsFalse(run.Ended);Assert.IsFalse(school.warning.gameObject.activeSelf);
        Capture("DoorWarning_Red");Capture("DoorWarning_RedSmall",960,540);yield return null;
        var root=(RectTransform)c.view.transform;var bounds=DeliveryUiLayout.Bounds(light.Panel,root);
        var payment=Object.FindFirstObjectByType<SchoolPaymentView>();
        Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds((RectTransform)payment.transform,root)));
        Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform,root)));
        Assert.Greater(bounds.center.x,0);Assert.Greater(bounds.center.y,0);
        foreach(var graphic in light.GetComponentsInChildren<Graphic>())Assert.IsFalse(graphic.raycastTarget);
        PutTeacherAtSeconds(school,6f);yield return null;yield return null;Assert.AreEqual(0,light.Level);Assert.IsTrue(light.Visible);
        c.Close();yield return null;Assert.IsFalse(light.Visible);Assert.AreEqual(1,run.Batch.Delivery.BagCount);Assert.AreEqual(0,GameFlowController.Instance.Session.CompletedOrders);
        yield return null;school.HideInClassroom();yield return null;Assert.IsTrue(school.IsHidden);Assert.IsFalse(light.Visible);
    }
    [UnityTest]public IEnumerator DoorStudentWithoutKnockHasNoTapAndClosesAfterDeduction()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return NoKnockStudent();yield return new ExitPlayMode();
    }
    static IEnumerator NoKnockStudent()
    {
        yield return StartDoorStudent(false,"no-knock",false);var c=Object.FindFirstObjectByType<SchoolDeliveryController>().delivery;
        yield return WaitSchoolStudent(c);Assert.AreEqual(0,c.firstPerson.KnockContacts);Assert.AreEqual(DeliveryAction.None,Stage1Run.Instance.Batch.Calls(0));
        c.Confirm();Assert.AreEqual(7000,GameFlowController.Instance.Session.ChapterRevenue);Assert.IsFalse(c.LastResult.Success);
        yield return Until(()=>c.ReactionFinished);Assert.IsTrue(c.firstPerson.DoorIsClosed);Assert.IsTrue(c.firstPerson.ExitFullyOccluded);Assert.IsFalse(c.firstPerson.IsOpen);
    }
    [UnityTest]public IEnumerator TeacherCanCatchDuringDoorOpeningBeforeAnySettlement()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return InterruptDoorOpening(false);yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator DeadlineDuringDoorOpeningCannotReopenPayment()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return InterruptDoorOpening(true);yield return new ExitPlayMode();
    }
    static IEnumerator InterruptDoorOpening(bool deadline)
    {
        yield return StartDoorStudent(true,"interrupted");var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        var run=Stage1Run.Instance;var flow=GameFlowController.Instance;long wallet=flow.Session.Wallet;
        Assert.IsFalse(c.ProtectsFromSchoolDetection);
        if(deadline)typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(flow.Session,.12d);
        else PutTeacherNear(school,.8f);
        yield return Until(()=>run.Ended);yield return new WaitForSecondsRealtime(.15f);
        c.Confirm();Assert.IsFalse(c.AddSchoolChange(1000));Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.AreEqual(wallet,flow.Session.Wallet);
        Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsFalse(school.ApproachLight.Visible);Assert.AreEqual(0,run.Batch.Delivery.BagCount,"기존 스테이지 종료 정리");
        Assert.IsFalse(run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[0]),"종료 정리가 전달 완료를 만들지 않는다.");
        Assert.IsNull(Object.FindFirstObjectByType<SchoolPaymentView>());
    }
}
