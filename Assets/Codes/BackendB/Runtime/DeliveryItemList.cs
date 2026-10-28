using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace CookAndRun.Delivery
{
    /// <summary>편집 시점에 저장한 행을 재사용. 음식과 각 버거의 실제 재료를 보여주며 정답을 판정하지 않는다.</summary>
    public sealed class DeliveryItemList : MonoBehaviour
    {
        [System.Serializable] public sealed class Row { public GameObject root; public Image icon; public Text label; }
        public DeliveryArtAssets art;
        public Row[] rows;
        public RectTransform content;
        public ScrollRect scroll;
        public Button previous, next;
        public Text pageLabel;
        readonly List<Entry> entries = new List<Entry>();
        struct Entry { public string id, text; public Entry(string id, string text) { this.id = id; this.text = text; } }
        int page;
        void Awake()
        {
            previous.onClick.AddListener(() => { page--; Render(); }); next.onClick.AddListener(() => { page++; Render(); });
        }
        public void Show(Meal meal, bool actual)
        {
            entries.Clear(); page = 0;
            foreach (var food in meal.foods) entries.Add(new Entry(food.id, food.label + "  × " + food.count));
            for (int i = 0; i < meal.burgers.Count; i++)
            {
                entries.Add(new Entry("burger", "햄버거 " + (i + 1) + (actual ? " · 실제 포함 재료" : " · 주문 재료")));
                foreach (var ingredient in meal.burgers[i].ingredients)
                    entries.Add(new Entry(ingredient.id, (actual ? "✓ " : "") + ingredient.label + "  × " + ingredient.count));
            }
            Render(); gameObject.SetActive(true);
        }
        void Render()
        {
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (entries.Count - 1) / rows.Length));
            int visible = Mathf.Min(rows.Length, entries.Count - page * rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].root.SetActive(i < visible);
                if (i >= visible) continue;
                var entry = entries[page * rows.Length + i]; rows[i].label.text = entry.text;
                rows[i].icon.sprite = art.Food(entry.id); rows[i].icon.enabled = rows[i].icon.sprite != null;
            }
            content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(1, visible * 46));
            scroll.verticalNormalizedPosition = 1;
            previous.gameObject.SetActive(page > 0); next.gameObject.SetActive((page + 1) * rows.Length < entries.Count);
            pageLabel.text = entries.Count > rows.Length ? (page + 1) + "페이지" : "";
        }
        public void Scroll(PointerEventData e)
        {
            if (e.scrollDelta.y < 0 && scroll.verticalNormalizedPosition <= .001f && (page + 1) * rows.Length < entries.Count) { page++; Render(); }
            else if (e.scrollDelta.y > 0 && scroll.verticalNormalizedPosition >= .999f && page > 0) { page--; Render(); scroll.verticalNormalizedPosition = 0; }
            else scroll.OnScroll(e);
        }
    }
}
