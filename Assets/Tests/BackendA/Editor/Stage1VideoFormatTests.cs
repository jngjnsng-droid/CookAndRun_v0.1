using System;
using System.Collections;
using System.Linq;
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
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class Stage1VideoFormatTests
{
    static Keyboard keyboard;
    static InputSettings previousInputSettings,testInputSettings;
    [SetUp] public void Save()
    {
        UnityEditor.SessionState.SetBool("VideoFormatHadClears",PlayerPrefs.HasKey("CookAndRun.ClearedStages"));
        UnityEditor.SessionState.SetInt("VideoFormatClears",PlayerPrefs.GetInt("CookAndRun.ClearedStages"));
    }
    [TearDown] public void Restore()
    {
        if(UnityEditor.SessionState.GetBool("VideoFormatHadClears",false))PlayerPrefs.SetInt("CookAndRun.ClearedStages",UnityEditor.SessionState.GetInt("VideoFormatClears",0));
        else PlayerPrefs.DeleteKey("CookAndRun.ClearedStages");
        PlayerPrefs.Save();
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard);
        RestoreInput();
        if(Application.isPlaying)yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator RequestsKeyboardCancelAndThreeDeliveryMethods()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator EveryResidentKeepsBagArtworkAndContinuousHands()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return HandoffArtworkJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator HandoffArtworkJourney()
    {
        Application.runInBackground=true;
        var load=SceneManager.LoadSceneAsync("Stage1_Delivery");
        while(!load.isDone)yield return null;
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && Object.FindFirstObjectByType<Stage1DeliveryController>()!=null);
        yield return null;
        var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
        controller.playerMovement.enabled=false;controller.playerBody.simulated=false;
        controller.enabled=false;
        Stage1Run.Instance.hud.enabled=false;Stage1Run.Instance.hud.ordersPanel.SetActive(false);
        Stage1Run.Instance.hud.navigation.SetActive(false);
        var p=controller.firstPerson;
        for(int resident=0;resident<p.stage1Art.customers.Length;resident++) {
            var session=new DeliverySession();
            var order=new DeliveryOrder {orderId="handoff-"+resident,customerId="resident-"+resident,destinationId=(101+resident).ToString(),
                expected=Stage1Run.Instance.recipeSource.order.expected,required=DeliveryAction.Hand};
            Assert.IsTrue(session.AddOrder(order));
            Assert.IsTrue(session.AddBag(new Bag {id="bag",contents=order.expected}));
            Assert.IsTrue(session.TryDeliver(order.orderId,"bag",DeliveryAction.Hand,session.Revision,true,out var result,out _));
            p.SelectStage1Customer(resident);
            p.StartCoroutine(p.Deliver(result,"고맙습니다.",default));
            Sprite left=null,right=null;bool sawReceiving=false,sawRetraction=false,sawReleaseMid=false;
            float releaseAt=0;
            Vector2 previousLeft=Vector2.zero,previousRight=Vector2.zero;float previousTime=0,previousDelta=0;
            float deadline=Time.realtimeSinceStartup+15;
            while(p.Phase!=DeliveryPresentationPhase.Reacting && Time.realtimeSinceStartup<deadline) {
                if(p.hands.gameObject.activeSelf && p.rightHand.gameObject.activeSelf) {
                    if(left==null) {
                        left=p.hands.sprite;right=p.rightHand.sprite;
                        previousLeft=p.hands.rectTransform.anchoredPosition;previousRight=p.rightHand.rectTransform.anchoredPosition;previousTime=Time.time;
                        previousDelta=Time.deltaTime;
                    } else {
                        Assert.AreSame(left,p.hands.sprite,"인계/회수 중 왼손 원화를 교체하지 않는다.");
                        Assert.AreSame(right,p.rightHand.sprite,"인계/회수 중 오른손 원화를 교체하지 않는다.");
                        // Animate는 이전 프레임의 deltaTime을 누적한 위치를 표시한다. 촬영으로 프레임 길이가 달라져도 그 시간 폭으로 비교한다.
                        float limit=1600*Mathf.Max(Time.time-previousTime,previousDelta)+4;
                        Assert.LessOrEqual(Vector2.Distance(previousLeft,p.hands.rectTransform.anchoredPosition),limit,"왼손이 프레임 사이에 순간이동하지 않는다.");
                        Assert.LessOrEqual(Vector2.Distance(previousRight,p.rightHand.rectTransform.anchoredPosition),limit,"오른손이 프레임 사이에 순간이동하지 않는다.");
                        previousLeft=p.hands.rectTransform.anchoredPosition;previousRight=p.rightHand.rectTransform.anchoredPosition;previousTime=Time.time;
                        previousDelta=Time.deltaTime;
                    }
                    Assert.AreEqual(1,p.hands.color.a);Assert.AreEqual(1,p.rightHand.color.a);
                    Assert.AreEqual(3,p.VisibleHandFrame);
                }
                if(!sawReceiving && p.Phase==DeliveryPresentationPhase.Receiving) {
                    sawReceiving=true;
                    Assert.AreSame(p.stage1Art.customers[resident].poses[3].texture,p.envelope.sprite.texture,"건네는 봉투와 NPC가 받은 봉투는 같은 원화 텍스처다.");
                    Assert.AreEqual(1,p.envelope.color.a,"봉투를 다른 그림으로 페이드 교체하지 않는다.");
                    Assert.Less(p.TransferContinuityError,.01f,"인계 전후 봉투 네 모서리가 같은 위치다.");
                    Capture("ContinuousHandoff"+(101+resident));
                }
                if(!sawRetraction && p.Phase==DeliveryPresentationPhase.Retracting) {
                    sawRetraction=true;
                    releaseAt=Time.time;
                    Capture("ContinuousRelease"+(101+resident));
                }
                if(!sawReleaseMid && sawRetraction && Time.time-releaseAt>.45f) {
                    sawReleaseMid=true;
                    Capture("ContinuousReleaseMid"+(101+resident));
                }
                yield return null;
            }
            Assert.AreEqual(DeliveryPresentationPhase.Reacting,p.Phase);
            Assert.IsTrue(sawReceiving && sawRetraction);Assert.IsNotNull(left);Assert.IsNotNull(right);
            yield return Until(()=>p.Phase==DeliveryPresentationPhase.Finished);
            p.Close();
        }
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;
        previousInputSettings=InputSystem.settings;testInputSettings=Object.Instantiate(previousInputSettings);
        testInputSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        testInputSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings=testInputSettings;
        var load=SceneManager.LoadSceneAsync("Stage1_Delivery");while(!load.isDone)yield return null;
        yield return null;yield return null;
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage1_Delivery" && Object.FindFirstObjectByType<Stage1DeliveryController>()!=null && Stage1Run.Instance?.Batch!=null);
        var run=Stage1Run.Instance;
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        Assert.IsNotNull(c,"입력 검사 시작 씬="+SceneManager.GetActiveScene().name);
        Assert.IsNotNull(run,"Stage1 공유 Run 초기화");
        Assert.IsNotNull(c.view,"현관 View 연결");
        var music=GameObject.Find("BGMPlayer").GetComponent<AudioSource>();
        Assert.AreEqual("DeliveryBGM",music.clip.name);Assert.IsTrue(music.loop && music.playOnAwake && music.isPlaying);
        Assert.AreEqual(.2f,music.volume,.001f);
        music.mute=true;
        var view=c.view;
        Assert.IsNotNull(view.minimapHud,"이동 화면 오른쪽 위 지도 연결");
        var minimap=view.minimapHud.GetComponent<DeliveryMinimap>();
        keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
        c.playerBody.simulated=false;c.playerMovement.enabled=false;
        // 실제 주문 생성기를 쓰되 테스트에서만 난수 입력을 고정해 세 전달 방식을 모두 검증한다.
        Stage1Batch batch=null;
        for(int seed=0;seed<100;seed++) {
            var candidate=new Stage1Batch(seed,"video-format");candidate.Next(run.recipeSource.order.expected,run.orderReward);
            if(candidate.OrderIds.Select(id=>candidate.Delivery.ReadOrder(id).required).Distinct().Count()==3){batch=candidate;break;}
        }
        Assert.IsNotNull(batch);
        var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        typeof(Stage1Run).GetField("<Batch>k__BackingField",fields).SetValue(run,batch);
        typeof(Stage1DeliveryController).GetField("lastBatch",fields).SetValue(c,-1);run.NotifyChanged();
        yield return null;yield return null;
        Assert.IsFalse(view.receiptButton.gameObject.activeSelf);
        Assert.IsFalse((bool)typeof(Stage1HUD).GetField("orderArrivalVisible",fields).GetValue(run.hud),"배달에서는 새 주문 알림을 띄우지 않는다.");
        Assert.AreEqual(5,c.firstPerson.stage1Art.customers.Length);
        Assert.AreEqual(5,c.firstPerson.stage1Art.customers.Select(r=>r.noOrderLine).Distinct().Count());
        Assert.AreEqual(5,c.firstPerson.stage1Art.customers.Select(r=>r.successLine).Distinct().Count());
        Assert.AreEqual(5,c.firstPerson.stage1Art.customers.Select(r=>r.failureLine).Distinct().Count());
        run.hud.orders.onClick.Invoke();yield return null;
        var panel=(RectTransform)run.hud.ordersPanel.transform;
        Assert.Greater(panel.rect.width,panel.rect.height);
        var foodSection = panel.Find("FoodSection").GetComponent<Button>();
        var deliverySection = panel.Find("DeliverySection").GetComponent<Button>();
        var tabs=panel.Find("Orders").GetComponentsInChildren<Button>();Assert.AreEqual(3,tabs.Length);
        int selected=run.SelectedOrder;
        foreach(var tab in tabs) {
            tab.onClick.Invoke();yield return null;
            var details=panel.Find("OrderViewport/Details");
            Assert.IsNotNull(details.Find("CookingHeading"));
            Assert.IsNull(details.Find("DeliveryHeading"));
            Assert.IsNotNull(details.Find("Destination"));
            deliverySection.onClick.Invoke();
            yield return null;
            Assert.IsNotNull(details.Find("DeliveryHeading"));
            foodSection.onClick.Invoke();
            yield return null;
        }
        Assert.AreEqual(selected,run.SelectedOrder,"탭은 조회만 변경한다.");
        Capture("Stage1WideRequests");run.hud.ordersClose.onClick.Invoke();yield return null;
        Assert.IsFalse(run.hud.ordersPanel.activeSelf);

        c.player.position=c.doors[run.Batch.Rooms[0]-101].position;yield return null;
        yield return Press(c,run.hud,Key.F);Assert.IsTrue(c.firstPerson.IsOpen);
        Assert.IsFalse(run.hud.TimerRect.gameObject.activeSelf);
        Assert.IsTrue(minimap.HiddenForFirstPerson);
        Assert.IsFalse(view.receiptButton.gameObject.activeSelf);
        Capture("Stage1FirstPersonVideoFormat");
        yield return Press(c,run.hud,Key.Escape);Assert.IsFalse(c.firstPerson.IsOpen);
        yield return null;Assert.IsFalse(run.hud.ordersPanel.activeSelf);
        Assert.IsFalse(minimap.HiddenForFirstPerson);

        // 각 호수가 주문 없는 경우에도 다섯 주민 모두 호출과 대화가 가능해야 한다.
        var deliveryBatch=run.Batch;
        for(int house=0;house<5;house++) {
            Stage1Batch noOrderBatch=null;
            for(int seed=0;seed<100;seed++) {
                var candidate=new Stage1Batch(seed,"no-order-"+house);candidate.Next(run.recipeSource.order.expected,run.orderReward);
                if(!candidate.Rooms.Contains(house+101)){noOrderBatch=candidate;break;}
            }
            typeof(Stage1Run).GetField("<Batch>k__BackingField",fields).SetValue(run,noOrderBatch);
            typeof(Stage1DeliveryController).GetField("lastBatch",fields).SetValue(c,-1);run.NotifyChanged();
            c.player.position=c.doors[house].position;yield return null;
            yield return Press(c,run.hud,Key.F);yield return Press(c,run.hud,Key.Digit1);
            yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available && view.actionArea.activeSelf);
            Assert.IsTrue(c.firstPerson.npc.gameObject.activeSelf);Assert.AreEqual(house,c.firstPerson.Stage1CustomerIndex);
            Assert.IsFalse(c.firstPerson.notice.gameObject.activeSelf,"주민은 말없이 기다린다.");
            Assert.IsTrue(view.actionButtons[3].gameObject.activeSelf);Assert.IsFalse(run.hud.ordersPanel.activeSelf);
            Assert.AreEqual(DeliveryAction.Knock,run.Batch.CallsAt(house+101));
            Assert.IsTrue(Enumerable.Range(0,3).All(i=>run.Batch.Calls(i)==DeliveryAction.None),"다른 집 호출은 원래 주문의 호출 기록을 변경하지 않는다.");
            Assert.IsTrue(c.customers.All(npc=>!npc.enabled));Capture("Stage1ResidentNoOrder"+(house+101));
            if(house>=3) {
                // 주문 없는 집도 손 전달/문 앞 두기 선택과 취소가 가능하다.
                // 오배달 감액은 Stage1FoodJudgementTests에서 검사하며 여기서는 세 정상 전달을 위한 회차를 보존한다.
                var deliveryOrder=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]);
                string wrongBag="wrong-house-"+house;
                Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=wrongBag,contents=deliveryOrder.expected},run.AttemptToken));
                if(house==3) {
                    yield return Press(c,run.hud,Key.Escape);yield return Press(c,run.hud,Key.F);
                    Assert.IsTrue(view.actionButtons[2].gameObject.activeSelf);
                    yield return Press(c,run.hud,Key.Digit3);
                } else yield return Press(c,run.hud,Key.Digit1);
                Assert.IsTrue(view.bagArea.activeSelf);Assert.IsFalse(run.hud.ordersPanel.activeSelf);
                view.slots.First(slot=>slot.BagId==wrongBag).button.onClick.Invoke();
                view.primary.onClick.Invoke();
                Assert.IsNotNull(run.Batch.Delivery.ReadBag(wrongBag));
                Assert.IsFalse(run.hud.ordersPanel.activeSelf);
                c.Close();yield return null;
                Assert.IsNull(c.LastResult);Assert.AreEqual(0,GameFlowController.Instance.Session.CompletedOrders);
                Assert.IsTrue(run.Batch.Delivery.RemoveBag(wrongBag));
            }
            if(house<3)yield return Press(c,run.hud,Key.Escape);
            Assert.IsFalse(c.firstPerson.IsOpen);
        }
        typeof(Stage1Run).GetField("<Batch>k__BackingField",fields).SetValue(run,deliveryBatch);
        typeof(Stage1DeliveryController).GetField("lastBatch",fields).SetValue(c,-1);run.NotifyChanged();yield return null;

        var orders=run.Batch.OrderIds.Select(id=>run.Batch.Delivery.ReadOrder(id)).ToArray();
        var actions=DeliveryAction.None;
        for(int i=0;i<orders.Length;i++) {
            var order=orders[i];actions|=order.required;
            string bag="video-format-"+i;
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=order.expected},run.AttemptToken));
            c.player.position=c.doors[int.Parse(order.destinationId)-101].position;yield return null;
            yield return Press(c,run.hud,Key.F);
            var details=panel.Find("OrderViewport/Details");
            StringAssert.Contains(order.destinationId,details.Find("Destination").GetComponent<Text>().text);
            Assert.IsNull(details.Find("CookingHeading"));
            string methodCondition = (order.required & DeliveryAction.Door) != 0 ? "AtDoorCaption" : "HandOverCaption";
            Assert.IsNotNull(details.Find(methodCondition), "현관 요청창은 이 주문의 실제 전달 조건을 표시한다.");
            if((order.required&DeliveryAction.Door)!=0)yield return Press(c,run.hud,Key.Digit3);
            else {
                yield return Press(c,run.hud,(order.required&DeliveryAction.Bell)!=0?Key.Digit2:Key.Digit1);
                yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available && view.actionArea.activeSelf);
                yield return Press(c,run.hud,Key.Digit1);
            }
            Assert.IsTrue(view.bagArea.activeSelf);
            Assert.IsTrue(run.hud.ordersPanel.activeSelf,"전달 방식 선택 후에도 요청창은 유지한다.");
            view.slots.First(slot=>slot.BagId==bag).button.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsFalse(DeliveryUiLayout.Bounds(panel,(RectTransform)view.transform).Overlaps(DeliveryUiLayout.Bounds((RectTransform)view.window.transform,(RectTransform)view.transform)),"가방 창과 요청창은 겹치지 않는다.");
            Capture("Stage1RequestsDuringBagSelection"+i);
            view.primary.onClick.Invoke();yield return null;
            Assert.IsTrue(run.hud.ordersPanel.activeSelf,"전달 확인 중에도 요청창은 유지한다.");
            view.primary.onClick.Invoke();
            if(i==orders.Length-1) {
                yield return Until(()=>GameFlowController.Instance.IsStageClearPending);
                Assert.IsTrue(c.LastResult.Success);Assert.AreEqual(3,GameFlowController.Instance.Session.CompletedOrders);
                Assert.IsFalse(GameFlowController.Instance.IsEndingPending,"마지막 정산 뒤 클리어 확인을 기다린다.");
                break;
            }
            yield return Delay(.5f);Capture("Stage1Offering"+i);
            if((order.required&DeliveryAction.Door)!=0) {
                yield return Until(()=>c.firstPerson.BagGrounded);
                Assert.IsNotNull(c.firstPerson.envelope.sprite);Assert.IsNotNull(c.firstPerson.envelope.sprite.texture);
                Assert.AreSame(c.firstPerson.stage1Art.bag,c.firstPerson.envelope.sprite);
                Assert.IsTrue(c.firstPerson.envelope.sprite.texture.GetPixels32().Any(color=>color.a>192 && color.r>color.g && color.g>color.b && color.r>80 && color.r<240),"흰 사각형이 아닌 갈색 봉투 픽셀을 사용한다.");
                Assert.Greater(c.firstPerson.envelope.transform.GetSiblingIndex(),c.firstPerson.door.transform.GetSiblingIndex(),"봉투는 현관 벽/문보다 앞에 그린다.");
                var floorPosition=c.firstPerson.envelope.rectTransform.anchoredPosition;
                yield return Until(()=>c.firstPerson.GroundReleaseTick>=0);
                Assert.Greater(c.firstPerson.GroundReleaseTick,c.firstPerson.GroundContactTick);
                yield return Delay(.35f);
                Assert.Less(Vector2.Distance(floorPosition,c.firstPerson.envelope.rectTransform.anchoredPosition),.01f,"접지 후 손이 빠져도 봉투가 미끄러지지 않는다.");
                yield return Delay(.4f);
                Capture("Stage1GroundedPaperBag");
            } else {
                yield return Until(()=>c.firstPerson.EnvelopeOwnedByNpc);Capture("Stage1SharedGrip"+i);
                Assert.GreaterOrEqual(c.firstPerson.SharedSupportSeconds,.25f);
                var handPosition=c.firstPerson.hands.rectTransform.anchoredPosition;
                var bagPosition=c.firstPerson.envelope.rectTransform.anchoredPosition;
                var handSprite=c.firstPerson.hands.sprite;
                yield return Delay(.12f);
                Assert.Less(Vector2.Distance(handPosition,c.firstPerson.hands.rectTransform.anchoredPosition),.01f,"인계 순간에는 손을 같은 접점에서 지지한다.");
                Assert.Less(Vector2.Distance(bagPosition,c.firstPerson.envelope.rectTransform.anchoredPosition),.01f,"인계 순간 봉투가 튀지 않는다.");
                Assert.AreSame(handSprite,c.firstPerson.hands.sprite,"잡고 있는 동안 손 원화가 급변하지 않는다.");
                Capture("Stage1SharedGripMid"+i);
            }
            yield return Until(()=>c.firstPerson.Phase==DeliveryPresentationPhase.Reacting);
            float reactionStart=Time.time;
            int resident=int.Parse(order.destinationId)-101;
            Assert.AreEqual(c.firstPerson.stage1Art.customers[resident].successLine,c.firstPerson.notice.text);
            Capture("Stage1ResidentSuccess"+(resident+101));
            yield return Until(()=>c.firstPerson.Phase!=DeliveryPresentationPhase.Reacting);
            Assert.Less(Time.time-reactionStart,3f,"주민 대사는 3초 안에 마친다.");
            yield return Until(()=>c.ReactionFinished);
            Assert.IsFalse(run.Batch.Outside[resident]);Assert.IsTrue(c.customers.All(npc=>!npc.enabled));
            Assert.IsTrue(c.LastResult.Success,string.Join(" / ",c.LastResult.Reasons));
            Assert.IsTrue(view.resultDetails.gameObject.activeSelf);
            Assert.IsFalse(view.speech.gameObject.activeSelf,"결과 창에 NPC 대사 박스를 남기지 않는다.");
            Assert.IsFalse(c.firstPerson.noticeBubble.gameObject.activeSelf);
            view.resultDetails.onClick.Invoke();Assert.AreEqual("요약 보기",view.resultDetails.GetComponentInChildren<Text>().text);
            view.resultDetails.onClick.Invoke();Assert.AreEqual("상세 보기",view.resultDetails.GetComponentInChildren<Text>().text);
            view.primary.onClick.Invoke();yield return null;
            Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(run.hud.TimerRect.gameObject.activeSelf);
            if((order.required&DeliveryAction.Door)!=0) {
                var placed=c.doorBags[resident];var map=Object.FindFirstObjectByType<Stage1CameraFollow>().map;
                Assert.IsTrue(placed.enabled);Assert.AreEqual(map.sortingLayerID,placed.sortingLayerID);
                Assert.Greater(placed.sortingOrder,map.sortingOrder);Assert.GreaterOrEqual(placed.sortingOrder,30);
                Capture("Stage1WorldPlacedBag");
            }
        }
        Assert.AreEqual(DeliveryAction.Bell|DeliveryAction.Knock|DeliveryAction.Door|DeliveryAction.Hand,actions);
        RestoreInput();
    }
    static void RestoreInput()
    {
        if(previousInputSettings!=null)InputSystem.settings=previousInputSettings;
        if(testInputSettings!=null)Object.DestroyImmediate(testInputSettings);
        previousInputSettings=testInputSettings=null;
    }
    static IEnumerator Press(Stage1DeliveryController controller,Stage1HUD hud,Key key)
    {
        _=keyboard[key].wasPressedThisFrame;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));InputSystem.Update();
        // HUD가 먼저 ESC를 받는 순서에서도 현관 취소 입력이 전달되는지 검증한다.
        hud.SendMessage("Update");controller.SendMessage("Update");yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
    }
    // EditMode 진입형 테스트에서도 실제 플레이 프레임으로 기다려 중간 포즈를 촬영한다.
    static IEnumerator Delay(float seconds)
    {
        float end=Time.time+seconds,deadline=Time.realtimeSinceStartup+15;
        while(Time.time<end && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.GreaterOrEqual(Time.time,end,"연출 대기 중 게임 시간이 멈추면 검사도 제한 시간 내 실패한다.");
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+25;
        while(!ready() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(ready(),"Stage1 정상 조작 경로 대기 초과");
    }
    static void Capture(string name)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage1VideoFormat/"+name+".png",1280,720});
    }
}
