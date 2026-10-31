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
        readonly Random random;
        readonly string attempt;
        public bool AllCompleted => OrderIds.Length == 3 && OrderIds.All(Delivery.IsCompleted);
        public Stage1Batch(int seed, string attemptId) { random=new Random(seed); attempt=attemptId; }

        /// <summary>최초 또는 이전 세 주문 완료 후에만 새 묶음을 만든다. 남은 봉투는 보존한다.</summary>
        public bool Next(Meal recipe, int reward)
        {
            if(OrderIds.Length!=0 && !AllCompleted || !DeliverySession.ValidMeal(recipe) || reward<0) return false;
            int[] shuffled={101,102,103,104,105};
            for(int i=4;i>0;i--) {int j=random.Next(i+1);int n=shuffled[i];shuffled[i]=shuffled[j];shuffled[j]=n;}
            Rooms=shuffled.Take(3).ToArray();BatchNumber++;
            OrderIds=new string[3];Array.Clear(calls,0,3);Array.Clear(Outside,0,5);Array.Clear(LeftBags,0,5);
            for(int i=0;i<3;i++) {
                int request=random.Next(3);
                OrderIds[i]=$"s1-{attempt}-b{BatchNumber}-c{i}";
                var o=new DeliveryOrder {orderId=OrderIds[i],customerId="stage1-customer-"+i,
                    destinationId=Rooms[i].ToString(),displayPrice=reward,expected=DeliverySession.Copy(recipe),
                    required=request==0?DeliveryAction.Door:DeliveryAction.Hand|(request==1?DeliveryAction.Bell:DeliveryAction.Knock),
                    forbidden=request==0?DeliveryAction.Bell|DeliveryAction.Knock:request==2?DeliveryAction.Bell:DeliveryAction.None,
                    requestText=request==0?"벨·노크 없이 문 앞에 놓아주세요.":request==1?"벨을 누르고 직접 전달해주세요.":"벨 대신 노크한 뒤 직접 전달해주세요."};
                if(!Delivery.AddOrder(o)) throw new InvalidOperationException("STAGE1 주문 생성 실패");
            }
            return true;
        }
        /// <summary>현재 주문의 실제 벨/노크 기록. 창 닫기·씬 왕복으로 지우지 않는다.</summary>
        public DeliveryAction Calls(int index) => index>=0 && index<3?calls[index]:DeliveryAction.None;
        /// <summary>배달 Controller가 실제 호출을 수락한 시점에만 호출. 완료 주문/없는 호수/이미 나온 고객은 거부한다.</summary>
        public bool Call(int index,int room,DeliveryAction action)
        {
            if(index<0 || index>=3 || room<101 || room>105 || Outside[room-101] ||
                Delivery.IsCompleted(OrderIds[index]) || (action!=DeliveryAction.Bell && action!=DeliveryAction.Knock))return false;
            calls[index]|=action;return true;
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
