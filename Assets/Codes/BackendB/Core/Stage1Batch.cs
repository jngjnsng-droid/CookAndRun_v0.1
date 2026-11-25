using System;
using System.Linq;

namespace CookAndRun.Delivery
{
    /// <summary>STAGE1의 세 고객/공유 봉투/주문 묶음. 시간·돈은 기존 진행 관리자가 소유한다.</summary>
    public sealed class Stage1Batch
    {
        public DeliverySession Delivery { get; } = new DeliverySession();
        public int BatchNumber { get; private set; }
        public string[] OrderIds { get; private set; } = new string[0];
        public int[] Rooms { get; private set; } = new int[0];
        public bool[] Outside { get; } = new bool[5];
        public bool[] LeftBags { get; } = new bool[5];
        DeliveryAction[] calls = new DeliveryAction[3];
        readonly DeliveryAction[] houseCalls = new DeliveryAction[5];
        readonly Random random;
        readonly string attempt;
        bool schoolBatch;
        const int Stage4MinimumPatties = 3;
        static readonly (string Id, string Label)[] Stage4Colas =
        {
            ("cola", "일반 콜라 캔"),
            ("cola-bottle", "일반 콜라 페트"),
            ("zero-cola", "제로 콜라 캔"),
            ("zero-cola-bottle", "제로 콜라 페트"),
        };
        public bool AllCompleted => OrderIds.Length > 0 && OrderIds.All(Delivery.IsCompleted);
        public Stage1Batch(int seed, string attemptId) { random=new Random(seed); attempt=attemptId; }

        /// <summary>0번 시작 담당이 기존 튜토리얼 주문 하나를 실제 배달 세션에 등록한다. 연습 봉투/본편 세 주문은 생성하지 않는다.
        /// 중복/잘못된 주문이면 false로 무변경이다. 표시 담당은 OrderIds/Delivery를 읽는다.</summary>
        public bool InitializeTutorial(DeliveryOrder source)
        {
            if (OrderIds.Length != 0 || !Delivery.AddOrder(source)) return false;
            OrderIds = new[] { source.orderId }; return true;
        }

        /// <summary>B 시작 담당: 주택가 데이터의 주문을 공통 세션에 복사한다. 주소 배열 순서는 월드의 다섯 집과 같다.
        /// 내부 Rooms는 기존 다섯 슬롯(101~105)이며 실제 판정 주소는 주문 destinationId다. 잘못된 데이터는 무변경 false.</summary>
        public bool InitializeStage(DeliveryOrder[] sources,string[] addresses)
        {
            if(OrderIds.Length!=0 || sources==null || sources.Length<1 || sources.Length>5 || addresses==null || addresses.Length!=5 ||
                addresses.Distinct().Count()!=5 || sources.Any(o=>o==null || !addresses.Contains(o.destinationId)) ||
                sources.Select(o=>o.destinationId).Distinct().Count()!=sources.Length)return false;
            var probe=new DeliverySession();
            if(sources.Any(o=>!probe.AddOrder(o)))return false;
            Rooms=sources.Select(o=>101+Array.IndexOf(addresses,o.destinationId)).ToArray();
            OrderIds=new string[sources.Length];calls=new DeliveryAction[sources.Length];BatchNumber=1;
            for(int i=0;i<sources.Length;i++) {
                var o=probe.ReadOrder(sources[i].orderId);
                o.orderId=$"s3-{attempt}-c{i}";OrderIds[i]=o.orderId;Delivery.AddOrder(o);
            }
            return true;
        }

