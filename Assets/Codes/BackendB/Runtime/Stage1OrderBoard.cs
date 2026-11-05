using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>주문 조회 전용 화면. 실제 주문의 음식/버거별 재료를 읽으며 선택은 조회 탭에만 적용한다.
    /// 주문 전달 대상, 정산, 타이머는 변경하지 않는다. HUD가 활성화된 동안 Refresh를 호출한다.</summary>
    public sealed class Stage1OrderBoard : MonoBehaviour
    {
        Stage1Run run;
        DeliveryArtAssets art;
        RectTransform tabs,content;
        ScrollRect scroll;
        Text footer;
        int selected,revision=-1;
        string batchKey;
        bool dirty=true;
        /// <summary>HUD Start에서 한 번 연결. 기존 패널/닫기 버튼의 이벤트를 보존한다.</summary>
        public void Initialize(Stage1Run source,Text legacy,Button close)
        {
            run=source;art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            legacy.gameObject.SetActive(false);
            DeliveryReadableStyle.FramePanel(gameObject);
            var cr=(RectTransform)close.transform;cr.anchorMin=cr.anchorMax=cr.pivot=new Vector2(0,1);
            cr.anchoredPosition=new Vector2(18,-8);cr.sizeDelta=new Vector2(724,99);
            var header=close.GetComponent<Image>();header.sprite=OrderHudAtlas.RequestTab(true);header.preserveAspect=false;
            var closeText=close.GetComponentInChildren<Text>(true);if(closeText!=null)closeText.gameObject.SetActive(false);
            tabs=Rect(transform,"Orders",24,115,712,52);
            var viewport=Rect(transform,"OrderViewport",24,174,712,372);
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=new Color(1,.98f,.90f);hit.raycastTarget=true;
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
            content=Rect(viewport,"Details",0,0,712,372);scroll.viewport=viewport;scroll.content=content;
            footer=Label(transform,"Footer","",28,562,704,30,19);
            footer.alignment=TextAnchor.MiddleCenter;
        }
        /// <summary>활성 주문서의 표시만 갱신한다. 봉투/주문 변경 또는 탭 변경 때만 UI를 다시 구성한다.</summary>
        public void Refresh()
        {
            if(run==null || run.Batch==null)return;
            var session=run.Batch.Delivery;var key=string.Join("|",run.Batch.OrderIds);
            if(revision==session.Revision && batchKey==key && !dirty)return;
            if(batchKey!=key)selected=0;
            revision=session.Revision;batchKey=key;dirty=false;
            Clear(tabs);Clear(content);
            var ids=run.Batch.OrderIds;selected=Mathf.Clamp(selected,0,Mathf.Max(0,ids.Length-1));
            footer.text="보유 봉투 "+session.BagCount+"개   ·   재료가 많으면 아래로 스크롤하세요";
            if(ids.Length==0)return;
            float tabWidth=Mathf.Min(220,700f/ids.Length-8);
            for(int i=0;i<ids.Length;i++) {
                int index=i;var order=session.ReadOrder(ids[i]);
                var b=DeliveryReadableStyle.CreateButton(tabs,"Order"+i,(selected==i?"● ":"")+(run.IsTutorial?"튜토리얼 주문":order.destinationId+"호")+(session.IsCompleted(ids[i])?" · 완료":""));
                Place((RectTransform)b.transform,i*(tabWidth+8),0,tabWidth,48);
                b.onClick.AddListener(()=>{selected=index;dirty=true;Refresh();});
            }
            var o=session.ReadOrder(ids[selected]);
            string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:o.destinationId+"호";
            Label(content,"Destination",destination+"  ·  "+(session.IsCompleted(o.orderId)?"완료":"배달 대기")+(run.IsTutorial?"":$"  ·  {o.displayPrice:N0}원"),8,4,690,34,24);
            var request=Label(content,"Request",o.requestText,16,50,680,90,21);
            request.color=new Color(.55f,.22f,.08f);
            float y=50+Mathf.Max(44,request.preferredHeight+10);
            request.rectTransform.sizeDelta=new Vector2(680,y-50);
            if(run.IsTutorial) {
                var missingOnion=!o.expected.burgers.SelectMany(b=>b.ingredients).Any(a=>a.id=="onion");
                if(missingOnion) { RequestBadge("양파 빼기",art!=null?art.Food("onion"):null,y,0); }
                if((o.forbidden&DeliveryAction.Bell)!=0) RequestBadge("벨 누르지 않기",null,y,1);
                if((o.required&DeliveryAction.Door)!=0) RequestBadge("문 앞에 놓기",art!=null?art.Food("bag"):null,y,2);
                y+=74;
            }
            Section("주문한 음식",ref y);
            var foods=o.expected.foods.GroupBy(a=>a.id).Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            Grid(foods,ref y);
            for(int i=0;i<o.expected.burgers.Count;i++) {
                Section("햄버거 "+(i+1)+" · 구성 재료",ref y);
                var ingredients=o.expected.burgers[i].ingredients.GroupBy(a=>a.id).Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
                Grid(ingredients,ref y);
            }
            content.sizeDelta=new Vector2(712,Mathf.Max(372,y+18));scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void RequestBadge(string caption,Sprite icon,float y,int column)
        {
            var card=Rect(content,"Request_"+column,8+column*232,y,224,64);
            var background=card.gameObject.AddComponent<Image>();background.color=new Color(.99f,.91f,.72f);background.raycastTarget=false;
            if(icon!=null) {
                var image=Rect(card,"Icon",8,8,48,48).gameObject.AddComponent<Image>();
                image.sprite=icon;image.preserveAspect=true;image.raycastTarget=false;
            }
            var label=Label(card,"Caption",caption,icon!=null?62:12,4,icon!=null?154:200,56,18);
            label.resizeTextForBestFit=true;label.resizeTextMinSize=14;label.resizeTextMaxSize=18;
        }
        void Section(string caption,ref float y)
        {
            y+=6;
            var band=Rect(content,caption,8,y,692,38);var bg=band.gameObject.AddComponent<Image>();bg.color=new Color(.96f,.81f,.45f);bg.raycastTarget=false;
            Label(band,"Caption",caption,12,0,664,38,22);y+=42;
        }
        void Grid(Amount[] entries,ref float y)
        {
            for(int i=0;i<entries.Length;i++) {
                var a=entries[i];var card=Rect(content,"Item_"+a.id,8+(i%3)*232,y+(i/3)*72,224,64);
                var bg=card.gameObject.AddComponent<Image>();bg.color=new Color(.99f,.93f,.77f);bg.raycastTarget=false;
                var iconRect=Rect(card,"Icon",8,10,44,44);var icon=iconRect.gameObject.AddComponent<Image>();icon.sprite=art!=null?art.Food(a.id):null;icon.enabled=icon.sprite!=null;icon.preserveAspect=true;icon.raycastTarget=false;
                var name=Label(card,"Name",Name(a),58,5,158,28,19);name.resizeTextForBestFit=true;name.resizeTextMinSize=15;name.resizeTextMaxSize=19;
                Label(card,"Quantity","× "+a.count,58,33,158,26,20);
            }
            y+=Mathf.CeilToInt(entries.Length/3f)*72;
        }
        static string Name(Amount a) {
            switch(a.id) {
                case "cola":return "일반 콜라 캔";case "cola-bottle":return "일반 콜라 페트";
                case "zero-cola":return "제로 콜라 캔";case "zero-cola-bottle":return "제로 콜라 페트";
                default:return string.IsNullOrWhiteSpace(a.label)?a.id:a.label;
            }
        }
        static void Clear(Transform root) {foreach(Transform child in root){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h) {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);Place(r,x,y,w,h);return r;
        }
        static void Place(RectTransform r,float x,float y,float w,float h) {
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
        }
        static Text Label(Transform p,string name,string value,float x,float y,float w,float h,int size) {
            var t=Rect(p,name,x,y,w,h).gameObject.AddComponent<Text>();t.text=value;DeliveryReadableStyle.TextStyle(t,size);t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;return t;
        }
    }
}
