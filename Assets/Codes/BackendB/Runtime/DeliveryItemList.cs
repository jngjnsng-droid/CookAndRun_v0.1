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
        bool showLayerOrder, pagingConnected;
        const float IngredientRowHeight = 24;
        float displayedIngredientRowHeight = IngredientRowHeight;
        Image artworkBackground;
        DeliveryArtAssets sharedIngredientArtwork;
        /// <summary>튜토리얼 표시 담당: 햄버거 재료 제목과 본문만 root Canvas 단위로 읽는다.
        /// LayoutArtwork 이후 호출하며 음식 목록·봉투 요약은 제외한다. 에셋이 없으면 재료 스크롤 영역을 반환한다. 실제 재료/스크롤은 변경하지 않는다.</summary>
        public Rect IngredientsGuideBounds(RectTransform root)
        {
            return artworkBackground!=null ? DeliveryUiLayout.Bounds(artworkBackground.rectTransform,
                DeliveryAssetLayout.Area(artworkBackground,new Rect(78,780,912,620)),root) : DeliveryUiLayout.Bounds(scroll.viewport,root);
        }
        /// <summary>배달 안내가 상세 레이아웃 갱신 후 읽는다. 재료가 한 화면에 모두 들어가지 않을 때 true다.</summary>
        public bool RequiresIngredientScroll => shown != null && shown.burgers.Count > 0 && content.rect.height > scroll.viewport.rect.height + 1;
        /// <summary>음식 호버 표시 담당 읽기: 현재 호버한 실제 음식 ID. null은 호버 없음이다.</summary>
        public string HoveredFoodId { get; private set; }
        readonly List<Entry> entries = new List<Entry>();
        struct Entry { public string id, text; public int quantity; public bool heading; public Entry(string id, string text, int quantity, bool heading=false) { this.id = id; this.text = text; this.quantity = quantity; this.heading=heading; } }
        readonly List<Entry> foodEntries=new List<Entry>();
        /// <summary>봉투 선택/상세 표시 담당: 실제 Meal을 전달하면 음식 및 모든 햄버거 재료를 즉시 교체한다.
        /// 수량 단위는 개. includeLayerOrder=true면 저장된 실제 조립 순서도 표시한다.
        /// 이전 호버/스크롤은 새 봉투에서 초기화하며 주문·봉투 원본은 변경하지 않는다.</summary>
        public void Show(Meal meal, bool includeLayerOrder = false)
        {
            ApplyReadableRows();
            if (sharedIngredientArtwork == null) sharedIngredientArtwork = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            shown=meal;showLayerOrder=includeLayerOrder;
            if (!pagingConnected && previous != null && next != null)
            {
                pagingConnected = true;
                previous.onClick.AddListener(() => ChangeIngredientPage(-1));
                next.onClick.AddListener(() => ChangeIngredientPage(1));
            }
            HoveredFoodId=null;BuildEntries();gameObject.SetActive(true);
        }
        void BuildEntries()
        {
            entries.Clear(); foodEntries.Clear();
            foreach (var food in shown.foods.GroupBy(f => f.id)) entries.Add(new Entry(food.Key, DisplayName(food), food.Sum(f => f.count)));
            if(foodRows!=null && foodRows.Length>0) { foodEntries.AddRange(entries); entries.Clear(); }
            for(int burger=0;burger<shown.burgers.Count;burger++) {
                if(shown.burgers.Count>1)entries.Add(new Entry(null,"햄버거 "+(burger+1),0,true));
                var recipe=shown.burgers[burger];
                if(showLayerOrder && recipe.layers?.Count>0)
                    entries.Add(new Entry(null,"아래→위: "+DeliveryJudge.LayerDescription(recipe),0,true));
                var ingredients = recipe.ingredients;
                foreach (var ingredient in ingredients.GroupBy(a => a.id)) {
                    int quantity = ingredients.Where(a => a.id == ingredient.Key).Sum(a => a.count);
                    entries.Add(new Entry(ingredient.Key, DisplayName(ingredient), quantity));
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
        static string DisplayName(IEnumerable<Amount> values) =>
            DisplayName(values.First().id,values.Select(a=>a.label).FirstOrDefault(label=>!string.IsNullOrWhiteSpace(label)));
        internal static string DisplayName(string id,string label) {
            switch(id) {
                case "cola":return "일반 콜라 캔";case "cola-bottle":return "일반 콜라 페트";
                case "zero-cola":return "제로 콜라 캔";case "zero-cola-bottle":return "제로 콜라 페트";
                default:return string.IsNullOrWhiteSpace(label)?id:label;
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
        public void LayoutArtwork(Image background) => LayoutArtwork(background, 1, false);

        internal void LayoutPreviewArtwork(Image background) =>
            LayoutArtwork(background, Mathf.Clamp(background.rectTransform.rect.width / 365f, 1, 1.22f), true);

        void LayoutArtwork(Image background, float itemScale, bool preview)
        {
            artworkBackground=background;
            if(foodContent==null || foodRows==null || foodRows.Length==0)return;
            ApplyReadableRows();
            var foodViewport=foodContent.parent as RectTransform;
            DeliveryAssetLayout.Place(foodViewport,background,new Rect(125,503,810,235));
            DeliveryAssetLayout.Place(burgerLabel.rectTransform,background,new Rect(230,920,600,64));
            if(burgerPrevious!=null)DeliveryAssetLayout.Place(burgerPrevious.transform as RectTransform,background,new Rect(125,920,75,64));
            if(burgerNext!=null)DeliveryAssetLayout.Place(burgerNext.transform as RectTransform,background,new Rect(865,920,75,64));
            DeliveryAssetLayout.Place(scroll.viewport,background,new Rect(125,993,810,308));
            DeliveryAssetLayout.Place(previous.transform as RectTransform,background,new Rect(135,1321,185,52));
            DeliveryAssetLayout.Place(pageLabel.rectTransform,background,new Rect(335,1321,390,52));
            DeliveryAssetLayout.Place(next.transform as RectTransform,background,new Rect(740,1321,185,52));
            foreach (var row in foodRows)
            {
                row.icon.rectTransform.sizeDelta = Vector2.one * (23 * itemScale);
                row.label.fontSize = row.quantity.fontSize = Mathf.RoundToInt(18 * itemScale);
            }
            LayoutRows(foodRows,foodContent,foodViewport.rect.width,true);
            LayoutIngredients(scroll.viewport.rect.size, itemScale, preview);
            RefreshScrollHint();
        }
        void LayoutIngredients(Vector2 viewport, float itemScale, bool preview)
        {
            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout != null) layout.enabled = false;
            float width = viewport.x;
            int columns = Mathf.Clamp(Mathf.FloorToInt(width / 112), 1, 3);
            float columnWidth = width / columns, y = 0;
            int column = 0;
            // 좁은 화면에도 일반 재료 다섯 줄을 표시하고 긴 목록은 스크롤로 이어서 읽는다.
            float height = preview ? Mathf.Clamp(viewport.y / 5, 20, IngredientRowHeight) : IngredientRowHeight;
            displayedIngredientRowHeight = height;
            for (int i = 0; i < entries.Count; i++)
            {
                var row = rows[i];
                bool heading = entries[i].heading;
                if (heading && column != 0) { y += height; column = 0; }
                float rowWidth = heading ? width : columnWidth;
                var root = (RectTransform)row.root.transform;
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
                root.anchoredPosition = new Vector2(column * columnWidth, -y);
                root.sizeDelta = new Vector2(rowWidth, height);
                DeliverySharedArtwork.Place(row.label.rectTransform, Vector2.zero,
                    new Vector2(Mathf.Max(1, rowWidth - (heading ? 12 : 52)), height - 2));
                row.label.alignment = heading ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                row.label.resizeTextForBestFit = true;
                row.label.resizeTextMinSize = 11;
                row.label.resizeTextMaxSize = Mathf.RoundToInt(16 * itemScale);
                DeliverySharedArtwork.Place(row.icon.rectTransform, new Vector2(-rowWidth / 2 + 12, 0), Vector2.one * Mathf.Min(height - 1, 19 * itemScale));
                DeliverySharedArtwork.Place(row.quantity.rectTransform, new Vector2(rowWidth / 2 - 13, 0), new Vector2(25, height - 2));
                row.quantity.fontSize = Mathf.RoundToInt(14 * itemScale);
                if (heading || ++column == columns) { y += height; column = 0; }
            }
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = new Vector2(width, Mathf.Max(1, y + (column == 0 ? 0 : height)));
            scroll.vertical = RequiresIngredientScroll;
            if (!scroll.vertical) scroll.verticalNormalizedPosition = 1;
        }

        static void LayoutRows(Row[] source,RectTransform container,float width,bool compact=false)
        {
            var layout=container.GetComponent<VerticalLayoutGroup>();if(layout!=null)layout.enabled=false;
            float y=0;
            foreach(var row in source) {
                if(!row.root.activeSelf)continue;
                if(!row.icon.enabled && string.IsNullOrEmpty(row.quantity.text))
                {
                    var caption=row.label.rectTransform;
                    caption.anchoredPosition=new Vector2(0,caption.anchoredPosition.y);
                    caption.sizeDelta=new Vector2(width-16,caption.sizeDelta.y);
                }
                float height=Mathf.Max(compact?row.icon.rectTransform.rect.height+2:34,row.label.preferredHeight+(compact?2:6));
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
                var icon = rows[i].icon;
                icon.sprite = entry.heading ? null : art.BagIngredient(entry.id) ?? sharedIngredientArtwork?.BagIngredient(entry.id);
                icon.enabled = icon.sprite != null;
                icon.preserveAspect = true;
                if (rows[i].quantity != null) rows[i].quantity.text = entry.heading?"":entry.quantity > 0 ? "×" + entry.quantity : "—";
                if (rows[i].status != null) rows[i].status.gameObject.SetActive(false);
            }
            content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(1, visible * rowHeight));
            scroll.StopMovement();content.anchoredPosition=Vector2.zero;scroll.verticalNormalizedPosition=1;
            if(foodContent!=null && foodContent.parent.GetComponent<ScrollRect>() is ScrollRect foodScroll){foodScroll.StopMovement();foodContent.anchoredPosition=Vector2.zero;foodScroll.verticalNormalizedPosition=1;}
            previous.gameObject.SetActive(false);next.gameObject.SetActive(false);
            RefreshScrollHint();
        }
        float IngredientPageStep =>
            Mathf.Max(displayedIngredientRowHeight, Mathf.Floor(scroll.viewport.rect.height / displayedIngredientRowHeight) * displayedIngredientRowHeight);

        float IngredientOverflow => Mathf.Max(0, content.rect.height - scroll.viewport.rect.height);

        void ChangeIngredientPage(int direction)
        {
            float overflow = IngredientOverflow;
            if (overflow <= 1) return;
            float step = IngredientPageStep;
            int current = Mathf.Approximately(scroll.verticalNormalizedPosition, 0)
                ? Mathf.CeilToInt(overflow / step)
                : Mathf.RoundToInt(content.anchoredPosition.y / step);
            float offset = Mathf.Clamp((current + direction) * step, 0, overflow);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1 - offset / overflow;
            RefreshScrollHint();
        }

        void RefreshScrollHint()
        {
            bool overflow = RequiresIngredientScroll;
            bool pages = overflow && artworkBackground != null && pagingConnected;
            previous.gameObject.SetActive(pages);
            next.gameObject.SetActive(pages);
            if (pages)
            {
                int last = Mathf.CeilToInt(IngredientOverflow / IngredientPageStep);
                int index = scroll.verticalNormalizedPosition <= .001f ? last :
                    Mathf.Clamp(Mathf.RoundToInt(content.anchoredPosition.y / IngredientPageStep), 0, last);
                previous.interactable = index > 0;
                next.interactable = index < last;
                pageLabel.text = $"{index + 1} / {last + 1}";
            }
            else pageLabel.text = overflow ? "마우스 휠로 재료 보기" : "";
            DeliveryReadableStyle.TextStyle(pageLabel, 15);
            pageLabel.alignment = TextAnchor.MiddleCenter;
            pageLabel.resizeTextForBestFit = true;
            pageLabel.resizeTextMinSize = 10;
            pageLabel.resizeTextMaxSize = 15;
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