        /// <summary>Stage 4 회차 시작 담당: 레시피 유형별 한 건을 뽑고 서로 다른 주민을 배정한다.
        /// addresses와 residentIds는 같은 순서의 주소와 고유 NPC ID다. 회차 주문에 ID를 저장한다. 잘못된 입력이나 재호출은 false다.</summary>
        public bool InitializeStage4(DeliveryOrder[] candidates, string[] addresses, string[] residentIds)
        {
            if (OrderIds.Length != 0 || candidates == null || candidates.Any(order => order == null) ||
                addresses?.Length != 5 || residentIds?.Length != addresses.Length ||
                residentIds.Any(string.IsNullOrWhiteSpace) || residentIds.Distinct().Count() != residentIds.Length)
                return false;
            var groups = candidates.Where(order => DeliverySession.ValidMeal(order.expected))
                .GroupBy(order => order.destinationId)
                .Select(group => group.Select(order => (Order: order, Patties: CountPatties(order.expected))).ToArray())
                .ToArray();
            if (groups.Length != 3) return false;

            var combinations = (from first in groups[0]
                                from second in groups[1]
                                from third in groups[2]
                                where first.Patties + second.Patties + third.Patties >= Stage4MinimumPatties
                                select new[] { first.Order, second.Order, third.Order }).ToArray();
            if (combinations.Length == 0) return false;
            var selected = combinations[random.Next(combinations.Length)].Select(DeliverySession.Copy).ToArray();
            var residents = Enumerable.Range(0, residentIds.Length).ToArray();
            Shuffle(residents);
            for (int i = 0; i < selected.Length; i++)
            {
                selected[i].destinationId = addresses[residents[i]];
                selected[i].customerId = residentIds[residents[i]];
            }
            var colas = Stage4Colas.ToArray();
            Shuffle(colas);
            int colaIndex = 0;
            foreach (var order in selected)
            {
                var foods = order.expected.foods;
                int index = foods.FindIndex(IsStage4Cola);
                if (index < 0) continue;
                var sourceLabel = foods[index].label;
                var cola = colas[colaIndex++];
                foods.RemoveAll(IsStage4Cola);
                foods.Insert(index, new Amount(cola.Id, cola.Label, 1));
                // 기존 레시피·배달 문구는 유지하고 음료명만 확정된 선택과 맞춘다.
                if (!string.IsNullOrEmpty(sourceLabel))
                    order.requestText = order.requestText?.Replace(sourceLabel, cola.Label);
            }
            Shuffle(selected);
            return InitializeStage(selected, addresses);
        }

        static long CountPatties(Meal meal) => meal.burgers.SelectMany(burger => burger.ingredients)
            .Where(ingredient => ingredient.id == "patty").Sum(ingredient => (long)ingredient.count);

        static bool IsStage4Cola(Amount amount) => Stage4Colas.Any(cola => cola.Id == amount.id);

        /// <summary>B 회차 시작 담당: 다섯 집 원본에서 왼쪽 1~2건, 오른쪽 2~1건을 중복 없이 한 번 추첨한다.
        /// 주문 ID/내용은 이후 주방·포장·배달이 같은 Delivery에서 읽는다. 재호출/원본 누락은 false, 기존 회차는 유지한다.</summary>
        public bool InitializeNeighborhood(DeliveryOrder[] profiles, string[] addresses)
        {
            if (OrderIds.Length != 0 || profiles == null || profiles.Length != 5 || addresses == null || addresses.Length != 5) return false;
            var left=new[]{0,1}.OrderBy(_=>random.Next()).ToArray();
            var right=new[]{2,3,4}.OrderBy(_=>random.Next()).ToArray();
            int count=random.Next(1,3);
            var chosen=left.Take(count).Concat(right.Take(3-count));
            return InitializeStage(chosen.Select(i=>profiles.First(o=>o.destinationId==addresses[i])).ToArray(),addresses);
        }

