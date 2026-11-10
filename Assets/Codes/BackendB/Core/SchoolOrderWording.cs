using System.Linq;
using System.Text;

namespace CookAndRun.Delivery
{
    /// <summary>학교 주문 원문. 실제 확정 음식/행동을 읽어 어순이 서툰 한국어로 표현하며 판정은 원문을 파싱하지 않는다.</summary>
    public static class SchoolOrderWording
    {
        public static string Describe(DeliveryOrder order)
        {
            var text=new StringBuilder("안녕요. 주문 나 부탁해요. ");
            foreach(var item in order.expected.foods)
                text.Append("원해요 ").Append(item.label).Append(' ').Append(item.count==2?"두 개":item.count==1?"한 개":item.count+"개").Append(". ");
            foreach(var basic in TutorialBurgerConvention.BasicIngredients()) {
                int count=order.expected.burgers[0].ingredients.Where(a=>a.id==basic.id).Sum(a=>a.count);
                if(count==basic.count)continue;
                text.Append(count==0?"나 안 먹어 ":"넣어요 ").Append(basic.label);
                if(count>0)text.Append(' ').Append(count).Append("개");
                text.Append(". ");
            }
            if((order.forbidden&DeliveryAction.Bell)!=0)text.Append("나 안 해요 벨. ");
            if((order.forbidden&DeliveryAction.Knock)!=0)text.Append("나 안 해 노크. ");
            if((order.required&DeliveryAction.Bell)!=0)text.Append("눌러요 벨 먼저. ");
            if((order.required&DeliveryAction.Knock)!=0)text.Append("먼저 해요 노크. ");
            text.Append((order.required&DeliveryAction.Hand)!=0?"나한테 손으로 줘요. 고마워요!":"놓아요 문 앞. 고마워요!");
            return text.ToString();
        }
    }
}
