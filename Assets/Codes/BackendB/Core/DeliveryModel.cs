using System;
using System.Collections.Generic;
using System.Linq;

namespace CookAndRun.Delivery
{
    [Flags] public enum DeliveryAction { None = 0, Bell = 1, Knock = 2, Door = 4, Hand = 8 }
    public enum DeliveryPayment { Prepaid = 0, Cash = 1 }
    [Serializable] public sealed class Amount
    {
        public string id;
        public string label;
        public int count = 1;
        public Amount() { }
        public Amount(string id, string label, int count = 1) { this.id = id; this.label = label; this.count = count; }
    }
    [Serializable] public sealed class Burger
    {
        public List<Amount> ingredients = new List<Amount>();
        /// <summary>B 조리/영수증/판정 연결: 아래→위 재료 ID. 빈 목록은 기존 수량 판정, 값이 있으면 순서까지 판정한다.
        /// 번은 bottom-bun/top-bun으로 구분한다. Session에 등록할 때 복사하며 화면은 읽기만 한다.</summary>
        public List<string> layers = new List<string>();
    }
    [Serializable] public sealed class Meal
    {
        // burger 항목 수량과 burgers.Count는 일치해야 한다. 각 버거를 개별 비교한다.
        public List<Amount> foods = new List<Amount>();
        public List<Burger> burgers = new List<Burger>();
    }
    [Serializable] public sealed class Bag
    {
        public string id;
        public Meal contents = new Meal();
    }
    [Serializable] public sealed class DeliveryOrder
    {
        public string customerId;
        public string destinationId;
        public string orderId;
        public int displayPrice;
        public string requestText;
        /// <summary>학교 주문 생성 담당: 서툰 한국어로 작성한 교환학생 주문 여부. 원문 표시/학생 외형에만 쓰며 음식 판정은 expected를 읽는다.</summary>
        public bool awkwardKorean;
        /// <summary>배달 판정 담당: true면 주문하지 않은 방해 재료도 실제 재료 수량에 포함한다.</summary>
        public bool strictBurgerRecipe;
        /// <summary>주문 표시·판정 담당: true면 재료별 수량을 비교하며 아래→위 층 순서는 비교하지 않는다.
        /// Stage 4 주문에만 설정하며 주문서와 봉투 원본은 변경하지 않는다.</summary>
        public bool ignoreBurgerLayerOrder;
        public Meal expected = new Meal();
        public DeliveryAction required;
        public DeliveryAction forbidden;
        /// <summary>주문 생성 담당: 기본값은 선결제. 현금 주문은 노크/직접 전달용이며 cashReceived는 주문 생성 때 확정한 원 단위 받은 돈이다.</summary>
        public DeliveryPayment payment;
        public int cashReceived;
    }
    public sealed class DeliveryResult
    {
        public string OrderId { get; }
        public string CustomerId { get; }
        public string DestinationId { get; }
        /// <summary>수령인 판정과 정산 연결. ID를 전달한 배달에서만 실제 NPC ID와 주문의 차이를 기록한다.</summary>
        public string ActualRecipientId { get; }
        public bool WrongRecipient => ActualRecipientId != null && !string.Equals(ActualRecipientId, CustomerId, StringComparison.Ordinal);
        public string BagId { get; }
        public DeliveryAction Actions { get; }
        public IReadOnlyList<string> Reasons { get; }
        /// <summary>결과 표시 담당 읽기: 실제 음식·재료·수량 비교 사유. 빈 목록은 평가한 음식 일치이며 문자열 접두사로 분류하지 않는다.</summary>
        public IReadOnlyList<string> FoodReasons { get; }
        /// <summary>결과 표시 담당 읽기: 실제 호출·전달 요청 및 배달지 오류 사유. 빈 목록은 평가한 배달 조건 일치다.</summary>
        public IReadOnlyList<string> DeliveryReasons { get; }
        /// <summary>프론트/B 결과 분기용 읽기: 전달 직전 실제 음식·버거 재료·수량 비교 결과. 실패 문구와 무관하며 보상은 변경하지 않는다.</summary>
        public bool FoodMatches { get; }
        /// <summary>결과/A 연결 담당 읽기: 현금 오결제는 30%, 정상/선결제는 0%. 음식/행동 감액과 기존 최대비율 규칙으로 합친다.</summary>
        public int PaymentPenaltyPercent { get; }
        public IReadOnlyList<string> PaymentReasons { get; }
        public bool Success => Reasons.Count == 0;
        internal DeliveryResult(DeliveryOrder order, string bagId, DeliveryAction actions, List<string> reasons, List<string> foodReasons, List<string> deliveryReasons, List<string> paymentReasons, string actualRecipientId)
        {
            OrderId = order.orderId; CustomerId = order.customerId; DestinationId = order.destinationId;
            ActualRecipientId = actualRecipientId;
            BagId = bagId; Actions = actions; Reasons = reasons.AsReadOnly();
            FoodReasons=foodReasons.AsReadOnly();DeliveryReasons=deliveryReasons.AsReadOnly();FoodMatches=foodReasons.Count==0;
            PaymentReasons=paymentReasons.AsReadOnly();PaymentPenaltyPercent=paymentReasons.Count==0?0:30;
        }
    }
    /// <summary>UI/씬/재화에 의존하지 않는 봉투 보관 및 전달. 외부 데이터는 복사해 보관한다.</summary>
    public sealed class DeliverySession
    {
        readonly Dictionary<string, Bag> bags = new Dictionary<string, Bag>(StringComparer.Ordinal);
        readonly List<string> packingOrder = new List<string>();
        readonly Dictionary<string, DeliveryOrder> orders = new Dictionary<string, DeliveryOrder>(StringComparer.Ordinal);
        readonly Dictionary<string, DeliveryResult> results = new Dictionary<string, DeliveryResult>(StringComparer.Ordinal);
        bool committing;
        int revision;
        public int Revision => revision;
        public int BagCount => bags.Count;
        public string[] BagIds => bags.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        /// <summary>결승 포장대·대기실이 가방을 열 때 읽는다. 아직 들고 있는 봉투의 ID를 주방 인계 순서대로 복사해 반환한다.</summary>
        public string[] PackedBagIds => packingOrder.ToArray();
        public bool IsCompleted(string orderId) => orderId != null && results.ContainsKey(orderId);
        public DeliveryResult GetResult(string orderId) => results.TryGetValue(orderId, out var result) ? result : null;
        public Bag ReadBag(string id) => id != null && bags.TryGetValue(id, out var bag) ? Copy(bag) : null;
        public DeliveryOrder ReadOrder(string id) => id != null && orders.TryGetValue(id, out var o) ? Copy(o) : null;

