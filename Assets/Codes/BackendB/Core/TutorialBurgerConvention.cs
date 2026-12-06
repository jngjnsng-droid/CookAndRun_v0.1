using System.Collections.Generic;
using System.Linq;
namespace CookAndRun.Delivery
{
    /// <summary>튜토리얼·스테이지 1의 공용 기본 버거와 변경 요청 표시 규칙. 원본 주문/음식/판정을 수정하지 않는다.</summary>
    public static class TutorialBurgerConvention
    {
        /// <summary>본편 주문 생성/주문서/봉투 표시 담당이 읽는 기본 재료 수량(개). 번 2개와 나머지 모든 재료 1개다. 새 목록을 반환한다.</summary>
        public static List<Amount> BasicIngredients() => new List<Amount> {
            new Amount("bun","빵",2),new Amount("patty","패티",1),new Amount("cheese","치즈",1),
            new Amount("lettuce","양상추",1),new Amount("tomato","토마토",1),new Amount("onion","양파",1),
            new Amount("olives","올리브",1),new Amount("ketchup","케첩",1),new Amount("mustard","머스터드",1),new Amount("mayonnaise","마요네즈",1)};
        /// <summary>조립/영수증/봉투 호버 담당 호출. 실제 버거를 기본과 비교해 빼기/추가한 재료만 반환한다.
        /// 인자 null은 정보 없음, 변경 없음은 기본 구성이다. 단위는 개이며 수량을 변경하지 않는다.</summary>
        public static string Changes(Burger burger)
        {
            if(burger?.ingredients==null)return "구성 정보 없음";
            var lines=new List<string>();
            var basic=BasicIngredients();
            foreach(var item in basic) {
                int count=burger.ingredients.Where(a=>a.id==item.id).Sum(a=>a.count);
                if(count==item.count)continue;
                lines.Add(count==0?item.label+" 빼기":count<item.count?item.label+" "+(item.count-count)+"개 빼기":item.label+" "+(count-item.count)+"개 추가");
            }
            foreach(var item in burger.ingredients.Where(a=>!basic.Any(b=>b.id==a.id)).GroupBy(a=>a.id))
                lines.Add(item.First().label+" "+item.Sum(a=>a.count)+"개 추가");
            return lines.Count==0?"기본 구성":string.Join(" · ",lines);
        }
        /// <summary>튜토리얼 요청 표시 담당 호출. 모든 화면에서 실제 버거 변경과 호출/전달 조건을 같은 문구로 읽는다.
        /// null 주문은 빈 문자열. 배달 행동/요청/재료를 변경하지 않는다.</summary>
        public static string Requests(DeliveryOrder order)
        {
            if(order?.expected==null)return "";
            var lines=order.expected.burgers.Select((b,i)=>(order.expected.burgers.Count>1?"햄버거 "+(i+1)+": ":"")+Changes(b)).ToList();
            if((order.forbidden&DeliveryAction.Bell)!=0)lines.Add("벨 누르지 않기");
            if((order.forbidden&DeliveryAction.Knock)!=0)lines.Add("노크하지 않기");
            if((order.required&DeliveryAction.Bell)!=0)lines.Add("벨 누르기");
            if((order.required&DeliveryAction.Knock)!=0)lines.Add("노크하기");
            if((order.required&DeliveryAction.Door)!=0)lines.Add("문 앞에 놓기");
            if((order.required&DeliveryAction.Hand)!=0)lines.Add("직접 전달하기");
            return string.Join("\n",lines);
        }
    }
}
