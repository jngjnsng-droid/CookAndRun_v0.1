using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;
using SessionState=CookAndRun.Progression.SessionState;

public sealed class Stage1DeliveryTests
{
    static Meal Recipe() => new Meal {foods={new Amount("burger","햄버거")},burgers={new Burger {ingredients={new Amount("bun","빵",2),new Amount("patty","패티")}}}};
    [Test] public void BatchesHaveStableUniqueRoomsAndOnlySatisfiableRequests()
    {
        var batch=new Stage1Batch(45,"attempt");Assert.IsTrue(batch.Next(Recipe(),8000));
        for(int round=0;round<20;round++) {
            var ids=(string[])batch.OrderIds.Clone();var rooms=(int[])batch.Rooms.Clone();
            Assert.AreEqual(3,rooms.Distinct().Count());Assert.IsFalse(batch.Next(Recipe(),8000));CollectionAssert.AreEqual(rooms,batch.Rooms);
            foreach(string id in ids) {
                var o=batch.Delivery.ReadOrder(id);
                if((o.required&DeliveryAction.Door)!=0)Assert.AreEqual(DeliveryAction.None,o.required&(DeliveryAction.Bell|DeliveryAction.Knock));
                Assert.IsTrue(batch.Delivery.AddBag(new Bag {id="bag-"+id,contents=o.expected}));
                Assert.IsTrue(batch.Delivery.TryDeliver(id,"bag-"+id,o.required,batch.Delivery.Revision,true,out _,out _));
            }
            batch.Delivery.AddBag(new Bag {id="leftover-"+round,contents=Recipe()});
            Assert.IsTrue(batch.Next(Recipe(),8000));Assert.IsNotNull(batch.Delivery.ReadBag("leftover-"+round));
            Assert.IsFalse(batch.OrderIds.Intersect(ids).Any());
        }
    }
    [Test] public void EachBatchHasOneStandardAndTwoRandomQuantityOrdersWithoutChangingBuns()
    {
        var source=Recipe();
        source.foods.Add(new Amount("cola","콜라"));source.foods.Add(new Amount("fries","감자튀김"));
        source.burgers[0].ingredients.Add(new Amount("cheese","치즈"));
        source.burgers[0].ingredients.Add(new Amount("lettuce","양상추"));
        source.burgers[0].ingredients.Add(new Amount("tomato","토마토"));
        var original=source.burgers[0].ingredients.ToDictionary(a=>a.id,a=>a.count);
        var standard=TutorialBurgerConvention.BasicIngredients().ToDictionary(a=>a.id,a=>a.count);
        var plain=new Meal {foods=source.foods.Select(a=>new Amount(a.id,a.label,a.count)).ToList(),
            burgers={new Burger {ingredients=TutorialBurgerConvention.BasicIngredients()}}};
        var seen=new System.Collections.Generic.HashSet<string>();bool sawRemoval=false,sawAddition=false;
        for(int seed=0;seed<100;seed++) {
            var batch=new Stage1Batch(seed,"variation");
            for(int round=0;round<2;round++) {
                Assert.IsTrue(batch.Next(source,8000));
                for(int index=0;index<3;index++) {
                    var order=batch.Delivery.ReadOrder(batch.OrderIds[index]);
                    var actual=order.expected.burgers[0].ingredients.ToDictionary(a=>a.id,a=>a.count);
                    Assert.AreEqual(2,actual["bun"]);Assert.GreaterOrEqual(actual["patty"],1);
                    Assert.AreEqual(1,order.expected.burgers.Count);
                    CollectionAssert.AreEqual(source.foods.Select(a=>a.id+":"+a.count),order.expected.foods.Select(a=>a.id+":"+a.count));
                    int changed=0;
                    foreach(var pair in standard) {
                        int count=actual.TryGetValue(pair.Key,out var n)?n:0;
                        if(count==pair.Value)continue;
                        changed++;Assert.AreNotEqual("bun",pair.Key);Assert.AreEqual(1,Math.Abs(count-pair.Value));
                        sawRemoval|=count<pair.Value;sawAddition|=count>pair.Value;
                    }
                    if(index==0)Assert.AreEqual(0,changed);else Assert.That(changed,Is.InRange(1,2));
                    string signature=DeliveryJudge.Describe(order.expected);seen.Add(signature);
                    Assert.AreEqual(signature,DeliveryJudge.Describe(batch.Delivery.ReadOrder(order.orderId).expected),"reading must not reroll ingredients");
                    if(index>0)Assert.IsNotEmpty(DeliveryJudge.Compare(order,plain,order.required),"plain burger must not satisfy a changed order");
                    string bag="bag-"+order.orderId;
                    Assert.IsTrue(batch.Delivery.AddBag(new Bag {id=bag,contents=order.expected}));
                    Assert.IsTrue(batch.Delivery.TryDeliver(order.orderId,bag,order.required,batch.Delivery.Revision,true,out var result,out _));
                    Assert.IsTrue(result.Success);
                }
            }
        }
        Assert.Greater(seen.Count,10);Assert.IsTrue(sawRemoval);Assert.IsTrue(sawAddition);
        CollectionAssert.AreEqual(original,source.burgers[0].ingredients.ToDictionary(a=>a.id,a=>a.count),"tutorial/base recipe must remain unchanged");
    }
    [Test] public void SettlementRefusalAndReentrantCallbackNeverConsumeOrDoublePay()
    {
        var b=new Stage1Batch(2,"atomic");b.Next(Recipe(),8000);string id=b.OrderIds[0];var o=b.Delivery.ReadOrder(id);
        b.Delivery.AddBag(new Bag {id="one",contents=o.expected});int rev=b.Delivery.Revision;
        Assert.IsFalse(b.Delivery.TryDeliverAccepted(id,"one",o.required,rev,true,_=>false,null,out _,out _));
        Assert.AreEqual(1,b.Delivery.BagCount);Assert.IsFalse(b.Delivery.IsCompleted(id));Assert.AreEqual(rev,b.Delivery.Revision);
        int paid=0;
        Assert.IsTrue(b.Delivery.TryDeliverAccepted(id,"one",o.required,rev,true,r=>{
            Assert.IsFalse(b.Delivery.TryDeliver(id,"one",o.required,rev,true,out _,out _));
            Assert.IsFalse(b.Delivery.RemoveBag("one"));paid++;return true;
        },null,out _,out _));
        Assert.IsFalse(b.Delivery.TryDeliver(id,"one",o.required,rev,true,out _,out _));Assert.AreEqual(1,paid);Assert.AreEqual(0,b.Delivery.BagCount);
    }
    [Test] public void PenaltiesUseHighestRateAndWrongDeliveryStillCompletes()
    {
        var o=new DeliveryOrder {orderId="o",customerId="c",destinationId="101",expected=Recipe(),required=DeliveryAction.Hand|DeliveryAction.Bell};
        var bag=new Bag {id="b",contents=Recipe()};
        Assert.AreEqual(30,Stage1Batch.Penalty(o,bag,DeliveryAction.Hand,101));
        Assert.AreEqual(50,Stage1Batch.Penalty(o,bag,DeliveryAction.Door,101));
        Assert.AreEqual(100,Stage1Batch.Penalty(o,bag,o.required,102));
        bag.contents.burgers[0].ingredients.Clear();Assert.AreEqual(100,Stage1Batch.Penalty(o,bag,o.required,101));
        var s=new GameSession(0,true,new[]{new ChapterRules(1,300,20000)});s.StartChapter();
        Assert.IsTrue(s.TrySettleOrder(new OrderOutcome(s.RunId,1,"o",8000,new[]{new OrderViolation("bell",30),new OrderViolation("method",50)})));
        Assert.AreEqual(4000,s.ChapterRevenue);Assert.AreEqual(1,s.CompletedOrders);
    }
    [Test] public void EarlyClearAndRetryRestoreStageEntryWalletWithFreshToken()
    {
        var s=new GameSession(123,true,new[]{new ChapterRules(1,300,20000)});s.StartChapter();int old=s.RunId;
        Assert.IsFalse(s.TryFinishEarly());s.TrySettleOrder(new OrderOutcome(old,1,"one",8000));s.AdvanceTime(300);
        Assert.IsFalse(s.LastResult.Passed);Assert.IsTrue(s.RetryChapter());Assert.AreEqual(123,s.Wallet);Assert.AreEqual(0,s.ChapterRevenue);Assert.AreEqual(300,s.RemainingSeconds);
        Assert.IsTrue(s.StartChapter());Assert.IsFalse(s.TrySettleOrder(new OrderOutcome(old,1,"late",8000)));
        s.TrySettleOrder(new OrderOutcome(s.RunId,1,"new",20000));Assert.IsTrue(s.TryFinishEarly());Assert.IsFalse(s.TryFinishEarly());Assert.IsTrue(s.LastResult.Passed);
    }
    [UnityTest] public IEnumerator ThreeCustomersShareBagsAndIncomeAndStartEndingAutomatically()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Delivery_Practice.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
        var run=Stage1Run.Instance;
        Assert.IsTrue(run!=null,"공유 런타임 인스턴스");
        Assert.IsTrue(run.Batch!=null,"공유 주문 묶음");
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var f=Flow.Instance;
        Assert.IsNotNull(c,"씬 배달 Controller");Assert.IsNotNull(f,"공유 진행 관리자");
        Assert.AreEqual(3,run.Batch.Delivery.BagCount);Assert.AreEqual(3,run.Batch.Rooms.Distinct().Count());
        c.playerMovement.enabled=false;c.playerBody.simulated=false;
        Capture("ApartmentStart");
        c.OpenTravelReceipt();Assert.IsFalse(c.view.IsReceiptOpen);
        for(int i=0;i<3;i++) {
            var o=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
            // 실제 현관 상호작용이 해당 주문을 선택한다.
            c.player.position=c.doors[run.Batch.Rooms[i]-101].position;yield return null;
            c.OpenInteraction();
            if((o.required&DeliveryAction.Door)==0) {
                Assert.IsTrue(c.ActivateInteractionSlot((o.required&DeliveryAction.Bell)!=0?2:1));
                float arrivalDeadline=Time.realtimeSinceStartup+15;
                while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<arrivalDeadline)yield return null;
                Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);c.OpenInteraction();
                Assert.IsFalse(c.view.actionButtons[2].gameObject.activeSelf);
                c.ChooseDelivery(DeliveryAction.Door);Assert.IsFalse(c.view.window.activeSelf);
                Assert.IsFalse(c.ActivateInteractionSlot(2));Assert.IsFalse(c.ActivateInteractionSlot(3));
                c.ChooseDelivery(DeliveryAction.Hand);
            } else c.ChooseDelivery(DeliveryAction.Door);
            // EnterPlayMode 전후 컴파일러 클로저가 복원되지 않으므로 캡처 람다 없이 실제 봉투를 찾는다.
            string bag=null;
            foreach(string candidate in run.Batch.Delivery.BagIds)
                if(DeliveryJudge.Compare(o,run.Batch.Delivery.ReadBag(candidate).contents,o.required).Count==0) {bag=candidate;break;}
            Assert.IsNotNull(bag);
            c.SelectBag(bag);c.OpenConfirmation();
            if(i==0)Capture("DeliveryConfirmation");
            c.view.primary.onClick.Invoke();c.Confirm();Assert.NotNull(c.LastResult);Assert.IsTrue(c.LastResult.Success,string.Join(";",c.LastResult.Reasons));
            Assert.AreEqual((i+1)*8000,f.Session.ChapterRevenue);Assert.AreEqual(i+1,f.Session.CompletedOrders);
            if(i==2)break; // 마지막 정산은 결과 확인 버튼 없이 엔딩으로 연결한다.
            float until=Time.realtimeSinceStartup+20;while(!c.ReactionFinished&&Time.realtimeSinceStartup<until)yield return null;
            Assert.IsTrue(c.ReactionFinished,"수령·반응·문 닫기 후 결과 확인을 허용한다.");
            if(i==0)Capture("DeliveryResult");c.AcknowledgeResult();
            if(i<2)Assert.IsFalse(run.Batch.Outside[run.Batch.Rooms[i]-101],"완료 고객을 숨긴 뒤 직접 전달 상태가 남지 않음");
            yield return null;
        }
        Assert.AreEqual(1,run.Batch.BatchNumber);
        Assert.IsTrue(f.IsStage1EndingPending);Assert.IsFalse(run.NextBatch());
        Assert.IsFalse(run.hud.clear.gameObject.activeSelf);
        Assert.IsTrue(f.CompleteStage1Ending(f.Session.RunId));yield return null;
        Assert.IsTrue(f.Session.LastResult.Passed);Assert.AreEqual(2,run.UnlockedStage);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        Capture("StagePassed");
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator ModalClockSceneRoundTripDeadlineAndRetryAreIndependent()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Delivery.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
        var run=Stage1Run.Instance;var f=Flow.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        Assert.AreEqual(0,run.Batch.Delivery.BagCount,"본편은 연습 봉투를 지급하지 않음");
        int token=run.AttemptToken;string id=run.Batch.OrderIds[0];var o=run.Batch.Delivery.ReadOrder(id);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag {id="real",contents=o.expected},token));
        c.OpenTravelReceipt();yield return null;double seconds=f.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.15f);Assert.Less(f.Session.RemainingSeconds,seconds,"영수증 목록 조회 중 시간 진행");
        c.SelectReceipt(0);yield return null;seconds=f.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.12f);Assert.Less(f.Session.RemainingSeconds,seconds,"영수증 상세 조회 중 시간 진행");
        c.view.CloseReceipts();yield return null;yield return new WaitForSecondsRealtime(.08f);Assert.Less(f.Session.RemainingSeconds,seconds);
        f.SetPaused(true);seconds=f.Session.RemainingSeconds;yield return new WaitForSecondsRealtime(.08f);Assert.AreEqual(seconds,f.Session.RemainingSeconds);f.SetPaused(false);
        int room=run.Batch.Rooms[0];run.Batch.Call(0,room,DeliveryAction.Knock);run.Batch.Outside[room-101]=true;
        Assert.IsTrue(run.Travel("Kitchen"));
        float until=Time.realtimeSinceStartup+25;while((SceneManager.GetActiveScene().name!="Kitchen"||f.IsSwitchingScene||f.Session.LoadingDepth>0)&&Time.realtimeSinceStartup<until)yield return null;
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.AreEqual(id,run.Batch.OrderIds[0]);Assert.AreEqual(1,run.Batch.Delivery.BagCount);
        Assert.IsTrue(run.Travel("Stage1_Delivery"));
        until=Time.realtimeSinceStartup+8;while((SceneManager.GetActiveScene().name!="Stage1_Delivery"||f.IsSwitchingScene)&&Time.realtimeSinceStartup<until)yield return null;
        yield return null;
        c=Object.FindFirstObjectByType<Stage1DeliveryController>();c.OpenTravelReceipt();
        Assert.AreSame(run,Stage1Run.Instance);Assert.AreEqual(1,Object.FindObjectsByType<Stage1Run>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(DeliveryAction.Knock,run.Batch.Calls(0));Assert.IsTrue(run.Batch.Outside[room-101]);Assert.AreEqual(1,run.Batch.Delivery.BagCount);
        // 3분을 기다리는 대신 남은 시간만 주입하고, 마감 자체는 실제 Flow.LateUpdate를 통과한다.
        typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(f.Session,.01d);
        yield return new WaitForSecondsRealtime(.12f);yield return null;
        Assert.AreEqual(SessionState.Result,f.Session.State);Assert.IsTrue(run.Ended);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        Assert.IsFalse(c.view.IsReceiptOpen,"조회 중 시간이 끝나면 영수증을 닫고 정산으로 이동");
        Assert.IsTrue(run.hud.resultPanel.activeSelf);Capture("StageFailed");
        long savedWallet=f.Session.Wallet;run.Retry();
        until=Time.realtimeSinceStartup+8;while((f.IsSwitchingScene || f.Session.LoadingDepth>0 || SceneManager.GetActiveScene().name!="Kitchen")&&Time.realtimeSinceStartup<until)yield return null;
        yield return null;
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name,"본편 재도전은 요리부터 시작");
        Assert.AreNotEqual(token,run.AttemptToken);Assert.AreEqual(0,f.Session.ChapterRevenue);Assert.AreEqual(savedWallet,f.Session.Wallet,"재도전은 이미 번 재화를 보존한다.");
        Assert.AreEqual(180,f.Session.CurrentRules.DurationSeconds);Assert.That(f.Session.RemainingSeconds,Is.InRange(170d,180d));
        Assert.IsFalse(run.TryReceiveCookedBag(new Bag {id="late",contents=o.expected},token));
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator WrongRoomAndFoodCompleteOnceWithoutRecreatingConsumedBag()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Delivery.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        c.playerMovement.enabled=false;c.playerBody.simulated=false;
        int room=101;while(run.Batch.Rooms.Contains(room))room++;
        var bag=new Bag {id="wrong-food",contents=new Meal()};
        Assert.IsTrue(run.TryReceiveCookedBag(bag,run.AttemptToken));
        c.player.position=c.doors[room-101].position;yield return null;c.OpenInteraction();
        c.ChooseDelivery(DeliveryAction.Door);c.SelectBag(bag.id);c.OpenConfirmation();c.Confirm();c.Confirm();
        Assert.IsNotNull(c.LastResult);Assert.IsFalse(c.LastResult.Success);Assert.AreEqual(1,Flow.Instance.Session.CompletedOrders);
        Assert.AreEqual(0,Flow.Instance.Session.ChapterRevenue);Assert.AreEqual(100,Flow.Instance.Session.SettledOrders[0].AppliedPenaltyPercent);
        Assert.IsTrue(run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[0]));Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        Assert.IsFalse(run.TryReceiveCookedBag(bag,run.AttemptToken),"소비된 봉투의 중복 포장 콜백 거부");
        float resultDeadline=Time.realtimeSinceStartup+20;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<resultDeadline)yield return null;
        Assert.IsTrue(c.ReactionFinished);c.view.resultDetails.onClick.Invoke();Capture("WrongDelivery");
        c.AcknowledgeResult();c.Confirm();Assert.AreEqual(1,Flow.Instance.Session.CompletedOrders);
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator ProductionEntryStartsOneThreeMinuteClockBeforeKitchen()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Start.unity",new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        double before=Flow.Instance.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.15f);
        Assert.AreEqual(before,Flow.Instance.Session.RemainingSeconds,.00001,"주방 페이드 중 영업 시간 정지");
        float until=Time.realtimeSinceStartup+8;
        while((SceneManager.GetActiveScene().name!="Kitchen" || Flow.Instance.IsSwitchingScene || Flow.Instance.Session.LoadingDepth>0)&&Time.realtimeSinceStartup<until)yield return null;
        yield return null;
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(Flow.Instance.Stage1Mode);
        Assert.AreEqual(180,Flow.Instance.Session.CurrentRules.DurationSeconds);Assert.That(Flow.Instance.Session.RemainingSeconds,Is.InRange(170d,180d));
        Assert.AreEqual(3,Stage1Run.Instance.Batch.OrderIds.Length);Assert.AreEqual(0,Stage1Run.Instance.Batch.Delivery.BagCount);
        Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<Stage1Run>(FindObjectsSortMode.None).Length);
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator DeliveryReactionIsClearedBeforeOtherDoorsAndRemainingBags()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Delivery_Practice.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var view=c.view;
        Assert.AreEqual(180,Flow.Instance.Session.CurrentRules.DurationSeconds);
        c.playerMovement.enabled=false;c.playerBody.simulated=false;
        var initial=run.Batch.Delivery.BagIds;string delivered=initial[0];
        c.player.position=c.doors[run.Batch.Rooms[0]-101].position;yield return null;
        c.OpenInteraction();c.ChooseDelivery(DeliveryAction.Door);c.SelectBag(delivered);c.OpenConfirmation();c.Confirm();
        // 문 앞 전달은 성공·감액 모두 고객 초상화를 쓰므로, 이전 결과가 남는 문제를 확실히 재현한다.
        float until=Time.realtimeSinceStartup+20;while(!c.ReactionFinished&&Time.realtimeSinceStartup<until)yield return null;
        Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(view.speech.gameObject.activeSelf);
        Assert.IsFalse(view.customerPortrait.gameObject.activeSelf);Assert.IsFalse(view.resultDetails.gameObject.activeSelf);
        StringAssert.Contains("정산 금액",view.body.text);
        var settlement=Flow.Instance.Session.SettledOrders.Last();
        StringAssert.Contains($"감액 {settlement.AppliedPenaltyPercent}% (-{settlement.DiscountAmount:N0}원)",view.body.text);
        StringAssert.Contains($"정산 금액 {settlement.NetReward:+#,0;-#,0;0}원",view.body.text);
        c.AcknowledgeResult();
        Assert.IsFalse(view.speech.gameObject.activeSelf);Assert.IsFalse(view.customerPortrait.gameObject.activeSelf);
        Assert.IsFalse(view.resultDetails.gameObject.activeSelf);Assert.IsFalse(view.handoffIcon.gameObject.activeSelf);Assert.IsFalse(view.skip.gameObject.activeSelf);
        Assert.AreEqual(2,run.Batch.Delivery.BagCount);Assert.IsNull(run.Batch.Delivery.ReadBag(delivered));
        Assert.AreEqual(1,Flow.Instance.Session.CompletedOrders);
        for(int room=0;room<5;room++) {
            c.player.position=c.doors[room].position;yield return null;
            Assert.IsFalse(view.speech.gameObject.activeSelf,"다가간 문: "+(101+room));
            Assert.IsFalse(view.actionArea.activeSelf,"접근만으로 메뉴를 열지 않음");
            c.OpenInteraction();Assert.IsTrue(view.actionArea.activeSelf,"Deliver의 기존 현관 메뉴 진입을 유지");
            Assert.IsFalse(view.speech.gameObject.activeSelf);c.Close();
        }
        // 마지막으로 둘러본 105호가 이미 완료한 주문일 수 있다. 남은 봉투 검증은 실제 미완료 배달지에서 진행한다.
        int pending=0;
        while(pending<run.Batch.OrderIds.Length && run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[pending]))pending++;
        Assert.Less(pending,run.Batch.OrderIds.Length);
        c.player.position=c.doors[run.Batch.Rooms[pending]-101].position;yield return null;
        c.OpenInteraction();c.ChooseDelivery(DeliveryAction.Door);yield return null;
        Assert.IsTrue(view.bagArea.activeInHierarchy);Assert.AreEqual("남은 봉투 2",view.count.text);
        Assert.IsFalse(view.customerPortrait.gameObject.activeSelf,"가방에 이전 고객 초상화를 겹치지 않음");
        Assert.IsFalse(view.resultDetails.gameObject.activeSelf,"가방에 상세 결과 버튼을 남기지 않음");
        Assert.IsFalse(view.speech.gameObject.activeSelf);
        var visible=view.slots.Where(s=>s.gameObject.activeInHierarchy).Select(s=>s.BagId).ToArray();
        // EnterPlayMode의 도메인 재로드를 넘어가는 캡처 람다 대신 명시적인 기대 목록을 사용한다.
        var remaining=new System.Collections.Generic.List<string>(initial);remaining.Remove(delivered);
        CollectionAssert.AreEquivalent(remaining,visible);
        Capture("RemainingBagsAfterDelivery");c.Close();
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator AutomaticRequestsKeepClockAndEscapeIndependentOfBagModal()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Delivery_Practice.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
        var run=Stage1Run.Instance;var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var f=Flow.Instance;
        var previousSettings=UnityEngine.InputSystem.InputSystem.settings;
        var inputSettings=Object.Instantiate(previousSettings);
        inputSettings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        inputSettings.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        UnityEngine.InputSystem.InputSystem.settings=inputSettings;
        var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();keyboard.MakeCurrent();
        try {
        c.playerBody.simulated=false;c.player.position=c.doors[run.Batch.Rooms[0]-101].position;yield return null;
        c.OpenInteraction();yield return null;yield return null;
        Assert.IsTrue(run.hud.ordersPanel.activeSelf);Assert.IsFalse(c.view.IsReceiptOpen);
        Assert.IsFalse(c.playerMovement.enabled,"현관 상호작용 중 이동 잠금");Assert.IsFalse(f.IsClockSuspended);
        double seconds=f.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.12f);Assert.Less(f.Session.RemainingSeconds,seconds,"자동 요청 표시/행동 메뉴에서 시간 진행");
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
        UnityEngine.InputSystem.InputSystem.Update();Assert.IsTrue(keyboard.escapeKey.wasPressedThisFrame);
        c.SendMessage("Update");run.hud.SendMessage("Update");f.SendMessage("Update");
        Assert.IsFalse(run.hud.ordersPanel.activeSelf);Assert.IsFalse(c.firstPerson.IsOpen);
        Assert.IsFalse(f.Session.IsPaused,"요청사항과 상호작용을 ESC로 함께 닫고 일시정지는 켜지 않는다");
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());UnityEngine.InputSystem.InputSystem.Update();yield return null;
        c.playerMovement.enabled=false;c.playerBody.simulated=false;c.player.position=c.doors[run.Batch.Rooms[0]-101].position;yield return null;
        c.OpenInteraction();c.ChooseDelivery(DeliveryAction.Door);yield return null;seconds=f.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.12f);Assert.AreEqual(seconds,f.Session.RemainingSeconds,"가방 선택은 기존대로 시간 정지");
        c.OpenTravelReceipt();yield return null;seconds=f.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.12f);Assert.AreEqual(seconds,f.Session.RemainingSeconds,"폐지된 영수증 콜백은 가방의 시간 정지를 바꾸지 않는다");
        c.view.CloseReceipts();yield return null;seconds=f.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.12f);Assert.AreEqual(seconds,f.Session.RemainingSeconds,"가방 선택 중 시간 정지 유지");c.Close();
        yield return null;c.OpenInteraction();yield return null;
        typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(f.Session,.01d);
        yield return new WaitForSecondsRealtime(.12f);yield return null;
        Assert.IsTrue(run.Ended);Assert.IsFalse(run.hud.ordersPanel.activeSelf);Assert.IsTrue(run.hud.resultPanel.activeSelf);
        } finally {UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.settings=previousSettings;Object.Destroy(inputSettings);}
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator HudRemainsInsideWideShortAndPortraitGameViews()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage1_Delivery_Practice.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
        var hud=Stage1Run.Instance.hud;var camera=Camera.main;
        var roots=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas).ToArray();
        var modes=roots.Select(c=>c.renderMode).ToArray();var cameras=roots.Select(c=>c.worldCamera).ToArray();
        var scales=roots.Select(c=>c.scaleFactor).ToArray();var scalers=roots.Select(c=>c.GetComponent<UnityEngine.UI.CanvasScaler>()).ToArray();
        var enabled=scalers.Select(s=>s!=null&&s.enabled).ToArray();var oldTarget=camera.targetTexture;
        try {
            foreach(var size in new[]{new Vector2Int(1280,900),new Vector2Int(1920,1080),new Vector2Int(1600,900),new Vector2Int(1024,500),new Vector2Int(720,1280)}) {
                var target=new RenderTexture(size.x,size.y,24);
                try {
                    camera.targetTexture=target;
                    for(int i=0;i<roots.Length;i++) {roots[i].renderMode=RenderMode.ScreenSpaceCamera;roots[i].worldCamera=camera;roots[i].planeDistance=1;if(scalers[i]!=null)scalers[i].enabled=false;roots[i].scaleFactor=1;}
                    // 출력 대상을 바꾼 첫 렌더에서 Canvas의 실제 픽셀 사각형을 갱신한다.
                    Canvas.ForceUpdateCanvases();camera.Render();hud.RefreshResponsiveLayout();Canvas.ForceUpdateCanvases();camera.Render();
                    var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
                    Assert.IsFalse(controller.selectedReceiptLabel.gameObject.activeSelf);
                    // 합병 후 사용하지 않는 기존 수치 바 대신 실제 표시되는 타이머/버튼의 경계를 검사한다.
                    var timer=(RectTransform)typeof(Stage1HUD).GetField("timerRoot",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(hud);
                    Assert.IsNotNull(timer);Assert.IsTrue(timer.gameObject.activeInHierarchy);
                    foreach(var rect in new[]{timer,hud.modeLabel.rectTransform,
                        (RectTransform)hud.travel.transform,(RectTransform)hud.orders.transform,(RectTransform)hud.clear.transform}.Where(r=>r.gameObject.activeInHierarchy)) {
                        var corners=new Vector3[4];rect.GetWorldCorners(corners);
                        foreach(var corner in corners) {
                            var point=RectTransformUtility.WorldToScreenPoint(camera,corner);
                            Assert.That(point.x,Is.InRange(-1,size.x+1),rect.name+" 가로 잘림 "+size);
                            Assert.That(point.y,Is.InRange(-1,size.y+1),rect.name+" 세로 잘림 "+size);
                        }
                    }
                    if(size.x==1600) {
                        var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);var previous=RenderTexture.active;
                        RenderTexture.active=target;image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();
                        System.IO.Directory.CreateDirectory("Documentation/Stage1/Preview");System.IO.File.WriteAllBytes("Documentation/Stage1/Preview/ResponsiveHUD1600x900.png",image.EncodeToPNG());
                        RenderTexture.active=previous;Object.Destroy(image);
                    }
                } finally {camera.targetTexture=oldTarget;Object.Destroy(target);}
            }
        } finally {
            for(int i=0;i<roots.Length;i++) {roots[i].renderMode=modes[i];roots[i].worldCamera=cameras[i];roots[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
        }
        yield return new ExitPlayMode();
    }
    static void Capture(string name)
    {
        var camera=Camera.main;var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas).ToArray();
        var modes=canvases.Select(c=>c.renderMode).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();
        var scalers=canvases.Select(c=>c.GetComponent<UnityEngine.UI.CanvasScaler>()).ToArray();
        var enabled=scalers.Select(s=>s!=null&&s.enabled).ToArray();var scales=canvases.Select(c=>c.scaleFactor).ToArray();
        var target=new RenderTexture(1280,900,24);var previous=camera.targetTexture;var active=RenderTexture.active;var image=new Texture2D(1280,900,TextureFormat.RGB24,false);
        try {
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=1;if(scalers[i]!=null)scalers[i].enabled=false;canvases[i].scaleFactor=1;}
            var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();if(controller!=null)controller.SendMessage("LateUpdate");
            Stage1Run.Instance.hud.SendMessage("Update");
            if(controller!=null && controller.IsModalOpen)Assert.IsFalse(Stage1Run.Instance.hud.navigation.activeSelf,"하단 버튼이 배달 확인/결과를 가리지 않음");
            camera.targetTexture=target;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,900),0,0);image.Apply();
            System.IO.Directory.CreateDirectory("Documentation/Stage1/Preview");System.IO.File.WriteAllBytes("Documentation/Stage1/Preview/"+name+".png",image.EncodeToPNG());
        } finally {
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=modes[i];canvases[i].worldCamera=cameras[i];canvases[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
            camera.targetTexture=previous;RenderTexture.active=active;Object.Destroy(target);Object.Destroy(image);
        }
    }
}