        public bool AddOrder(DeliveryOrder order)
        {
            if (committing || order == null || string.IsNullOrWhiteSpace(order.orderId) || string.IsNullOrWhiteSpace(order.customerId) ||
                string.IsNullOrWhiteSpace(order.destinationId) || !ValidMeal(order.expected) || orders.ContainsKey(order.orderId) ||
                (order.strictBurgerRecipe && !order.ignoreBurgerLayerOrder && order.expected.burgers.Any(b => b.layers == null || b.layers.Count == 0)) ||
                !ValidMask(order.required | order.forbidden) || (order.required & order.forbidden) != 0 ||
                (order.required & (DeliveryAction.Door | DeliveryAction.Hand)) == (DeliveryAction.Door | DeliveryAction.Hand) ||
                (order.payment!=DeliveryPayment.Prepaid && order.payment!=DeliveryPayment.Cash) ||
                (order.payment==DeliveryPayment.Cash && ((order.required&DeliveryAction.Hand)==0 || order.cashReceived<10000 || order.cashReceived>50000 || order.cashReceived%1000!=0 || order.displayPrice<0 || order.displayPrice>order.cashReceived))) return false;
            orders.Add(order.orderId, Copy(order)); revision++; return true;
        }
        public bool AddBag(Bag bag)
        {
            if (committing || bag == null || string.IsNullOrWhiteSpace(bag.id) || !ValidMeal(bag.contents) || bags.ContainsKey(bag.id)) return false;
            bags.Add(bag.id, Copy(bag)); packingOrder.Add(bag.id); revision++; return true;
        }
        public bool RemoveBag(string id)
        {
            if (committing || id == null || !bags.Remove(id)) return false;
            packingOrder.Remove(id); revision++; return true;
        }
        /// <summary>0번 재조리 연결: 실패한 단일 주문만 다시 연다. 소비한 봉투는 복원하지 않고 나머지 봉투와 A 시간은 유지한다.
        /// 성공/미판정/처리 중 주문은 false. 본편의 완료·정산은 이 함수를 호출하지 않는다.</summary>
        public bool ReopenFailedTutorialOrder(string orderId)
        {
            if (committing || orderId == null || !results.TryGetValue(orderId, out var result) || result.Success) return false;
            results.Remove(orderId); revision++; return true;
        }
        // 튜토리얼 전용 체크포인트만 사용. 검사/A 수락 뒤 실제 봉투와 주문을 함께 복구한다.
        internal bool RestoreTutorial(DeliveryOrder order, Bag bag, Func<bool> accept)
        {
            if(committing || GetResult(order.orderId)?.Success!=false || !GetResult(order.orderId).FoodMatches ||
                GetResult(order.orderId).BagId!=bag.id || bags.ContainsKey(bag.id))return false;
            committing=true;
            try { if(accept==null || !accept())return false;
                bags.Add(bag.id,Copy(bag));packingOrder.Add(bag.id);orders[order.orderId]=Copy(order);results.Remove(order.orderId);revision++;return true;
            } finally {committing=false;}
        }
        public static bool ValidPlan(DeliveryAction plan)
        {
            var method = plan & (DeliveryAction.Door | DeliveryAction.Hand);
            return ValidMask(plan) && (method == DeliveryAction.Door || method == DeliveryAction.Hand);
        }
        static bool ValidMask(DeliveryAction a) => (a & ~(DeliveryAction.Bell | DeliveryAction.Knock | DeliveryAction.Door | DeliveryAction.Hand)) == 0;
        public bool TryDeliver(string orderId, string bagId, DeliveryAction plan, int expectedRevision,
            bool canInteract, out DeliveryResult result, out string rejection)
        {
            return TryDeliverAccepted(orderId,bagId,plan,expectedRevision,canInteract,null,null,out result,out rejection);
        }
        /// <summary>정산 담당 콜백이 true일 때만 봉투/완료를 함께 확정. false·오래된 입력·재진입은 소비하지 않는다.
        /// 현금 직접 전달은 changeGiven(거슬러 준 원, 0~50,000의 천원 단위)이 필수다. 부족/초과 모두 30% 사유로 확정한다.
        /// actualRecipientId는 실제 상호작용한 NPC ID다. null은 기존 주소 판정, 불일치는 공원 오배달로 판정한다.
        /// 현금 주문을 문 앞에 놓으면 기존 직접 전달 요청 위반으로 판정한다. 스튜디오는 최종 확인한 결제 방식을 chosenPayment에 전달한다.
        /// 주문과 다른 방식은 거스름돈 입력 없이 결제 오류로 확정한다. 기존 화면은 생략한다. 이 메서드는 돈을 직접 변경하지 않는다.</summary>
        public bool TryDeliverAccepted(string orderId,string bagId,DeliveryAction plan,int expectedRevision,bool canInteract,
            Func<DeliveryResult,bool> accept,string extraReason,out DeliveryResult result,out string rejection,int? changeGiven=null,DeliveryPayment? chosenPayment=null,string actualRecipientId=null)
        {
            result = null;
            rejection = "";
            if(committing) {rejection="처리 중입니다.";return false;}
            if (!canInteract) rejection = "지금은 전달할 수 없습니다. 거리·일시정지 상태를 확인하세요.";
            else if (expectedRevision != revision) rejection = "주문 또는 봉투 상태가 바뀌었습니다. 다시 선택하세요.";
            else if (orderId == null || !orders.ContainsKey(orderId) || IsCompleted(orderId)) rejection = "유효한 미완료 주문이 아닙니다.";
            else if (bagId == null || !bags.ContainsKey(bagId)) rejection = "선택한 봉투가 없습니다.";
            else if (!ValidPlan(plan)) rejection = "문 앞에 두기 또는 직접 전달 중 하나를 선택하세요.";
            if (rejection.Length != 0) return false;
            var order = orders[orderId];
            bool cashHand=order.payment==DeliveryPayment.Cash && (plan&DeliveryAction.Hand)!=0;
            bool wrongMethod=chosenPayment.HasValue && chosenPayment.Value!=order.payment;
            if(chosenPayment.HasValue && ((plan&DeliveryAction.Hand)==0 ||
                (chosenPayment!=DeliveryPayment.Cash && chosenPayment!=DeliveryPayment.Prepaid)))rejection="유효한 직접 전달 결제 방식을 선택해 주세요.";
            else if(cashHand && !wrongMethod && !changeGiven.HasValue)rejection="현금 결제를 먼저 확인해 주세요.";
            else if(changeGiven.HasValue && (wrongMethod || !cashHand || changeGiven<0 || changeGiven>50000 || changeGiven%1000!=0))rejection="유효한 거스름돈을 선택해 주세요.";
            if(rejection.Length!=0)return false;
            var foodReasons=DeliveryJudge.CompareFood(order,bags[bagId].contents);
            var deliveryReasons=DeliveryJudge.CompareRequests(order,plan);
            if(!string.IsNullOrEmpty(extraReason))deliveryReasons.Add(extraReason);
            if(actualRecipientId!=null && !string.Equals(actualRecipientId,order.customerId,StringComparison.Ordinal))
                deliveryReasons.Add("인상착의가 다른 수령인에게 전달했습니다. 오배달로 100% 감액됩니다.");
            var paymentReasons=new List<string>();
            if(wrongMethod)
                paymentReasons.Add(order.payment==DeliveryPayment.Cash?"결제 방식 오류 · 현금 주문을 선결제로 전달했습니다.":"결제 방식 오류 · 선결제 주문을 현금으로 전달했습니다.");
            else if(cashHand) {
                if(changeGiven.Value!=order.cashReceived-order.displayPrice)
                    paymentReasons.Add($"거스름돈 오류 · 정답 {order.cashReceived-order.displayPrice:N0}원 / 전달 {changeGiven.Value:N0}원 · 30% 감액됩니다.");
            }
            var reasons=foodReasons.Concat(deliveryReasons).Concat(paymentReasons).ToList();
            result = new DeliveryResult(order, bagId, plan, reasons, foodReasons, deliveryReasons, paymentReasons, actualRecipientId);
            committing=true;
            try {if(accept!=null && !accept(result)) {result=null;rejection="종료되었거나 정산이 거부되었습니다.";return false;}}
            finally {committing=false;}
            // 이벤트 호출 전에 상태를 원자적으로 확정. 오배달도 한 번 소비한다.
            bags.Remove(bagId); packingOrder.Remove(bagId); results.Add(orderId, result); revision++;
            return true;
        }
        internal static bool ValidMeal(Meal meal) => meal != null && ValidAmounts(meal.foods) && meal.burgers != null &&
            meal.burgers.All(b => b != null && ValidAmounts(b.ingredients) && ValidLayers(b)) &&
            meal.foods.Where(f => f.id == "burger").Sum(f => (long)f.count) == meal.burgers.Count;
        static bool ValidAmounts(List<Amount> amounts) => amounts != null && amounts.All(a => a != null && !string.IsNullOrWhiteSpace(a.id) && a.count > 0) &&
            amounts.GroupBy(a => a.id).All(g => g.Sum(a => (long)a.count) <= int.MaxValue);
        static bool ValidLayers(Burger burger)
        {
            if(burger.layers==null || burger.layers.Count==0)return true;
            if(burger.layers.Any(string.IsNullOrWhiteSpace))return false;
            var counts=burger.layers.GroupBy(x=>x=="bottom-bun" || x=="top-bun"?"bun":x).ToDictionary(g=>g.Key,g=>g.Count());
            var amounts=burger.ingredients.GroupBy(x=>x.id).ToDictionary(g=>g.Key,g=>g.Sum(a=>(long)a.count));
            return counts.Count==amounts.Count && counts.All(p=>amounts.TryGetValue(p.Key,out var count) && count==p.Value);
        }
        internal static List<Amount> CopyAmounts(List<Amount> values) => values.Select(a => new Amount(a.id, a.label, a.count)).ToList();
        internal static Meal Copy(Meal meal) => new Meal { foods = CopyAmounts(meal.foods), burgers = meal.burgers.Select(b => new Burger { ingredients = CopyAmounts(b.ingredients),layers=b.layers==null?new List<string>():new List<string>(b.layers) }).ToList() };
        internal static Bag Copy(Bag bag) => new Bag { id = bag.id, contents = Copy(bag.contents) };
        internal static DeliveryOrder Copy(DeliveryOrder o) => new DeliveryOrder { orderId = o.orderId, customerId = o.customerId, destinationId = o.destinationId,
            displayPrice = o.displayPrice, requestText = o.requestText,awkwardKorean=o.awkwardKorean, strictBurgerRecipe=o.strictBurgerRecipe, ignoreBurgerLayerOrder=o.ignoreBurgerLayerOrder, required = o.required, forbidden = o.forbidden, expected = Copy(o.expected),payment=o.payment,cashReceived=o.cashReceived };
    }
    public static class DeliveryJudge
    {
        static Dictionary<string, int> Counts(IEnumerable<Amount> values) => values.GroupBy(x => x.id).ToDictionary(g => g.Key, g => g.Sum(x => x.count));
        static string Signature(Burger b) => string.Join("|", Counts(b.ingredients).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key.Length + ":" + x.Key + "=" + x.Value));
        static void CompareAmounts(List<Amount> expected, List<Amount> actual, string prefix, List<string> reasons)
        {
            var e = Counts(expected); var a = Counts(actual);
            foreach (var id in e.Keys.Union(a.Keys).OrderBy(x => x, StringComparer.Ordinal))
            {
                int delta = (a.TryGetValue(id, out var av) ? av : 0) - (e.TryGetValue(id, out var ev) ? ev : 0);
                var label = expected.Concat(actual).First(x => x.id == id).label;
                if (string.IsNullOrEmpty(label)) label = id;
                if (delta < 0) reasons.Add($"{prefix}{label}: {-delta}개 부족합니다.");
                if (delta > 0) reasons.Add($"{prefix}{label}: {delta}개 추가되어 있습니다.");
            }
        }
        /// <summary>B 판정/검증 담당: 실제 음식과 주문 구성을 비교한다. 수량 단위는 개. 상태 변경 없이 차이 목록을 반환한다.</summary>
        public static List<string> CompareFood(Meal expected, Meal actual) => CompareFood(expected, actual, false);

