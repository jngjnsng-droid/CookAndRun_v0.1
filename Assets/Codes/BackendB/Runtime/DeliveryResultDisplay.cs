using System.Collections.Generic;
using System.Text;
namespace CookAndRun.Delivery
{
    /// <summary>기존 판정의 분류별 사유만 서식화한다. 성공 판정·재시도 분기·보상은 변경하지 않는다.</summary>
    public static class DeliveryResultDisplay
    {
        /// <summary>결과창 담당: 실제 음식/배달 판정을 짧게 요약한다. 전체 사유는 Sections로 별도 조회한다.</summary>
        public static string Summary(DeliveryResult result)
        {
            if(result==null)return "판정 결과를 확인할 수 없습니다.";
            bool delivery=result.DeliveryReasons.Count==0;
            var issues=new List<string>();
            foreach(var reason in result.FoodReasons) {
                string category=reason.Contains("쌓는 순서")?"조리 순서":reason.Contains("재료")?"재료 수량":"음식·수량";
                if(!issues.Contains(category))issues.Add(category);
            }
            return "<b>      음식 — "+(result.FoodMatches?"성공":"실패")+"</b>\n"+
                (result.FoodMatches?"주문한 음식과 일치해요":string.Join(" · ",issues)+" 확인")+
                "\n\n<b>      배달 조건 — "+(delivery?"성공":"실패")+"</b>\n"+
                (delivery?"요청한 방법으로 전달했어요":"호출·전달 방법 확인");
        }
        /// <summary>공용 결과 View 담당: 실제 판정 결과를 음식/배달 조건 두 구역으로 표시한다. null은 양쪽 모두 확인하지 않음.</summary>
        public static string Sections(DeliveryResult result)
        {
            var text=new StringBuilder();
            Section(text,"음식",result?.FoodReasons,"주문한 음식·재료·수량을 준비했습니다.");
            text.Append("\n\n");Section(text,"배달 조건",result?.DeliveryReasons,"요청한 호출·전달 방식을 지켰습니다.");
            if(result?.PaymentReasons.Count>0){text.Append("\n\n");Section(text,"현금 결제",result.PaymentReasons,"");}
            return text.ToString();
        }
        static void Section(StringBuilder text,string heading,IReadOnlyList<string> reasons,string success)
        {
            text.Append("<b>").Append(heading).Append(" — ").Append(reasons==null?"확인하지 않음":reasons.Count==0?"성공":"실패").Append("</b>\n");
            if(reasons==null){text.Append("· 실제 판정 결과가 없습니다.");return;}
            if(reasons.Count==0){text.Append("· ").Append(success);return;}
            for(int i=0;i<reasons.Count;i++) {
                if(i>0)text.Append('\n');
                string reason=reasons[i];
                // 구역은 이미 실제 비교 결과로 분리했다. 여기서는 중복 표시용 접두사만 제거한다.
                if(reason.StartsWith("음식 · "))reason=reason.Substring(5);
                text.Append("· ").Append(reason.Replace(": "," ").Replace("부족합니다.","부족").Replace("추가되어 있습니다.","추가"));
            }
        }
    }
}