        /// <summary>최초 또는 이전 세 주문 완료 후에만 새 묶음을 만든다. 첫 주문은 모든 기본 재료 1개씩(빵은 위·아래 2개), 나머지는 빵을 제외한 재료 1~2종을 ±1개 변경한다. 남은 봉투는 보존한다.</summary>
        public bool Next(Meal recipe, int reward, bool school = false)
        {
            if(OrderIds.Length!=0 && !AllCompleted || !DeliverySession.ValidMeal(recipe) || reward<0) return false;
            int[] shuffled={101,102,103,104,105};
            for(int i=4;i>0;i--) {int j=random.Next(i+1);int n=shuffled[i];shuffled[i]=shuffled[j];shuffled[j]=n;}
            Rooms=shuffled.Take(3).ToArray();BatchNumber++;
            schoolBatch=school;
            int awkward=school?random.Next(3):-1;
            int[] profiles={0,1,2},drinks={0,1,2};
            int[] schoolMethods={0,0,0}; // 0 놓기, 1 선결제 대면, 2 현금 대면
            if(school) {
                Shuffle(profiles);Shuffle(drinks);
                for(int i=0;i<3;i++)schoolMethods[i]=i==awkward?random.Next(1,3):random.Next(3);
                // 방식별 하나씩은 강제하지 않되 세 건이 전부 같은 유형인 묶음은 피한다.
                if(schoolMethods.Distinct().Count()==1)schoolMethods[(awkward+random.Next(1,3))%3]=0;
            }
            OrderIds=new string[3];Array.Clear(calls,0,3);Array.Clear(houseCalls,0,5);Array.Clear(Outside,0,5);Array.Clear(LeftBags,0,5);
            for(int i=0;i<3;i++) {
                int request=random.Next(3);
                OrderIds[i]=$"s{(school?2:1)}-{attempt}-b{BatchNumber}-c{i}";
                var o=new DeliveryOrder {orderId=OrderIds[i],customerId=(school?"stage2-student-":"stage1-customer-")+i,
                    destinationId=Rooms[i].ToString(),displayPrice=reward,expected=OrderMeal(recipe,i!=0),
                    required=request==0?DeliveryAction.Door:DeliveryAction.Hand|(request==1?DeliveryAction.Bell:DeliveryAction.Knock),
                    forbidden=request==0?DeliveryAction.Bell|DeliveryAction.Knock:request==2?DeliveryAction.Bell:DeliveryAction.None,
                    requestText=request==0?"벨·노크 없이 문 앞에 놓아주세요.":request==1?"벨을 누르고 직접 전달해주세요.":"벨 대신 노크한 뒤 직접 전달해주세요."};
                foreach(var food in o.expected.foods)if(food.id=="cola")food.label="일반 콜라(캔)";
                if(school) {
                    o.expected=OrderMeal(recipe,false);
                    SchoolBurger(o.expected,profiles[i]);
                    SchoolFoods(o.expected,drinks[i]);
                    // 방식별 고정 할당 없이 추첨한다. 교환학생은 기존 대면 등장 계약을 유지한다.
                    bool doorstep=schoolMethods[i]==0;
                    bool knock=!doorstep || random.Next(2)==0;
                    o.required=(doorstep?DeliveryAction.Door:DeliveryAction.Hand)|(knock?DeliveryAction.Knock:DeliveryAction.None);
                    o.forbidden=knock?DeliveryAction.None:DeliveryAction.Knock;
                    o.payment=schoolMethods[i]==2?DeliveryPayment.Cash:DeliveryPayment.Prepaid;
                    o.cashReceived=o.payment==DeliveryPayment.Cash?random.Next(10,51)*1000:0;
                    o.awkwardKorean=i==awkward;
                    o.requestText=SchoolOrderWording.Describe(o,o.awkwardKorean);
                }
                if(!Delivery.AddOrder(o)) throw new InvalidOperationException("STAGE1 주문 생성 실패");
            }
            return true;
        }
        /// <summary>B 결승 주방이 회차 시작에 한 번 호출한다. 원본 한 버거 세트와 주문당 보상(원)으로
        /// 제1~3대기실(슬롯 101~103)의 확정 주문을 등록한다. 현금은 천원 단위로 거슬러 주므로 보상도 같은 단위로 받는다.
        /// 잘못된 입력이나 재호출은 false이며 기존 주문과 봉투를 보존한다.</summary>
        public bool InitializeStudio(Meal recipe, int reward)
        {
            if (OrderIds.Length != 0 || reward < 0 || reward > 50000 || reward % 1000 != 0 ||
                !DeliverySession.ValidMeal(recipe) || recipe.burgers.Count != 1)
                return false;

            int[] burgerProfiles = { 0, 1, 2 };
            int[] drinkProfiles = { 0, 1, 2 };
            Shuffle(burgerProfiles);
            Shuffle(drinkProfiles);
            Rooms = new[] { 101, 102, 103 };
            OrderIds = new string[Rooms.Length];
            for (int i = 0; i < Rooms.Length; i++)
            {
                var meal = OrderMeal(recipe, false);
                meal.burgers[0].layers.Clear();
                SchoolBurger(meal, burgerProfiles[i]);
                SchoolFoods(meal, drinkProfiles[i]);
                var order = new DeliveryOrder
                {
                    orderId = $"s5-{attempt}-room{i + 1}",
                    customerId = $"stage5-guest-{i + 1}",
                    destinationId = Rooms[i].ToString(),
                    displayPrice = reward,
                    expected = meal,
                    awkwardKorean = i == 0,
                    required = DeliveryAction.Hand,
                    payment = random.Next(2) == 0 ? DeliveryPayment.Prepaid : DeliveryPayment.Cash
                };
                if (order.payment == DeliveryPayment.Cash)
                    order.cashReceived = random.Next(Math.Max(10, reward / 1000), 51) * 1000;
                order.requestText = SchoolOrderWording.Describe(order, order.awkwardKorean);
                if (!Delivery.AddOrder(order))
                    throw new InvalidOperationException("결승 대기실 주문 생성 실패");
                OrderIds[i] = order.orderId;
            }
            BatchNumber = 1;
            return true;
        }