        /// <summary>주문에 설정된 층 비교 규칙에 따라 실제 음식의 차이를 반환한다.</summary>
        public static List<string> CompareFood(DeliveryOrder order, Meal actual) => CompareFood(order.expected, actual, order.strictBurgerRecipe, order.ignoreBurgerLayerOrder);

        static List<string> CompareFood(Meal expected, Meal actual, bool strictBurgerRecipe, bool ignoreBurgerLayerOrder = false)
        {
            var reasons = new List<string>();
            CompareAmounts(expected.foods, actual.foods, "음식 · ", reasons);
            // 동일 레시피를 먼저 소거하므로 버거/재료 배열 순서와 무관하다.
            var unmatched = new List<Burger>(actual.burgers);
            var missing = new List<Burger>();
            foreach (var burger in expected.burgers.OrderByDescending(b => b.ingredients.Any(item => IsSabotageId(item.id)))
                .ThenByDescending(b => b.layers?.Count ?? 0))
            {
                string signature = Signature(burger);
                int i = unmatched.FindIndex(received =>
                {
                    var compared = strictBurgerRecipe ? received : WithoutUnrequestedSabotage(received, burger);
                    return Signature(compared) == signature &&
                        (ignoreBurgerLayerOrder || burger.layers == null || burger.layers.Count == 0 || compared.layers != null && burger.layers.SequenceEqual(compared.layers));
                });
                if (i >= 0) unmatched.RemoveAt(i); else missing.Add(burger);
            }
            missing = missing.OrderBy(Signature, StringComparer.Ordinal).ToList();
            unmatched = unmatched.OrderBy(Signature, StringComparer.Ordinal).ToList();
            for (int i = 0; i < Math.Min(missing.Count, unmatched.Count); i++) {
                var compared = strictBurgerRecipe ? unmatched[i] : WithoutUnrequestedSabotage(unmatched[i], missing[i]);
                CompareAmounts(missing[i].ingredients, compared.ingredients, $"불일치 햄버거 {i + 1} 재료 · ", reasons);
                if(!ignoreBurgerLayerOrder && missing[i].layers!=null && missing[i].layers.Count>0 &&
                    (compared.layers==null || !missing[i].layers.SequenceEqual(compared.layers)))
                    reasons.Add($"불일치 햄버거 {i+1} 쌓는 순서 · 아래부터 {LayerDescription(missing[i])} 순서여야 합니다.");
            }
            return reasons;
        }
        // 주문이 요구한 방해 재료는 정상 재료와 같은 수량·순서로 판정한다.
        static Burger WithoutUnrequestedSabotage(Burger actual, Burger expected)
        {
            bool IsUnrequested(string id) => IsSabotageId(id) && !expected.ingredients.Any(item => item.id == id);
            if (!actual.ingredients.Any(item => IsUnrequested(item.id))) return actual;
            return new Burger
            {
                ingredients = actual.ingredients.Where(item => !IsUnrequested(item.id)).ToList(),
                layers = actual.layers?.Where(id => !IsUnrequested(id)).ToList()
            };
        }

