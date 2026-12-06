using System.Linq;
using System.Text;

namespace CookAndRun.Delivery
{
    /// <summary>학교 주문 원문. 실제 확정 음식/행동을 읽어 어순이 서툰 한국어로 표현하며 판정은 원문을 파싱하지 않는다.</summary>
    public static class SchoolOrderWording
    {
        /// <summary>표시 담당: 내부 배달지 ID(101~105)를 학년/반으로 표시한다. 판정 ID는 바꾸지 않는다.</summary>
        public static string Destination(string id) => int.TryParse(id,out int number)?$"{number/100}학년 {number%100}반":id;
        /// <summary>B 생성 담당: 확정된 주문을 한국어로 표시한다. awkward는 묶음당 한 건만 true로 지정한다.</summary>
        public static string Describe(DeliveryOrder order,bool awkward=true,bool includeDelivery=true)
        {
            var text=new StringBuilder(awkward?"원해요 ":"");
            text.Append(string.Join(", ",order.expected.foods.Select(item=>item.label+" "+(item.count==2?"두 개":item.count==1?"한 개":item.count+"개"))));
            text.Append(awkward?".\n":" 주세요.\n");
            bool changed=false;
            foreach(var basic in TutorialBurgerConvention.BasicIngredients()) {
                int count=order.expected.burgers[0].ingredients.Where(a=>a.id==basic.id).Sum(a=>a.count);
                if(count==basic.count)continue;
                changed=true;
                if(awkward)text.Append(count==0?"빼줘요 ":"넣어요 ");
                text.Append(basic.label);
                if(count>0)text.Append(" 총 ").Append(count).Append("개");
                text.Append(awkward?". ":count==0?" 빼 주세요. ":" 넣어 주세요. ");
            }
            if(!changed)text.Append(awkward?"버거는 기본 원해요.":"햄버거는 기본으로 주세요.");
            if (!includeDelivery) return text.ToString();
            text.Append('\n');
            if((order.forbidden&DeliveryAction.Bell)!=0)text.Append("벨 누르지 말아요. ");
            if((order.forbidden&DeliveryAction.Knock)!=0)text.Append(awkward?"노크는 안 해줘요. ":"노크하지 말아 주세요. ");
            if((order.required&DeliveryAction.Bell)!=0)text.Append("눌러요 벨 먼저. ");
            if((order.required&DeliveryAction.Knock)!=0)text.Append(awkward?"먼저 해요 노크. ":"먼저 노크해 주세요. ");
            if((order.required&DeliveryAction.Hand)!=0) {
                text.Append(awkward?"직접 받아요 나. ":"직접 받을게요. ");
                text.Append(order.payment==DeliveryPayment.Cash?(awkward?"현금으로 내요.":"현금으로 결제할게요."):(awkward?"돈은 이미 냈어요.":"미리 결제했어요."));
            } else text.Append(awkward?"놓아요 문 앞.":"문 앞에 놓아 주세요.");
            return text.ToString();
        }
    }
}