        void Shuffle<T>(T[] values)
        {
            for (int i = values.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (values[i], values[j]) = (values[j], values[i]);
            }
        }
        // 한 묶음에 기본/추가/제외를 하나씩 배치한다. 빵과 최소 패티는 보존한다.
        void SchoolBurger(Meal meal,int profile) {
            if(profile==0 || meal.burgers.Count==0)return;
            var burger=meal.burgers[0];
            var options=burger.ingredients.Where(a=>a.id!="bun" && (profile==1 || a.id!="patty")).ToArray();
            var indices=Enumerable.Range(0,options.Length).ToArray();Shuffle(indices);
            int count=random.Next(1,Math.Min(2,options.Length)+1);
            foreach(int i in indices.Take(count)) {
                if(profile==1)options[i].count++;
                else burger.ingredients.Remove(options[i]);
            }
        }
        // 학교에서도 기존 네 음료 종류만 사용한다. 한 주문의 음료 총량은 1~2개, 감자는 항상 1개.
        // 세 주문 중 한 건은 서로 다른 음료 두 개로 구성해 새 수량/종류 규칙을 실제로 접하게 한다.
        void SchoolFoods(Meal meal,int index)
        {
            string[] ids={"cola","cola-bottle","zero-cola","zero-cola-bottle"};
            string[] labels={"일반 콜라 캔","일반 콜라 병","제로 콜라 캔","제로 콜라 병"};
            meal.foods.RemoveAll(a=>ids.Contains(a.id)||a.id=="fries");
            int first=random.Next(4),count=index==0?1:2;
            int second=index==2?(first+random.Next(1,4))%4:first;
            meal.foods.Add(new Amount(ids[first],labels[first],second==first?count:1));
            if(second!=first)meal.foods.Add(new Amount(ids[second],labels[second],1));
            meal.foods.Add(new Amount("fries","감자튀김",1));
        }
        // 생성 시에만 추첨한다. 영수증 조회/주방 왕복에는 저장된 expected를 읽어 동일 조합을 유지한다.
        // 세트 음식/버거 수만 복사하고 본편 버거는 공용 기본 구성에서 생성한다. 튜토리얼 원본은 수정하지 않는다.
        Meal OrderMeal(Meal recipe,bool vary)
        {
            var meal=DeliverySession.Copy(recipe);
            foreach(var item in meal.burgers)item.ingredients=TutorialBurgerConvention.BasicIngredients();
            if(!vary || meal.burgers.Count==0)return meal;
            var burger=meal.burgers[0];
            var candidates=burger.ingredients.Where(a=>a.id!="bun").ToArray();
            for(int i=candidates.Length-1;i>0;i--) {
                int j=random.Next(i+1);var item=candidates[i];candidates[i]=candidates[j];candidates[j]=item;
            }
            int changes=candidates.Length==0?0:random.Next(1,Math.Min(2,candidates.Length)+1);
            for(int i=0;i<changes;i++) {
                var item=candidates[i];
                int delta=random.Next(2)==0?-1:1;
                if(item.id=="patty" && item.count<=1)delta=1;
                if(item.count==int.MaxValue)delta=-1;
                item.count+=delta;
                // 0개는 재료 제외로 표현한다. 기존 전달 판정에는 양수 수량만 전달한다.
                if(item.count==0)burger.ingredients.Remove(item);
            }
            return meal;
        }
        /// <summary>현재 주문의 실제 벨/노크 기록. 창 닫기·씬 왕복으로 지우지 않는다.</summary>
        public DeliveryAction Calls(int index) => index>=0 && index<calls.Length?calls[index]:DeliveryAction.None;
        /// <summary>현관 Controller 읽기: 실제 호수(101~105)의 벨/노크 기록. 주문 없는 집도 기록하며 잘못된 호수는 None.
        /// 새 주문 묶음에서만 초기화하며 학교는 기존 Calls(index)를 사용한다.</summary>
        public DeliveryAction CallsAt(int room) => room>=101 && room<=105?houseCalls[room-101]:DeliveryAction.None;
        /// <summary>배달 Controller가 실제 호출을 수락한 시점에만 호출. 완료 주문/없는 호수/이미 나온 고객은 거부한다.</summary>
        public bool Call(int index,int room,DeliveryAction action)
        {
            if(index<0 || index>=OrderIds.Length || room<101 || room>105 || Outside[room-101] || (schoolBatch && action==DeliveryAction.Bell) ||
                Delivery.IsCompleted(OrderIds[index]) || (action!=DeliveryAction.Bell && action!=DeliveryAction.Knock))return false;
            houseCalls[room-101]|=action;
            if(schoolBatch || Rooms[index]==room)calls[index]|=action;
            return true;
        }
        /// <summary>전달 방식 위반과 음식/호수 오류를 기존 판정으로 계산한다. 최대 비율은 A의 정산에서 한 번 적용한다.</summary>
        public static int Penalty(DeliveryOrder order, Bag bag, DeliveryAction plan, int room)
            => Penalty(order,bag,plan,room.ToString());
        /// <summary>B 정산 담당: 실제 주소(12-2 포함)를 전달한다. 기존 음식·요청별 최대 감액을 반환하며 소비/재화 변경은 하지 않는다.</summary>
        public static int Penalty(DeliveryOrder order, Bag bag, DeliveryAction plan, string destination)
        {
            if(order.destinationId!=destination || DeliveryJudge.Compare(order,bag.contents,DeliveryAction.Door)
                .Any(s=>s.StartsWith("음식 · ") || s.StartsWith("불일치 햄버거 ")))return 100;
            int p=0;
            foreach(var a in new[]{DeliveryAction.Bell,DeliveryAction.Knock,DeliveryAction.Door,DeliveryAction.Hand})
                if((order.required&a)!=0 && (plan&a)==0 || (order.forbidden&a)!=0 && (plan&a)!=0)
                    p=Math.Max(p,a==DeliveryAction.Bell||a==DeliveryAction.Knock?30:50);
            return p;
        }
    }
}
