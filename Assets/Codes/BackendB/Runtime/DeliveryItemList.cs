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
        bool actualContents;
        int burgerIndex;
        string inspectedFood="burger";
        readonly List<Entry> entries = new List<Entry>();
        struct Entry { public string id, text; public int quantity; public bool ingredient; public Entry(string id, string text, int quantity, bool ingredient = false) { this.id = id; this.text = text; this.quantity = quantity; this.ingredient = ingredient; } }
        int page;
        readonly List<Entry> foodEntries=new List<Entry>();
        void Awake()
        {
            previous.onClick.AddListener(() => { page--; Render(); }); next.onClick.AddListener(() => { page++; Render(); });
            if (burgerPrevious != null) burgerPrevious.onClick.AddListener(() => { burgerIndex--; BuildEntries(); });
            if (burgerNext != null) burgerNext.onClick.AddListener(() => { burgerIndex++; BuildEntries(); });
        }
        public void Show(Meal meal, bool actual)
        {
            ApplyReadableRows();
            shown = meal; actualContents = actual; burgerIndex = 0; inspectedFood="burger"; BuildEntries(); gameObject.SetActive(true);
        }
        void BuildEntries()
        {
            entries.Clear(); foodEntries.Clear(); page = 0;
            foreach (var food in shown.foods.GroupBy(f => f.id)) entries.Add(new Entry(food.Key, DisplayName(food), food.Sum(f => f.count)));
            if(foodRows!=null && foodRows.Length>0) { foodEntries.AddRange(entries); entries.Clear(); }
            burgerIndex = Mathf.Clamp(burgerIndex, 0, Mathf.Max(0, shown.burgers.Count - 1));
            if (shown.burgers.Count > 0 && inspectedFood=="burger")
            {
                var ingredients = shown.burgers[burgerIndex].ingredients;
                foreach (var ingredient in catalog.Concat(ingredients).GroupBy(a => a.id)) {
                    int quantity = ingredients.Where(a => a.id == ingredient.Key).Sum(a => a.count);
                    entries.Add(new Entry(ingredient.Key, DisplayName(ingredient), quantity, actualContents));
                }
            }
            if(inspectedFood!="burger") {
                foreach(var food in shown.foods.Where(f=>f.id==inspectedFood).GroupBy(f=>f.id))
                    entries.Add(new Entry(food.Key,DisplayName(food),food.Sum(f=>f.count)));
            }
            if (burgerLabel != null) burgerLabel.text = inspectedFood!="burger"?"선택한 음식":shown.burgers.Count > 0 ? "햄버거 " + (burgerIndex + 1) + " / " + shown.burgers.Count : "구성품";
            if (burgerPrevious != null) burgerPrevious.gameObject.SetActive(inspectedFood=="burger" && burgerIndex > 0);
            if (burgerNext != null) burgerNext.gameObject.SetActive(inspectedFood=="burger" && burgerIndex + 1 < shown.burgers.Count);
            Render();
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
            rowHeight=30;
            // 에셋에 그려진 음식 제목 아래에 목록을 둔다. 음식이 많으면 이 영역 안에서만 스크롤한다.
            if(foodContent!=null && foodContent.parent is RectTransform viewport) {
                viewport.anchoredPosition=new Vector2(0,46);viewport.sizeDelta=new Vector2(215,60);
            }
            foreach(var row in rows.Concat(foodRows)) {
                var root=(RectTransform)row.root.transform;root.sizeDelta=new Vector2(210,30);
                Place(row.icon.rectTransform,-90,24);Place(row.label.rectTransform,-22,108);
                Place(row.quantity.rectTransform,55,40);
                row.icon.maskable=true;row.label.maskable=true;row.quantity.maskable=true;
                if(row.status!=null)row.status.maskable=true;
                // 기존 에셋에서 마스크를 끈 행도 현재 ScrollRect에 다시 등록한다.
                row.icon.RecalculateClipping();row.label.RecalculateClipping();row.quantity.RecalculateClipping();
                if(row.status!=null)row.status.RecalculateClipping();
                DeliveryReadableStyle.TextStyle(row.label,15);row.label.alignment=TextAnchor.MiddleLeft;
                DeliveryReadableStyle.TextStyle(row.quantity,15,true);row.quantity.alignment=TextAnchor.MiddleRight;
                if(row.status!=null)Place(row.status.rectTransform,91,18);
            }
            DeliveryReadableStyle.TextStyle(burgerLabel,15,true);
        }
        static void Place(RectTransform rect,float x,float width) {
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,.5f);
            rect.anchoredPosition=new Vector2(x,-15);rect.sizeDelta=new Vector2(width,width<30?width:30);
        }
        void Render()
        {
            int total=Mathf.Max(entries.Count,foodEntries.Count);
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (total - 1) / rows.Length));
            if(foodRows!=null && foodRows.Length>0) {
                for(int i=0;i<foodRows.Length;i++) {
                    int index=page*rows.Length+i;var row=foodRows[i];row.root.SetActive(index<foodEntries.Count);
                    if(index>=foodEntries.Count) continue;
                    var food=foodEntries[index];
                    var hit=row.root.GetComponent<Image>();if(hit==null)hit=row.root.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
                    var hover=row.root.GetComponent<DeliveryFoodHover>();if(hover==null)hover=row.root.AddComponent<DeliveryFoodHover>();hover.Bind(this,food.id);
                    row.label.text=food.text;row.quantity.text="×"+food.quantity;
                    row.icon.sprite=art.Food(food.id);row.icon.enabled=row.icon.sprite!=null;
                    ((RectTransform)row.root.transform).anchoredPosition=new Vector2(0,-i*rowHeight);
                }
                foodContent.sizeDelta=new Vector2(foodContent.sizeDelta.x,Mathf.Max(1,Mathf.Min(rows.Length,foodEntries.Count-page*rows.Length)*rowHeight));
            }
            int visible = Mathf.Max(0,Mathf.Min(rows.Length, entries.Count - page * rows.Length));
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].root.SetActive(i < visible);
                if (i >= visible) continue;
                var entry = entries[page * rows.Length + i]; rows[i].label.text = entry.text;
                if(foodRows!=null && foodRows.Length>0) ((RectTransform)rows[i].root.transform).anchoredPosition=new Vector2(0,-i*rowHeight);
                rows[i].icon.sprite = art.Food(entry.id); rows[i].icon.enabled = rows[i].icon.sprite != null;
                if (rows[i].quantity != null) rows[i].quantity.text = entry.quantity > 0 ? "×" + entry.quantity : "—";
                if (rows[i].status != null) { rows[i].status.gameObject.SetActive(entry.ingredient); rows[i].status.sprite = art.Food(entry.quantity > 0 ? "success" : "failure"); }
            }
            content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(1, visible * rowHeight));
            scroll.verticalNormalizedPosition = 1;
            previous.gameObject.SetActive(page > 0); next.gameObject.SetActive((page + 1) * rows.Length < total);
            pageLabel.text = total > rows.Length ? (page + 1) + "페이지" : "";
        }
        /// <summary>고정한 봉투의 음식에 마우스를 올리면 실제 재료/수량만 보여준다. 주문이나 봉투는 변경하지 않는다.</summary>
        public void InspectFood(string id)
        {
            if(shown==null || inspectedFood==id)return;
            inspectedFood=id;BuildEntries();
        }
        public void Scroll(PointerEventData e)
        {
            if (e.scrollDelta.y < 0 && scroll.verticalNormalizedPosition <= .001f && (page + 1) * rows.Length < entries.Count) { page++; Render(); }
            else if (e.scrollDelta.y > 0 && scroll.verticalNormalizedPosition >= .999f && page > 0) { page--; Render(); scroll.verticalNormalizedPosition = 0; }
            else scroll.OnScroll(e);
        }
    }
}
