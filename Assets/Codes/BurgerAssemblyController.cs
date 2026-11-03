using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Cooking
{
    /// <summary>F/통·트레이 클릭으로 선택한 재료를 쌓고 A/D·방향키로도 재료를 선택한다. 선택한 통에만 노란 하이라이트를 표시한다.</summary>
    public sealed class BurgerAssemblyController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private Sprite bottomBun;
        [SerializeField] private Sprite[] ingredients = new Sprite[10];
        [SerializeField] private Button finishButton;
        [SerializeField] private Button backButton;
        private PattyTrayStock stock;
        private readonly BurgerCompletionState completion = new BurgerCompletionState();
        private readonly List<BurgerIngredient> recipeLayers = new List<BurgerIngredient>();
        private BurgerRecipe pendingBurger;
        private readonly List<SpriteRenderer> layers = new List<SpriteRenderer>();
        private readonly List<LineRenderer> highlights = new List<LineRenderer>();
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        private Sprite runtimeOlives;
        private GameRuleUI[] ruleWindows;
        private Transform layerRoot, highlightRoot;
        private Material highlightMaterial;
        private int selectedIngredientIndex = 9, initializedFrame;
        private float accumulatedHeight;
        private const float SourceWidth = 1672, SourceHeight = 940;
        private const float DefaultLayerSpacing = 25, ThinLayerSpacing = 5;
        private const float OnionLayerSpacing = 14, CheeseLayerSpacing = 8;

        // 현재 원본 스프라이트의 보이는 영역 중심(스프라이트 사각형 기준 정규화). 올리브, 케첩, 머스터드, 마요네즈 순.
        private static readonly Vector2[] OverlayVisibleCenters =
        {
            new Vector2(882.5f / 1774, 425.5f / 887),
            new Vector2(633f / 1266, 74f / 149),
            new Vector2(634f / 1268, 76f / 151),
            new Vector2(635.5f / 1271, 76.5f / 153)
        };

        // 원본 이미지의 왼쪽 위를 기준으로 각 통의 외곽을 지정한다. 배경 이미지 자체는 변경하지 않는다.
        private static readonly Vector2[][] ContainerOutlines =
        {
            new[] { new Vector2(103, 425), new Vector2(276, 425), new Vector2(240, 548), new Vector2(25, 548) },
            new[] { new Vector2(290, 425), new Vector2(457, 425), new Vector2(432, 548), new Vector2(250, 548) },
            new[] { new Vector2(471, 425), new Vector2(641, 425), new Vector2(624, 548), new Vector2(445, 548) },
            new[] { new Vector2(657, 425), new Vector2(826, 425), new Vector2(826, 548), new Vector2(638, 548) },
            new[] { new Vector2(842, 425), new Vector2(1010, 425), new Vector2(1032, 548), new Vector2(835, 548) },
            new[] { new Vector2(1025, 425), new Vector2(1191, 425), new Vector2(1230, 548), new Vector2(1046, 548) },
            new[] { new Vector2(1241, 421), new Vector2(1253, 421), new Vector2(1258, 445), new Vector2(1273, 454), new Vector2(1280, 536), new Vector2(1228, 536), new Vector2(1222, 453), new Vector2(1237, 444) },
            new[] { new Vector2(1299, 421), new Vector2(1310, 421), new Vector2(1316, 445), new Vector2(1329, 454), new Vector2(1334, 536), new Vector2(1285, 536), new Vector2(1279, 454), new Vector2(1294, 445) },
            new[] { new Vector2(1355, 421), new Vector2(1366, 421), new Vector2(1371, 445), new Vector2(1385, 455), new Vector2(1393, 536), new Vector2(1342, 536), new Vector2(1336, 454), new Vector2(1350, 445) },
            new[] { new Vector2(1405, 425), new Vector2(1577, 425), new Vector2(1650, 548), new Vector2(1449, 548) }
        };
        private Vector3[][] highlightPaths;

        /// <summary>표시 담당이 읽는 현재 재료 번호(왼쪽 패티=0, 오른쪽 번=9). 처음에는 번이 선택된다.</summary>
        public int SelectedIngredientIndex => selectedIngredientIndex;
        /// <summary>표시/검증 담당이 읽는 도마 위 레이어 수. 선택한 재료가 입력 순서대로 쌓인다.</summary>
        public int LayerCount => layers.Count;
        /// <summary>도마에 올린 패티 수(개). 완성 전에는 사용 예정으로 집계하며 트레이 재고는 차감하지 않는다.</summary>
        public int PlacedPattyCount => completion.PattyCount;
        /// <summary>완성 버튼 표시 담당이 읽는다. 기존 조립·입력 조건과 사용 예정 패티 수를 충족해야 true다.</summary>
        public bool CanCompleteBurger => CanUseInput() && stock != null && KitchenPattyInventory.CanStoreBurger && completion.CanComplete(layers.Count, stock.Count);
        /// <summary>프론트가 읽는 현재 버거의 완성 확정 여부. true이면 같은 버거를 다시 조립하거나 차감하지 않는다.</summary>
        public bool IsCompleted => completion.IsCompleted;

        private void OnEnable()
        {
            stock = PattyTrayStock.Instance;
            stock.Changed += OnStockChanged;
            if (finishButton != null) finishButton.onClick.AddListener(OnFinishClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
            RefreshFinishButton();
        }

        private void OnDisable()
        {
            if (stock != null) stock.Changed -= OnStockChanged;
            if (finishButton != null)
            {
                finishButton.onClick.RemoveListener(OnFinishClicked);
                finishButton.interactable = false;
            }
            if (backButton != null)
            {
                backButton.onClick.RemoveListener(OnBackClicked);
                backButton.interactable = false;
            }
        }

        private void OnStockChanged(int count) { RefreshFinishButton(); }
        private void OnFinishClicked()
        {
            var overlay = GetComponentInParent<BurgerAssemblyOverlay>();
            if (overlay == null && !Application.CanStreamedLevelBeLoaded("Kitchen")) return;
            if (!TryCompleteBurger()) return;
            if (overlay != null) overlay.Close();
            else BurgerKitchenReturn.LoadKitchen();
        }
        private void OnBackClicked()
        {
            var overlay = GetComponentInParent<BurgerAssemblyOverlay>();
            if (overlay == null && !Application.CanStreamedLevelBeLoaded("Kitchen")) return;
            if (!CanUseInput() || !completion.TryCancel()) return;
            // 예약한 재료만 취소하며 보관함과 패티 트레이는 차감하지 않는다.
            pendingBurger = null;
            recipeLayers.Clear();
            layers.Clear();
            if (layerRoot != null) Destroy(layerRoot.gameObject);
            layerRoot = null;
            if (overlay != null) overlay.Close();
            else BurgerKitchenReturn.LoadKitchen();
        }
        private void RefreshFinishButton()
        {
            if (finishButton != null) finishButton.interactable = CanCompleteBurger;
            if (backButton != null) backButton.interactable = CanUseInput();
        }

        /// <summary>
        /// 완성 버튼 담당이 클릭 시 호출. 조립한 재료 기록을 기존 인벤토리에 저장하고 사용한 패티 수만큼 한 번 차감한 뒤 완성을 확정한다.
        /// 조립 없음/인벤토리 가득 참/패티 부족/입력 차단/이미 확정/처리 중이면 false이며 추가 등록·차감하지 않는다. 화면은 별도로 차감하지 않는다.
        /// </summary>
        public bool TryCompleteBurger()
        {
            if (!CanCompleteBurger) return false;
            if (pendingBurger == null) pendingBurger = new BurgerRecipe(recipeLayers);
            bool completed = completion.TryCompleteWithCommit(layers.Count, stock.Count,
                amount => amount == pendingBurger.PattyCount && KitchenPattyInventory.TryStoreBurger(pendingBurger, stock.TryConsume));
            RefreshFinishButton();
            return completed;
        }

        private void Awake()
        {
            initializedFrame = Time.frameCount;
            ruleWindows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            layerRoot = new GameObject("BurgerLayers").transform;
            layerRoot.SetParent(transform, false);
            // 분리 임포트된 올리브 조각은 원본 텍스처 전체를 한 재료로 표시한다.
            if (ingredients.Length > 5 && ingredients[5] != null)
            {
                Texture2D texture = ingredients[5].texture;
                runtimeOlives = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
                runtimeOlives.name = "burger_olive_slices_assembly";
                ingredients[5] = runtimeOlives;
            }
            BuildHighlight();
            RefreshHighlight();
        }

        private bool CanUseInput()
        {
            if (!isActiveAndEnabled || completion.IsLocked ||
                Time.timeScale <= 0 || Input.GetKeyDown(KeyCode.Escape)) return false;
            var flow = GameFlowController.Instance;
            if (flow != null && (flow.IsLoading || (flow.HasRun && !flow.CanAcceptActions))) return false;
            if (ruleWindows != null)
                foreach (var window in ruleWindows) if (window != null && window.IsOpen) return false;
            return true;
        }

        private void Update()
        {
            RefreshFinishButton();
            if (Time.frameCount <= initializedFrame || !CanUseInput()) return;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) SelectIngredient(-1);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) SelectIngredient(1);
            bool placeFromMouse = Input.GetMouseButtonDown(0) && HandleMouseClick();
            if (Input.GetKeyDown(KeyCode.F) || placeFromMouse) TryPlaceSelectedIngredient();
        }

        // 통·트레이 클릭은 해당 재료를 선택하고 추가를 요청한다. F와 동시에 눌러도 한 번만 올린다.
        private bool HandleMouseClick()
        {
            Vector2 screenPosition = Input.mousePosition;
            if (IsPointerOverUI(screenPosition) || !TryGetPointerPixel(screenPosition, out Vector2 pixel)) return false;
            for (int i = 0; i < ContainerOutlines.Length && i < ingredients.Length; i++)
            {
                if (!ContainsPoint(ContainerOutlines[i], pixel)) continue;
                selectedIngredientIndex = i;
                RefreshHighlight();
                return true;
            }
            return false;
        }

        private bool IsPointerOverUI(Vector2 screenPosition)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            // 현재 클릭 좌표로 즉시 검사한다. EventSystem의 Update 순서나 마우스 포인터 ID에 의존하지 않는다.
            var pointer = new PointerEventData(events) { position = screenPosition };
            pointerHits.Clear();
            events.RaycastAll(pointer, pointerHits);
            return pointerHits.Count > 0;
        }

        private bool TryGetPointerPixel(Vector2 screenPosition, out Vector2 pixel)
        {
            pixel = Vector2.zero;
            if (background == null || background.sprite == null) return false;
            Camera sceneCamera = Camera.main;
            if (sceneCamera == null || !sceneCamera.pixelRect.Contains(screenPosition)) return false;
            Ray ray = sceneCamera.ScreenPointToRay(screenPosition);
            var plane = new Plane(background.transform.forward, background.transform.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            Vector3 local = background.transform.InverseTransformPoint(ray.GetPoint(distance));
            Bounds bounds = background.sprite.bounds;
            pixel = new Vector2((local.x - bounds.min.x) / bounds.size.x * SourceWidth,
                (bounds.max.y - local.y) / bounds.size.y * SourceHeight);
            return pixel.x >= 0 && pixel.x <= SourceWidth && pixel.y >= 0 && pixel.y <= SourceHeight;
        }

        private static bool ContainsPoint(Vector2[] polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        /// <summary>입력 담당이 A/왼쪽=-1, D/오른쪽=1로 호출. 양 끝에서 반대쪽 재료로 순환하며 선택 테두리를 함께 이동한다.</summary>
        public void SelectIngredient(int direction)
        {
            if (!CanUseInput() || ingredients.Length == 0) return;
            selectedIngredientIndex = (selectedIngredientIndex + direction + ingredients.Length) % ingredients.Length;
            RefreshHighlight();
        }

        /// <summary>F/통·트레이 왼쪽 클릭 입력 담당이 호출. 선택한 재료를 추가하며, 첫 레이어로 번을 선택하면 밑번, 이후 번은 윗번을 사용한다. 패티는 트레이 수량까지만 사용 예정으로 집계하며 실제 차감은 완성 시에만 한다. 실패는 false다.</summary>
        public bool TryPlaceSelectedIngredient()
        {
            if (!CanUseInput() || background == null || background.sprite == null || layerRoot == null) return false;
            bool addingBottomBun = layers.Count == 0 && selectedIngredientIndex == ingredients.Length - 1;
            Sprite sprite = addingBottomBun ? bottomBun : ingredients[selectedIngredientIndex];
            if (sprite == null) return false;
            bool addingPatty = selectedIngredientIndex == 0;
            if (addingPatty && (stock == null || !completion.TryAddPatty(stock.Count))) return false;
            var renderer = new GameObject("Layer" + layers.Count + "_" + sprite.name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(layerRoot, false);
            renderer.sprite = sprite;
            renderer.sortingLayerID = background.sortingLayerID;
            renderer.sortingOrder = 10 + layers.Count;
            float worldWidth = background.bounds.size.x * 280 / SourceWidth;
            float scale = worldWidth / sprite.bounds.size.x;
            renderer.transform.localScale = Vector3.one * scale;
            if (recipeLayers.Count > 0)
            {
                // 바로 아래 재료의 두께에 맞춰 간격을 적용한다. 단위는 배경 원본 이미지의 픽셀이다.
                BurgerIngredient below = recipeLayers[recipeLayers.Count - 1];
                bool thinLayer = below == BurgerIngredient.Olives || below == BurgerIngredient.Ketchup ||
                    below == BurgerIngredient.Mustard || below == BurgerIngredient.Mayonnaise;
                accumulatedHeight += thinLayer ? ThinLayerSpacing :
                    below == BurgerIngredient.Onion ? OnionLayerSpacing :
                    below == BurgerIngredient.Cheese ? CheeseLayerSpacing : DefaultLayerSpacing;
            }
            float pixelHeight = sprite.bounds.size.y / sprite.bounds.size.x * 280;
            renderer.transform.position = MapPoint(new Vector2(836, 785 - accumulatedHeight - pixelHeight / 2)) -
                Vector3.Scale(sprite.bounds.center, renderer.transform.localScale);
            if (selectedIngredientIndex >= 5 && selectedIngredientIndex <= 8 && bottomBun != null)
            {
                // 올리브·소스의 보이는 중심을 번 표면 안쪽에 맞춘다. 기존 층 높이와 이미지 배율은 그대로 사용한다.
                Vector2 center = OverlayVisibleCenters[selectedIngredientIndex - 5];
                Vector3 visibleCenter = new Vector3(center.x * sprite.rect.width - sprite.pivot.x,
                    center.y * sprite.rect.height - sprite.pivot.y, 0) / sprite.pixelsPerUnit;
                float surfaceCenterHeight = bottomBun.bounds.size.y / bottomBun.bounds.size.x * 140;
                // 얇고 넓은 소스는 타원형 표면의 중앙 쪽으로 15픽셀 보정한다.
                if (selectedIngredientIndex >= 6) surfaceCenterHeight -= 15;
                renderer.transform.position = MapPoint(new Vector2(836, 785 - accumulatedHeight - surfaceCenterHeight)) -
                    Vector3.Scale(visibleCenter, renderer.transform.localScale);
            }
            layers.Add(renderer);
            recipeLayers.Add(addingBottomBun ? BurgerIngredient.BottomBun : (BurgerIngredient)selectedIngredientIndex);
            pendingBurger = null;
            RefreshFinishButton();
            return true;
        }

        private Vector3 MapPoint(Vector2 pixel)
        {
            Bounds bounds = background.sprite.bounds;
            return background.transform.TransformPoint(new Vector3(bounds.min.x + pixel.x / SourceWidth * bounds.size.x,
                bounds.max.y - pixel.y / SourceHeight * bounds.size.y, 0));
        }

        private void BuildHighlight()
        {
            if (background == null || background.sprite == null) return;
            highlightRoot = new GameObject("SelectionHighlight").transform;
            highlightRoot.SetParent(transform, false);
            highlightMaterial = new Material(Shader.Find("Sprites/Default"));
            highlightPaths = new Vector3[ContainerOutlines.Length][];
            for (int i = 0; i < ContainerOutlines.Length; i++)
            {
                List<Vector2> path = RoundedOutline(ContainerOutlines[i], 3, 10);
                highlightPaths[i] = new Vector3[path.Count];
                for (int p = 0; p < path.Count; p++) highlightPaths[i][p] = MapPoint(path[p]);
            }
            float[] widths = { 12, 6, 2.5f };
            Color[] colors = { new Color(1, 0.75f, 0, 0.16f), new Color(1, 0.84f, 0.05f, 0.45f), new Color(1, 0.95f, 0.28f, 1) };
            for (int i = 0; i < widths.Length; i++)
            {
                var line = new GameObject("Glow" + i).AddComponent<LineRenderer>();
                line.transform.SetParent(highlightRoot, false);
                line.sharedMaterial = highlightMaterial;
                line.useWorldSpace = true;
                line.loop = true;
                line.numCornerVertices = 8;
                line.widthMultiplier = background.bounds.size.x / SourceWidth * widths[i];
                line.startColor = line.endColor = colors[i];
                line.sortingLayerID = background.sortingLayerID;
                line.sortingOrder = 100 + i;
                highlights.Add(line);
            }
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        private static List<Vector2> RoundedOutline(Vector2[] polygon, float gap, float radius)
        {
            var offset = new Vector2[polygon.Length];
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 before = (polygon[i] - polygon[(i + polygon.Length - 1) % polygon.Length]).normalized;
                Vector2 after = (polygon[(i + 1) % polygon.Length] - polygon[i]).normalized;
                Vector2 normalBefore = new Vector2(before.y, -before.x);
                Vector2 normalAfter = new Vector2(after.y, -after.x);
                Vector2 a = polygon[i] + normalBefore * gap, b = polygon[i] + normalAfter * gap;
                float cross = Cross(before, after);
                offset[i] = Mathf.Abs(cross) < 0.0001f ? (a + b) / 2 : a + before * (Cross(b - a, after) / cross);
            }
            var path = new List<Vector2>(polygon.Length * 9);
            for (int i = 0; i < offset.Length; i++)
            {
                Vector2 corner = offset[i];
                Vector2 before = offset[(i + offset.Length - 1) % offset.Length] - corner;
                Vector2 after = offset[(i + 1) % offset.Length] - corner;
                float rounding = Mathf.Min(radius, before.magnitude * 0.3f, after.magnitude * 0.3f);
                Vector2 start = corner + before.normalized * rounding, end = corner + after.normalized * rounding;
                for (int step = 0; step <= 8; step++)
                {
                    float t = step / 8f;
                    path.Add((1 - t) * (1 - t) * start + 2 * (1 - t) * t * corner + t * t * end);
                }
            }
            return path;
        }

        private void RefreshHighlight()
        {
            if (highlightPaths == null) return;
            Vector3[] path = highlightPaths[selectedIngredientIndex];
            foreach (var line in highlights) { line.positionCount = path.Length; line.SetPositions(path); }
        }

        private void OnDestroy()
        {
            if (highlightMaterial != null) Destroy(highlightMaterial);
            if (runtimeOlives != null) Destroy(runtimeOlives);
        }
    }
}