        static bool IsSabotageId(string id) => id is "spiraljelly" or "starcrisp" or "toycar" or "kimchi" or "gummybear" or "minidonut" or "doenjang" or "tofu" or "seaweed";

        public static List<string> Compare(DeliveryOrder order, Meal actual, DeliveryAction plan)
        {
            var reasons = CompareFood(order,actual);
            reasons.AddRange(CompareRequests(order,plan));return reasons;
        }
        /// <summary>결과 표시/판정 담당: 실제 행동 비트와 필수·금지 요청만 비교한다. 음식/게임 상태를 변경하지 않고 위반 목록을 반환한다.</summary>
        public static List<string> CompareRequests(DeliveryOrder order,DeliveryAction plan)
        {
            var reasons=new List<string>();
            foreach (DeliveryAction action in new[] { DeliveryAction.Bell, DeliveryAction.Knock, DeliveryAction.Door, DeliveryAction.Hand })
            {
                if ((order.required & action) != 0 && (plan & action) == 0) reasons.Add(ActionName(action) + " 필수 요청을 지키지 않았습니다.");
                if ((order.forbidden & action) != 0 && (plan & action) != 0) reasons.Add(ActionName(action) + " 금지 요청을 지키지 않았습니다.");
            }
            return reasons;
        }
        public static string ActionName(DeliveryAction a)
        {
            switch (a) { case DeliveryAction.Bell: return "벨 누르기"; case DeliveryAction.Knock: return "노크하기";
                case DeliveryAction.Door: return "문 앞에 두기"; case DeliveryAction.Hand: return "직접 전달하기"; default: return "선택 없음"; }
        }
        /// <summary>B 영수증/봉투 표시: 저장된 아래→위 순서를 한국어로 반환한다. 순서 없는 기존 주문은 빈 문자열이며 판정/재고를 변경하지 않는다.</summary>
        public static string LayerDescription(Burger burger) => burger?.layers==null?"":string.Join(" → ",burger.layers.Select(id=>id=="bottom-bun"?"밑번":id=="top-bun"?"윗번":burger.ingredients.FirstOrDefault(a=>a.id==id)?.label??id));
        public static string Describe(Meal meal) => string.Join("\n", meal.foods.Select(x => $"{x.label} {x.count}개").Concat(
            meal.burgers.Select((b, i) => $"햄버거 {i + 1} 재료: " + string.Join(", ", b.ingredients.Select(x => $"{x.label} {x.count}"))+
                (b.layers!=null && b.layers.Count>0?"\n아래→위: "+LayerDescription(b):""))));
        public static string Describe(DeliveryAction plan) => string.Join(" / ", new[] { DeliveryAction.Bell, DeliveryAction.Knock, DeliveryAction.Door, DeliveryAction.Hand }.Where(a => (plan & a) != 0).Select(ActionName));
    }
}
