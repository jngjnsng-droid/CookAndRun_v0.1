using System;
using System.Collections;
using System.Reflection;
using CookAndRun.Audio;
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
    [UnityTest]public IEnumerator SchoolReviewKeepsPatrolAndCanCancelBeforeDelivery()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return ReviewBeforeDelivery();yield return new ExitPlayMode();
    }
    static IEnumerator ReviewBeforeDelivery()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        SetSchoolBatch(run,PaymentBatch(true));var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);int room=int.Parse(order.destinationId);
        SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="review",contents=order.expected},run.AttemptToken));yield return null;
        school.enabled=true;c.OpenInteraction();c.Confirm();Assert.AreEqual(0,flow.Session.CompletedOrders);
        PlanSchool(c,"review",order);c.OpenConfirmation();Assert.IsTrue(c.IsSchoolReviewOpen);
        double time=flow.Session.RemainingSeconds;float x=school.Patrol.X;
        yield return new WaitForSeconds(.2f);Assert.Less(flow.Session.RemainingSeconds,time);Assert.AreNotEqual(x,school.Patrol.X);
        Assert.IsTrue(school.ApproachLight.Visible);Assert.IsFalse(c.IsSchoolStudentOpen);
        Assert.AreEqual(DeliveryAction.None,run.Batch.Calls(0));c.Close();
        Assert.IsFalse(c.IsSchoolFirstPersonOpen);Assert.AreEqual(1,run.Batch.Delivery.BagCount);Assert.AreEqual(0,flow.Session.CompletedOrders);
        yield return null;c.OpenInteraction();PlanSchool(c,"review",order);c.OpenConfirmation();
        PutTeacherNear(school,.3f);yield return null;yield return null;
        Assert.IsTrue(run.Ended);Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.IsFalse(c.firstPerson.IsOpen);
        c.Confirm();Assert.AreEqual(0,flow.Session.CompletedOrders,"발각 뒤 남은 확인 콜백은 무시");
    }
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
    static SchoolPatrol PutTeacherAtSeconds(SchoolDeliveryController school,float seconds,bool approaching=false)
    {
        float px=school.delivery.player.position.x;int side=px>=0?-1:1;
        var patrol=new SchoolPatrol(-21,21,px+side*seconds*school.speed,approaching?-side:side,school.speed,school.detectionRange,4,7,23);
        typeof(SchoolDeliveryController).GetProperty(nameof(SchoolDeliveryController.Patrol)).SetValue(school,patrol);
        Stage1Run.Instance.SchoolPatrol=patrol;return patrol;
    }

    [UnityTest]
    public IEnumerator TeacherApproachOnlySpeaksOnForwardWarningSteps()
    {
        yield return new EnterPlayMode();
        float volume=GamePreferences.Volume("Effects"), masterVolume=GamePreferences.Volume("Master");
        bool muted=GamePreferences.Muted("Effects"), masterMuted=GamePreferences.Muted("Master");
        try
        {
            GamePreferences.SetVolume("Master",1);
            GamePreferences.SetMuted("Master",false);
            GamePreferences.SetVolume("Effects",1);
            GamePreferences.SetMuted("Effects",false);
            yield return LoadSchool();
            var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
            Assert.IsTrue(GameObject.Find("BGMPlayer").GetComponent<AudioSource>().isPlaying);
            var delivery=school.delivery;
            float doorX=delivery.doors[0].position.x;
            SetSafeSchoolPatrol(school,doorX);
            delivery.player.position=new Vector3(doorX,delivery.player.position.y,0);
            Physics2D.SyncTransforms();
            yield return CheckCorridorWithoutWarnings(school);
            yield return CheckEntryBetweenWarnings(school);
            yield return CheckCloseAndReopenWarningView(school);
            yield return CheckQuickApproachReplacesVoice(school);
            GamePreferences.SetMuted("Effects",true);
            yield return CheckSilentApproach(school);
            GamePreferences.SetMuted("Effects",false);
            GamePreferences.SetVolume("Effects",0);
            yield return CheckSilentApproach(school);
            GamePreferences.SetVolume("Effects",1);

            yield return StartDoorStudent(false,"teacher-alert",false);
            school=Object.FindFirstObjectByType<SchoolDeliveryController>();
            yield return CheckApproachThresholds(school);
            Assert.IsFalse(Stage1Run.Instance.Ended);
        }
        finally
        {
            GamePreferences.SetVolume("Effects",volume);
            GamePreferences.SetMuted("Effects",muted);
            GamePreferences.SetVolume("Master",masterVolume);
            GamePreferences.SetMuted("Master",masterMuted);
        }
        yield return new ExitPlayMode();
    }

    static IEnumerator CheckCorridorWithoutWarnings(SchoolDeliveryController school)
    {
        int notice=TeacherAlertFrame(SoundCue.TeacherApproach7), urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        var patrol=PutTeacherAtSeconds(school,7.7f,true);
        float start=patrol.X;
        yield return new WaitForSeconds(.15f);
        Assert.AreNotEqual(start,patrol.X,"복도에서도 계속 순찰한다.");
        Assert.IsFalse(school.delivery.IsSchoolFirstPersonOpen);
        yield return Until(()=>TeacherSeconds(school)<4.95f,5);
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5));
        AssertTeacherWarningStopped(school);
    }

    static IEnumerator CheckEntryBetweenWarnings(SchoolDeliveryController school)
    {
        int notice=TeacherAlertFrame(SoundCue.TeacherApproach7), urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        PutTeacherAtSeconds(school,7.7f);
        yield return null;yield return null;
        PutTeacherAtSeconds(school,6.4f,true);
        // 직전 프레임의 값이 7초 밖이어도, 문을 여는 시점의 실제 거리를 기준으로 삼는다.
        OpenTeacherWarningView(school);
        yield return null;yield return null;
        Assert.AreEqual(1,school.ApproachLight.Level);
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        AssertTeacherWarningStopped(school);
        yield return Until(()=>TeacherAlertFrame(SoundCue.TeacherApproach5)>urgent,4);
        AssertTeacherVoice("39-teacher-approach-5s");
        AssertTeacherDialogue(school,"너 누구야?");
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        school.delivery.Close();
        AssertTeacherWarningStopped(school);
    }

    static IEnumerator CheckCloseAndReopenWarningView(SchoolDeliveryController school)
    {
        int oldNotice=TeacherAlertFrame(SoundCue.TeacherApproach7);
        PutTeacherAtSeconds(school,7.7f);
        OpenTeacherWarningView(school);
        yield return null;yield return null;
        PutTeacherAtSeconds(school,6.8f,true);
        yield return Until(()=>TeacherAlertFrame(SoundCue.TeacherApproach7)>oldNotice,4);
        AssertTeacherVoice("38-teacher-approach");
        AssertTeacherDialogue(school,"거기, 교실로 들어가!");
        int notice=TeacherAlertFrame(SoundCue.TeacherApproach7), urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        school.delivery.Close();
        Assert.IsFalse(school.delivery.IsSchoolFirstPersonOpen);
        AssertTeacherWarningStopped(school);

        PutTeacherAtSeconds(school,5.65f,true);
        OpenTeacherWarningView(school);
        yield return null;yield return null;
        AssertTeacherWarningStopped(school);
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        yield return Until(()=>TeacherAlertFrame(SoundCue.TeacherApproach5)>urgent,4);
        AssertTeacherVoice("39-teacher-approach-5s");
        AssertTeacherDialogue(school,"너 누구야?");
        urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);

        school.delivery.Close();
        AssertTeacherWarningStopped(school);
        PutTeacherAtSeconds(school,4.55f,true);
        OpenTeacherWarningView(school);
        yield return null;yield return null;
        AssertTeacherWarningStopped(school);
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5));

        PutTeacherAtSeconds(school,7.7f);
        yield return Until(()=>school.ApproachLight.Level==0,4);
        PutTeacherAtSeconds(school,4.6f,true);
        yield return Until(()=>school.ApproachLight.Level==2,4);
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5));
        AssertTeacherWarningStopped(school);
    }

    static void OpenTeacherWarningView(SchoolDeliveryController school)
    {
        school.BeginDelivery();
        Assert.IsTrue(school.delivery.IsSchoolFirstPersonOpen);
    }

    static void AssertTeacherWarningStopped(SchoolDeliveryController school)
    {
        var source=TeacherWarningSource();
        Assert.IsFalse(source.isPlaying);
        Assert.IsNull(source.clip);
        Assert.IsNull(school.warning.transform.parent.GetComponentInChildren<SchoolTeacherDialogue>());
    }

    static IEnumerator CheckApproachThresholds(SchoolDeliveryController school)
    {
        var flow=GameFlowController.Instance;
        PutTeacherAtSeconds(school,7.7f,true);
        yield return null;
        int notice=TeacherAlertFrame(SoundCue.TeacherApproach7), urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        flow.SetPaused(true);float x=school.Patrol.X;
        yield return new WaitForSecondsRealtime(.25f);
        Assert.AreEqual(x,school.Patrol.X);
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        flow.SetPaused(false);
        yield return Until(()=>TeacherAlertFrame(SoundCue.TeacherApproach7)>notice,4);
        AssertTeacherVoice("38-teacher-approach");
        AssertTeacherDialogue(school,"거기, 교실로 들어가!");
        Assert.That(TeacherSeconds(school),Is.InRange(6.7f,7f));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5));
        Assert.AreEqual(1,school.ApproachLight.Level);
        yield return CheckDoorCaptionOrderLayouts(school,"거기, 교실로 들어가!","7s");
        notice=TeacherAlertFrame(SoundCue.TeacherApproach7);
        yield return Until(()=>TeacherSeconds(school)<5.4f,4);
        int token=flow.BeginLoading();x=school.Patrol.X;
        yield return new WaitForSecondsRealtime(.5f);
        Assert.AreEqual(x,school.Patrol.X);
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5));
        flow.EndLoading(token);
        yield return Until(()=>TeacherAlertFrame(SoundCue.TeacherApproach5)>urgent,4);
        AssertTeacherVoice("39-teacher-approach-5s");
        AssertTeacherDialogue(school,"너 누구야?");
        Assert.That(TeacherSeconds(school),Is.InRange(4.7f,5f));
        Assert.AreEqual(2,school.ApproachLight.Level);
        yield return CheckDoorCaptionOrderLayouts(school,"너 누구야?","5s");
        urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        yield return null;yield return null;
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5),"5초 경고를 유지하는 동안 다시 재생하지 않는다.");
    }

    static IEnumerator CheckQuickApproachReplacesVoice(SchoolDeliveryController school)
    {
        PutTeacherAtSeconds(school,7.7f);
        yield return null;yield return null;
        PutTeacherAtSeconds(school,6.9f,true);
        yield return null;yield return null;
        var source=AssertTeacherVoice("38-teacher-approach");
        var dialogue=AssertTeacherDialogue(school,"거기, 교실로 들어가!");
        Assert.Less(source.time,source.clip.length);
        int urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        PutTeacherAtSeconds(school,4.9f,true);
        yield return Until(()=>TeacherAlertFrame(SoundCue.TeacherApproach5)>urgent,4);
        Assert.AreSame(source,AssertTeacherVoice("39-teacher-approach-5s"));
        Assert.AreSame(dialogue,AssertTeacherDialogue(school,"너 누구야?"));
        int notice=TeacherAlertFrame(SoundCue.TeacherApproach7);
        urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        var group=dialogue.GetComponent<CanvasGroup>();
        yield return Until(()=>group.alpha<.95f,4);
        Assert.IsTrue(dialogue.gameObject.activeInHierarchy);
        Assert.Greater(group.alpha,0f);
        yield return Until(()=>!dialogue.gameObject.activeSelf,4);

        Assert.AreEqual(2,school.ApproachLight.Level);
        PutTeacherAtSeconds(school,5.6f);
        yield return Until(()=>school.ApproachLight.Level==1,4);
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5));
        Assert.IsFalse(source.isPlaying);
        Assert.IsFalse(dialogue.gameObject.activeSelf);

        PutTeacherAtSeconds(school,4.8f,true);
        yield return Until(()=>TeacherAlertFrame(SoundCue.TeacherApproach5)>urgent,4);
        AssertTeacherVoice("39-teacher-approach-5s");
        AssertTeacherDialogue(school,"너 누구야?");
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
    }

    static IEnumerator CheckDoorCaptionOrderLayouts(SchoolDeliveryController school,string words,string cue)
    {
        var hud=Stage1Run.Instance.hud;
        var orders=hud.ordersPanel.transform as RectTransform;
        Assert.IsTrue(DeliveryUiLayout.Visible(orders));
        try { AssertBelowApproachLight(school,AssertTeacherDialogue(school,words)); }
        finally { Capture("TeacherDialogue_"+cue+"_DoorWithOrders"); }
        if(cue=="7s")Capture("TeacherDialogue_7s_DoorWithOrders_960",960,540);

        hud.CloseOrders();
        yield return null;yield return null;
        Assert.IsFalse(DeliveryUiLayout.Visible(orders));
        try { AssertBelowApproachLight(school,AssertTeacherDialogue(school,words)); }
        finally { Capture("TeacherDialogue_"+cue+"_DoorWithoutOrders"); }

        hud.OpenOrders();
        yield return null;yield return null;
        Assert.IsTrue(DeliveryUiLayout.Visible(orders));
    }

    static RectTransform AssertTeacherDialogue(SchoolDeliveryController school,string expected)
    {
        var dialogue=school.warning.transform.parent.GetComponentInChildren<SchoolTeacherDialogue>();
        Assert.IsNotNull(dialogue,"경고 재생을 처음 관찰한 프레임부터 대사가 표시된다.");
        var panel=(RectTransform)dialogue.transform;
        var line=dialogue.GetComponentInChildren<Text>();
        Assert.AreEqual(expected,line.text);
        Assert.AreEqual(1f,dialogue.GetComponent<CanvasGroup>().alpha);
        Assert.IsFalse(dialogue.GetComponent<CanvasGroup>().blocksRaycasts);
        var root=(RectTransform)panel.parent;
        var bounds=DeliveryUiLayout.Bounds(panel,root);
        var area=root.rect;
        Assert.IsTrue(area.Contains(bounds.min) && area.Contains(bounds.max));
        bounds.min+=Vector2.one*.5f;bounds.max-=Vector2.one*.5f;
        foreach(var obstacle in DeliveryUiLayout.HudObstacles(root))
            Assert.IsFalse(bounds.Overlaps(obstacle),"타이머·주문서·상호작용 영역을 피해야 한다.");
        return panel;
    }

    static void AssertBelowApproachLight(SchoolDeliveryController school,RectTransform dialogue)
    {
        var root=(RectTransform)dialogue.parent;
        var light=DeliveryUiLayout.Bounds(school.ApproachLight.Panel,root);
        var panel=DeliveryUiLayout.Bounds(dialogue,root);
        Assert.AreEqual(light.xMax,panel.xMax,8f,"서로 다른 Canvas의 화면 안전 여백만큼 오른쪽 모서리가 달라질 수 있다.");
        Assert.That(light.yMin-panel.yMax,Is.InRange(12f,32f),"대사는 경고등 바로 아래의 여백을 유지한다.");
    }

    static AudioSource AssertTeacherVoice(string expectedClip)
    {
        var source=TeacherWarningSource();
        Assert.AreEqual("Effects",source.outputAudioMixerGroup.name);
        Assert.IsNotNull(source.clip);
        Assert.AreEqual(expectedClip,source.clip.name);
        Assert.IsTrue(source.isPlaying);
        return source;
    }

    static AudioSource TeacherWarningSource()
    {
        var audio=Object.FindFirstObjectByType<GameAudio>();
        return (AudioSource)typeof(GameAudio).GetField("teacherWarning",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(audio);
    }

    static IEnumerator CheckSilentApproach(SchoolDeliveryController school)
    {
        int notice=TeacherAlertFrame(SoundCue.TeacherApproach7), urgent=TeacherAlertFrame(SoundCue.TeacherApproach5);
        PutTeacherAtSeconds(school,7.7f);
        yield return null;yield return null;
        PutTeacherAtSeconds(school,6.9f,true);
        yield return null;yield return null;
        AssertTeacherDialogue(school,"거기, 교실로 들어가!");
        PutTeacherAtSeconds(school,4.9f,true);
        yield return null;yield return null;
        AssertTeacherDialogue(school,"너 누구야?");
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5));
        float volume=GamePreferences.Volume("Effects");
        bool muted=GamePreferences.Muted("Effects");
        GamePreferences.SetVolume("Effects",1);
        GamePreferences.SetMuted("Effects",false);
        yield return null;yield return null;
        Assert.AreEqual(notice,TeacherAlertFrame(SoundCue.TeacherApproach7));
        Assert.AreEqual(urgent,TeacherAlertFrame(SoundCue.TeacherApproach5),"범위 안에서 설정을 복원해도 지난 경고를 재생하지 않는다.");
        GamePreferences.SetVolume("Effects",volume);
        GamePreferences.SetMuted("Effects",muted);
    }

    static float TeacherSeconds(SchoolDeliveryController school) => school.Patrol.SecondsToReach(school.delivery.player.position.x);

    static int TeacherAlertFrame(SoundCue cue)
    {
        var audio=Object.FindFirstObjectByType<GameAudio>();
        var frames=(int[])typeof(GameAudio).GetField("playedFrames",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(audio);
        return frames[(int)cue];
    }
    static IEnumerator StartDoorStudent(bool cash,string bag,bool knock=true)
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        SetSchoolBatch(run,PaymentBatch(cash));var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);int room=int.Parse(order.destinationId);
        SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=order.expected},run.AttemptToken));
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);yield return null;
        school.enabled=true;c.OpenInteraction();PlanSchool(c,bag,order,overrideKnock:knock);
        Assert.IsFalse(school.ApproachLight.Visible);ReviewAndConfirmSchoolPlan(c);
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
        foreach(var pair in new[]{(7.001f,0),(7f,1),(5.001f,1),(5f,2),(0f,2),(float.PositiveInfinity,0)}) {
            light.Refresh(true,pair.Item1);Assert.AreEqual(pair.Item2,light.Level);
            Assert.AreEqual(pair.Item2==2?"5초 이내!":pair.Item2==1?"7초 이내":"경고 없음",light.transform.Find("Warning").GetComponent<Text>().text);
        }
        PutTeacherAtSeconds(school,6.6f);yield return null;yield return null;
        Assert.AreEqual(1,light.Level,"선생님이 반대쪽으로 걸어도 거리로 경고");Capture("DoorWarning_Yellow");
        PutTeacherAtSeconds(school,4.6f);yield return null;yield return null;
        Assert.AreEqual(2,light.Level);Assert.IsFalse(run.Ended);Assert.IsFalse(school.warning.gameObject.activeSelf);
        Capture("DoorWarning_Red");Capture("DoorWarning_RedSmall",960,540);yield return null;
        var root=(RectTransform)c.view.transform;var bounds=DeliveryUiLayout.Bounds(light.Panel,root);
        var payment=Object.FindFirstObjectByType<SchoolPaymentView>();
        Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds((RectTransform)payment.transform,root)));
        Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform,root)));
        Assert.Greater(bounds.center.x,0);Assert.Greater(bounds.center.y,0);
        foreach(var graphic in light.GetComponentsInChildren<Graphic>())Assert.IsFalse(graphic.raycastTarget);
        PutTeacherAtSeconds(school,8f);yield return null;yield return null;Assert.AreEqual(0,light.Level);Assert.IsTrue(light.Visible);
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
