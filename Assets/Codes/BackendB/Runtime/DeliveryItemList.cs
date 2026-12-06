using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace CookAndRun.Delivery
{
    /// <summary>편집 시점에 저장한 행을 재사용. 음식과 각 버거의 실제 재료를 보여주며 정답을 판정하지 않는다.</summary>
    public sealed class DeliveryItemList : MonoBehaviour
    {
        [System.Serializable] public sealed class Row { public GameObject root; public Image icon; public Text label; public Text quantity; public Image status; }
        public DeliveryArtAssets art;
        public Row[] rows;
        [Tooltip("새 에셋의 음식 영역용 저장된 행. 미연결이면 기존 통합 목록 표시.")]
        public Row[] foodRows;
        public RectTransform foodContent;
        public float rowHeight=46;
        public RectTransform content;
        public ScrollRect scroll;
        public Button previous, next;
        public Text pageLabel;
        public List<Amount> catalog = new List<Amount>();
        public Button burgerPrevious, burgerNext;
        public Text burgerLabel;
        Meal shown;
        bool actualContents, changesOnly;
        Image artworkBackground;
        /// <summary>튜토리얼 표시 담당: 햄버거 재료 제목과 본문만 root Canvas 단위로 읽는다.
        /// LayoutArtwork 이후 호출하며 음식 목록·봉투 요약은 제외한다. 에셋이 없으면 재료 스크롤 영역을 반환한다. 실제 재료/스크롤은 변경하지 않는다.</summary>
        public Rect IngredientsGuideBounds(RectTransform root)
        {
            return artworkBackground!=null ? DeliveryUiLayout.Bounds(artworkBackground.rectTransform,
                DeliveryAssetLayout.Area(artworkBackground,new Rect(78,780,912,620)),root) : DeliveryUiLayout.Bounds(scroll.viewport,root);
        }
        /// <summary>음식 호버 표시 담당 읽기: 현재 호버한 실제 음식 ID. null은 호버 없음이며 햄버거 재료/스크롤을 변경하지 않는다.</summary>
        public string HoveredFoodId { get; private set; }
        readonly List<Entry> entries = new List<Entry>();
        struct Entry { public string id, text; public int quantity; public bool ingredient,heading; public Entry(string id, string text, int quantity, bool ingredient = false,bool heading=false) { this.id = id; this.text = text; this.quantity = quantity; this.ingredient = ingredient;this.heading=heading; } }
        readonly List<Entry> foodEntries=new List<Entry>();
        /// <summary>봉투 선택/상세 표시 담당: 실제 Meal과 actual 여부를 전달하면 음식 및 모든 햄버거 재료를 즉시 교체한다.
        /// 수량 단위는 개. onlyBurgerChanges=true는 기본 버거 대비 빼기/추가만 표시한다.
        /// 이전 호버/스크롤은 새 봉투에서 초기화하며 주문·봉투 원본은 변경하지 않는다.</summary>
        public void Show(Meal meal, bool actual, bool onlyBurgerChanges = false)
        {
            ApplyReadableRows();
            shown = meal; actualContents = actual; changesOnly=onlyBurgerChanges; HoveredFoodId=null; BuildEntries(); gameObject.SetActive(true);
        }
        void BuildEntries()
        {
            entries.Clear(); foodEntries.Clear();
            foreach (var food in shown.foods.GroupBy(f => f.id)) entries.Add(new Entry(food.Key, DisplayName(food), food.Sum(f => f.count)));
            if(foodRows!=null && foodRows.Length>0) { foodEntries.AddRange(entries); entries.Clear(); }
            for(int burger=0;burger<shown.burgers.Count;burger++) {
                if(shown.burgers.Count>1)entries.Add(new Entry(null,"햄버거 "+(burger+1),0,false,true));
                var ingredients = shown.burgers[burger].ingredients;
                if(changesOnly) {
                    var changes=TutorialBurgerConvention.Changes(shown.burgers[burger]);
                    foreach(var line in changes.Split(new[]{" · "},System.StringSplitOptions.None))
                        entries.Add(new Entry(null,line,0));
                    continue;
                }
                foreach (var ingredient in ingredients.GroupBy(a => a.id)) {
                    int quantity = ingredients.Where(a => a.id == ingredient.Key).Sum(a => a.count);
                    entries.Add(new Entry(ingredient.Key, DisplayName(ingredient), quantity, actualContents));
                }
            }
            if (burgerLabel != null) burgerLabel.text=shown.burgers.Count==0?"햄버거 없음":shown.burgers.Count==1?"햄버거 1":"햄버거 "+shown.burgers.Count+"개";
            if (burgerPrevious != null) burgerPrevious.gameObject.SetActive(false);
            if (burgerNext != null) burgerNext.gameObject.SetActive(false);
            EnsureRows(ref rows,entries.Count,content);
            if(foodRows!=null && foodRows.Length>0)EnsureRows(ref foodRows,foodEntries.Count,foodContent);
            Render();
        }
        static void EnsureRows(ref Row[] pool,int count,RectTransform parent)
        {
            if(pool.Length==0 || pool.Length>=count)return;
            var template=pool[0];var expanded=new List<Row>(pool);
            while(expanded.Count<count) {
                var clone=Object.Instantiate(template.root,parent,false);clone.name="ContentsRow"+expanded.Count;
                expanded.Add(new Row {root=clone,icon=CloneField(template,clone,template.icon),label=CloneField(template,clone,template.label),quantity=CloneField(template,clone,template.quantity),status=CloneField(template,clone,template.status)});
            }
            pool=expanded.ToArray();
        }
        static T CloneField<T>(Row template,GameObject clone,T source) where T:Component
        {
            if(source==null)return null;
            var names=new List<string>();var current=source.transform;
            while(current!=template.root.transform){names.Insert(0,current.name);current=current.parent;}
            var target=names.Count==0?clone.transform:clone.transform.Find(string.Join("/",names));return target.GetComponent<T>();
        }
        internal static string DisplayName(string id,string label) {
            switch(id) {
                case "cola":return "일반 콜라 캔";case "cola-bottle":return "일반 콜라 페트";
                case "zero-cola":return "제로 콜라 캔";case "zero-cola-bottle":return "제로 콜라 페트";
                default:return string.IsNullOrWhiteSpace(label)?id:label;
            }
        }
        static string DisplayName(IEnumerable<Amount> values) {
            switch(values.First().id) {
                case "cola":return "일반 콜라 캔";case "cola-bottle":return "일반 콜라 페트";
                case "zero-cola":return "제로 콜라 캔";case "zero-cola-bottle":return "제로 콜라 페트";
                default:return values.Select(a=>a.label).FirstOrDefault(label=>!string.IsNullOrWhiteSpace(label))??values.First().id;
            }
        }
        void ApplyReadableRows() {
            DeliveryReadableStyle.ApplyTree(transform);
            if(foodRows==null || foodRows.Length==0)return;
            rowHeight=34;
            foreach(var row in rows.Concat(foodRows)) {
                var root=(RectTransform)row.root.transform;root.sizeDelta=new Vector2(264,34);
                Place(row.icon.rectTransform,-116,26);Place(row.label.rectTransform,-30,132);
                Place(row.quantity.rectTransform,68,48);
                row.icon.preserveAspect=true;
                row.icon.maskable=true;row.label.maskable=true;row.quantity.maskable=true;
                if(row.status!=null)row.status.maskable=true;
                // 기존 에셋에서 마스크를 끈 행도 현재 ScrollRect에 다시 등록한다.
                row.icon.RecalculateClipping();row.label.RecalculateClipping();row.quantity.RecalculateClipping();
                if(row.status!=null)row.status.RecalculateClipping();
                DeliveryReadableStyle.TextStyle(row.label,18);row.label.alignment=TextAnchor.MiddleLeft;
                DeliveryReadableStyle.TextStyle(row.quantity,18,true);row.quantity.alignment=TextAnchor.MiddleRight;
                if(row.status!=null){Place(row.status.rectTransform,116,24);row.status.preserveAspect=true;}
            }
            DeliveryReadableStyle.TextStyle(burgerLabel,18,true);
        }
        static void Place(RectTransform rect,float x,float width) {
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,.5f);
            rect.anchoredPosition=new Vector2(x,-17);rect.sizeDelta=new Vector2(width,width<30?width:34);
        }
        /// <summary>봉투 상세 배치 담당: 원본의 음식/재료 제목을 피해 각 본문과 햄버거 번호를 별도 칸에 둔다.
        /// 실제 표시 중인 행의 높이를 측정하며 스크롤/페이지/실제 봉투 데이터는 유지한다.</summary>
        public void LayoutArtwork(Image background)
        {
            artworkBackground=background;
            if(foodContent==null || foodRows==null || foodRows.Length==0)return;
            ApplyReadableRows();
            var foodViewport=foodContent.parent as RectTransform;
            DeliveryAssetLayout.Place(foodViewport,background,new Rect(125,510,810,210));
            DeliveryAssetLayout.Place(burgerLabel.rectTransform,background,new Rect(230,920,600,64));
            if(burgerPrevious!=null)DeliveryAssetLayout.Place(burgerPrevious.transform as RectTransform,background,new Rect(125,920,75,64));
            if(burgerNext!=null)DeliveryAssetLayout.Place(burgerNext.transform as RectTransform,background,new Rect(865,920,75,64));
            DeliveryAssetLayout.Place(scroll.viewport,background,new Rect(125,1015,810,272));
            DeliveryAssetLayout.Place(previous.transform as RectTransform,background,new Rect(175,1325,160,65));
            DeliveryAssetLayout.Place(pageLabel.rectTransform,background,new Rect(365,1325,330,65));
            DeliveryAssetLayout.Place(next.transform as RectTransform,background,new Rect(735,1325,160,65));
            if(changesOnly)foreach(var row in foodRows) {
                DeliveryReadableStyle.TextStyle(row.label,14);DeliveryReadableStyle.TextStyle(row.quantity,14,true);
                row.icon.rectTransform.sizeDelta=new Vector2(18,18);
            }
            LayoutRows(foodRows,foodContent,foodViewport.rect.width,changesOnly);
            LayoutRows(rows,content,scroll.viewport.rect.width);
        }
        static void LayoutRows(Row[] source,RectTransform container,float width,bool compact=false)
        {
            var layout=container.GetComponent<VerticalLayoutGroup>();if(layout!=null)layout.enabled=false;
            float y=0;
            foreach(var row in source) {
                if(!row.root.activeSelf)continue;
                float height=Mathf.Max(compact?20:34,row.label.preferredHeight+(compact?2:6));
                var root=row.root.transform as RectTransform;root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,1);root.anchoredPosition=new Vector2(0,-y);root.sizeDelta=new Vector2(width,height);
                foreach(var rect in new[]{row.icon.rectTransform,row.label.rectTransform,row.quantity.rectTransform})rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-height*.5f);
                row.label.rectTransform.sizeDelta=new Vector2(row.label.rectTransform.sizeDelta.x,height-(compact?2:4));
                if(compact)row.quantity.rectTransform.sizeDelta=new Vector2(row.quantity.rectTransform.sizeDelta.x,height-2);
                if(row.status!=null)row.status.rectTransform.anchoredPosition=new Vector2(row.status.rectTransform.anchoredPosition.x,-height*.5f);
                y+=height;
            }
            container.anchorMin=container.anchorMax=container.pivot=new Vector2(.5f,1);container.sizeDelta=new Vector2(width,Mathf.Max(1,y));
        }
        void Render()
        {
            if(foodRows!=null && foodRows.Length>0) {
                for(int i=0;i<foodRows.Length;i++) {
                    int index=i;var row=foodRows[i];row.root.SetActive(index<foodEntries.Count);
                    if(index>=foodEntries.Count) continue;
                    var food=foodEntries[index];
                    var hit=row.root.GetComponent<Image>();if(hit==null)hit=row.root.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
                    var hover=row.root.GetComponent<DeliveryFoodHover>();if(hover==null)hover=row.root.AddComponent<DeliveryFoodHover>();hover.Bind(this,food.id);
                    row.label.text=food.text;row.quantity.text="×"+food.quantity;
                    row.icon.sprite=art.Food(food.id);row.icon.enabled=row.icon.sprite!=null;row.icon.preserveAspect=true;
                    ((RectTransform)row.root.transform).anchoredPosition=new Vector2(0,-i*rowHeight);
                }
                foodContent.sizeDelta=new Vector2(foodContent.sizeDelta.x,Mathf.Max(1,foodEntries.Count*rowHeight));
            }
            int visible = Mathf.Min(rows.Length,entries.Count);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].root.SetActive(i < visible);
                if (i >= visible) continue;
                var entry = entries[i]; rows[i].label.text = entry.heading?"<b>"+entry.text+"</b>":entry.text;rows[i].label.supportRichText=true;
                if(foodRows!=null && foodRows.Length>0) ((RectTransform)rows[i].root.transform).anchoredPosition=new Vector2(0,-i*rowHeight);
                rows[i].icon.sprite = art.Food(entry.id); rows[i].icon.enabled = rows[i].icon.sprite != null;rows[i].icon.preserveAspect=true;
                if (rows[i].quantity != null) rows[i].quantity.text = entry.heading || changesOnly?"":entry.quantity > 0 ? "×" + entry.quantity : "—";
                if (rows[i].status != null) { rows[i].status.gameObject.SetActive(entry.ingredient); rows[i].status.sprite = art.Food(entry.quantity > 0 ? "success" : "failure"); }
            }
            content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(1, visible * rowHeight));
            scroll.StopMovement();content.anchoredPosition=Vector2.zero;scroll.verticalNormalizedPosition=1;
            if(foodContent!=null && foodContent.parent.GetComponent<ScrollRect>() is ScrollRect foodScroll){foodScroll.StopMovement();foodContent.anchoredPosition=Vector2.zero;foodScroll.verticalNormalizedPosition=1;}
            previous.gameObject.SetActive(false);next.gameObject.SetActive(false);pageLabel.text="";
        }
        /// <summary>음식 행 호버 담당: 실제 음식 ID의 호버 이력만 갱신한다. 재료 표시는 Show에서 선택 봉투로만 갱신하며 스크롤도 유지한다.</summary>
        public void InspectFood(string id)
        {
            if(shown==null || !shown.foods.Any(food=>food.id==id))return;
            HoveredFoodId=id;
        }
        /// <summary>음식 행 이탈 담당: 해당 호버만 해제한다. 이미 다른 행을 가리키면 무시하고 재료 목록은 유지한다.</summary>
        public void ClearFoodHover(string id) { if(HoveredFoodId==id)HoveredFoodId=null; }
        public void Scroll(PointerEventData e)
        {
            scroll.OnScroll(e);
        }
    }
}
