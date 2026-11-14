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
        readonly DeliveryAction[] calls = new DeliveryAction[3];
        readonly DeliveryAction[] houseCalls = new DeliveryAction[5];
        readonly Random random;
        readonly string attempt;
        public bool AllCompleted => OrderIds.Length == 3 && OrderIds.All(Delivery.IsCompleted);
        public Stage1Batch(int seed, string attemptId) { random=new Random(seed); attempt=attemptId; }

        /// <summary>0번 시작 담당이 기존 튜토리얼 주문 하나를 실제 배달 세션에 등록한다. 연습 봉투/본편 세 주문은 생성하지 않는다.
        /// 중복/잘못된 주문이면 false로 무변경이다. 표시 담당은 OrderIds/Delivery를 읽는다.</summary>
        public bool InitializeTutorial(DeliveryOrder source)
        {
            if (OrderIds.Length != 0 || !Delivery.AddOrder(source)) return false;
            OrderIds = new[] { source.orderId }; return true;
        }

        /// <summary>최초 또는 이전 세 주문 완료 후에만 새 묶음을 만든다. 첫 주문은 기본 조합, 나머지는 빵을 제외한 재료 1~2종을 ±1개 변경한다. 남은 봉투는 보존한다.</summary>
        public bool Next(Meal recipe, int reward)
        {
            if(OrderIds.Length!=0 && !AllCompleted || !DeliverySession.ValidMeal(recipe) || reward<0) return false;
            int[] shuffled={101,102,103,104,105};
            for(int i=4;i>0;i--) {int j=random.Next(i+1);int n=shuffled[i];shuffled[i]=shuffled[j];shuffled[j]=n;}
            Rooms=shuffled.Take(3).ToArray();BatchNumber++;
            OrderIds=new string[3];Array.Clear(calls,0,3);Array.Clear(houseCalls,0,5);Array.Clear(Outside,0,5);Array.Clear(LeftBags,0,5);
            for(int i=0;i<3;i++) {
                int request=random.Next(3);
                OrderIds[i]=$"s1-{attempt}-b{BatchNumber}-c{i}";
                var o=new DeliveryOrder {orderId=OrderIds[i],customerId="stage1-customer-"+i,
                    destinationId=Rooms[i].ToString(),displayPrice=reward,expected=OrderMeal(recipe,i!=0),
                    required=request==0?DeliveryAction.Door:DeliveryAction.Hand|(request==1?DeliveryAction.Bell:DeliveryAction.Knock),
                    forbidden=request==0?DeliveryAction.Bell|DeliveryAction.Knock:request==2?DeliveryAction.Bell:DeliveryAction.None,
                    requestText=request==0?"벨·노크 없이 문 앞에 놓아주세요.":request==1?"벨을 누르고 직접 전달해주세요.":"벨 대신 노크한 뒤 직접 전달해주세요."};
                foreach(var food in o.expected.foods)if(food.id=="cola")food.label="일반 콜라(캔)";
                if(!Delivery.AddOrder(o)) throw new InvalidOperationException("STAGE1 주문 생성 실패");
            }
            return true;
        }
        // 생성 시에만 추첨한다. 영수증 조회/주방 왕복에는 저장된 expected를 읽어 동일 조합을 유지한다.
        // 원본 튜토리얼 레시피를 복사한 후 변경하므로 튜토리얼 및 기본 주문에는 영향이 없다.
        Meal OrderMeal(Meal recipe,bool vary)
        {
            var meal=DeliverySession.Copy(recipe);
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
        public DeliveryAction Calls(int index) => index>=0 && index<3?calls[index]:DeliveryAction.None;
        /// <summary>현관 Controller/B 조회: 해당 집에서 실제 한 벨/노크 비트. 인자는 호수(101~105), 잘못된 값은 None.
        /// 주문 없는 집도 기록하며 창 닫기/씬 왕복에는 유지한다. 새 주문 묶음에서만 초기화하고 시간/재화를 변경하지 않는다.</summary>
        public DeliveryAction CallsAt(int room) => room>=101 && room<=105?houseCalls[room-101]:DeliveryAction.None;
        /// <summary>배달 Controller가 실제 호출을 수락한 시점에 호출. index는 선택 중인 미완료 주문(0~2), room은 실제 호수(101~105), action은 Bell/Knock 비트다.
        /// 모든 집의 CallsAt을 기록하고, 실제 주문 호수가 일치할 때만 Calls(index)도 기록한다. 완료 주문/잘못된 호수/이미 나온 주민은 false로 무변경이다.</summary>
        public bool Call(int index,int room,DeliveryAction action)
        {
            if(index<0 || index>=3 || room<101 || room>105 || Outside[room-101] ||
                Delivery.IsCompleted(OrderIds[index]) || (action!=DeliveryAction.Bell && action!=DeliveryAction.Knock))return false;
            houseCalls[room-101]|=action;
            if(Rooms.Length>index && Rooms[index]==room)calls[index]|=action;
            return true;
        }
        /// <summary>전달 방식 위반과 음식/호수 오류를 기존 판정으로 계산한다. 최대 비율은 A의 정산에서 한 번 적용한다.</summary>
        public static int Penalty(DeliveryOrder order, Bag bag, DeliveryAction plan, int room)
        {
            if(order.destinationId!=room.ToString() || DeliveryJudge.Compare(order,bag.contents,DeliveryAction.Door)
                .Any(s=>s.StartsWith("음식 · ") || s.StartsWith("불일치 햄버거 ")))return 100;
            int p=0;
            foreach(var a in new[]{DeliveryAction.Bell,DeliveryAction.Knock,DeliveryAction.Door,DeliveryAction.Hand})
                if((order.required&a)!=0 && (plan&a)==0 || (order.forbidden&a)!=0 && (plan&a)!=0)
                    p=Math.Max(p,a==DeliveryAction.Bell||a==DeliveryAction.Knock?30:50);
            return p;
        }
    }
}
