using System.Collections.Generic;
using CookAndRun.Audio;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Cooking
{
    /// <summary>1~3으로 조립 작업을 전환한다. F는 재료만 추가하며 저장은 완성 버튼으로 요청한다. 통 클릭·A/D·Backspace는 기존 조작을 유지한다.</summary>
    public sealed class BurgerAssemblyController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private Sprite bottomBun;
        [SerializeField] private Sprite[] ingredients = new Sprite[10];
        [SerializeField] private Button finishButton;
        [SerializeField] private Button backButton;
        private PattyTrayStock stock;
        private BurgerCompletionState completion = new BurgerCompletionState();
        private readonly List<BurgerIngredient> recipeLayers = new List<BurgerIngredient>();
        private BurgerRecipe pendingBurger;
        private readonly List<SpriteRenderer> layers = new List<SpriteRenderer>();
        private readonly List<LineRenderer> highlights = new List<LineRenderer>();
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        private Sprite runtimeOlives;
        private TutorialBurgerPlan tutorialPlan;
        private string tutorialFeedback;
        private float feedbackUntil;
        /// <summary>튜토리얼 표시 담당 읽기: 실제 주문 기반 안내 사용 여부. 본편에서는 false로 자유 조립을 유지한다.</summary>
        public bool HasTutorialPlan => tutorialPlan != null;
        internal bool NeedsOnionUndo => tutorialPlan != null && tutorialPlan.OnionPracticeLayer >= 0 &&
            recipeLayers.Count == tutorialPlan.OnionPracticeLayer + 1 && recipeLayers[recipeLayers.Count - 1] == BurgerIngredient.Onion;
        internal BurgerIngredient? NextTutorialLayer
        {
            get
            {
                if (tutorialPlan == null || NeedsOnionUndo || recipeLayers.Count >= tutorialPlan.Layers.Count) return null;
                if (!BurgerDraftWorkspace.PracticedOnionUndo && recipeLayers.Count == tutorialPlan.OnionPracticeLayer)
                    return BurgerIngredient.Onion;
                return tutorialPlan.Layers[recipeLayers.Count];
            }
        }
        internal string IngredientReminder
        {
            get
            {
                if (NeedsOnionUndo) return "앗! 실수로 양파를 넣어버렸네…";
                if (NextTutorialLayer == BurgerIngredient.Cheese && recipeLayers.Count > 0 &&
                    recipeLayers[recipeLayers.Count - 1] == BurgerIngredient.Cheese) return "치즈를 하나 더 올리고...";
                return null;
            }
        }
        /// <summary>안내 담당이 매 프레임 읽는 요청사항 확인 대기 여부. 튜토리얼에서만 닫힌 주문창을 먼저 안내한다.
        /// 표시 조회이며 조립/시간/재화를 변경하지 않는다. 새 화면도 현재 값을 읽고 별도 이벤트 구독은 필요 없다.</summary>
        public bool TutorialNeedsOrderReview => tutorialPlan != null && !TutorialExitReady &&
            (Stage1Run.Instance?.hud==null || !Stage1Run.Instance.hud.ordersPanel.activeSelf);
        /// <summary>표시 담당이 읽는 다음 재료 번호(0~9). 모두 올렸거나 일반 조립이면 -1이다.</summary>
        public int NextTutorialIngredientIndex => NextTutorialLayer is BurgerIngredient item ?
            (item == BurgerIngredient.BottomBun ? 9 : (int)item) : -1;
        /// <summary>표시 담당 읽기: 현재 주문의 재료와 수량이 완성됐는지 여부. 별도 음식/패티 소비를 하지 않는다.</summary>
        public bool TutorialRecipeReady => tutorialPlan != null && tutorialPlan.IsComplete(recipeLayers);
        /// <summary>프론트 화살표가 읽는 실제 다음 재료 통의 월드 좌표. 일반 조립/완료 시 배경 중심을 반환한다.</summary>
        public Vector3 TutorialTargetPosition
        {
            get
            {
                int i=NextTutorialIngredientIndex;if(i<0)return background==null?transform.position:background.bounds.center;
                var points=ContainerOutlines[i];float x=0,y=float.MaxValue;
                foreach(var v in points){x+=v.x;y=Mathf.Min(y,v.y);}return MapPoint(new Vector2(x/points.Length,y));
            }
        }
        /// <summary>프론트가 읽는 실제 완성 버튼. 완료 강조/화살표 표시용이며 버튼 동작은 기존 완성 함수에 맡긴다.</summary>
        public Button TutorialFinishButton => finishButton;
        /// <summary>튜토리얼 안내 담당 읽기: 버거가 실제 인벤토리에 저장된 뒤 true다. 다음 재료 대신 나가기 안내를 표시하며 추가 차감하지 않는다.</summary>
        public bool TutorialExitReady => tutorialPlan != null && IsCompleted;
        /// <summary>완성 후 안내 화살표가 가리킬 기존 뒤로 가기 버튼. 클릭/Esc 키로 조립 화면을 닫으며 저장된 버거는 유지한다.</summary>
        public Button TutorialBackButton => backButton;
        /// <summary>튜토리얼 안내 담당이 매 프레임 읽는 현재 한 동작 설명. 잘못된 재료는 짧은 정정 안내를 우선한다.</summary>
        public string TutorialInstruction
        {
            get
            {
                if(tutorialPlan==null)return "";
                if(TutorialExitReady)return "햄버거를 보관했어요.\n뒤로 가기 또는 Esc 키로 조립 화면을 나가세요.";
                if(TutorialNeedsOrderReview)return "먼저 주문 요청사항을 클릭하거나 E 키로 펼쳐 주세요.\n기본 햄버거에는 모든 재료가 하나씩 들어가요.";
                if(Time.unscaledTime<feedbackUntil)return tutorialFeedback;
                if(TutorialRecipeReady)return "주문에 맞게 다 올렸어요.\n햄버거 완성하기 버튼을 눌러 주세요.";
                if (NeedsOnionUndo) return "Backspace 키로 방금 올린 양파를 빼세요.";
                var ingredient=NextTutorialLayer.Value;
                return (recipeLayers.Count+1)+" / "+tutorialPlan.Layers.Count+"  "+TutorialBurgerPlan.IngredientObjectName(ingredient)+" 올리세요.\nF: 재료 올리기 · Backspace: 한 단계 취소\n← / → 또는 A / D 키로 재료를 선택하세요.";
            }
        }
        private GameRuleUI[] ruleWindows;
        private Transform layerRoot, highlightRoot;
        private Material highlightMaterial;
        private int selectedIngredientIndex = 9, initializedFrame;
        private float accumulatedHeight;
        private KitchenTraySabotageSettings sabotageSettings;
        private readonly Sprite[] legacySabotageSprites = new Sprite[2];
        private Button undoButton;
        private readonly List<Button> draftButtons = new List<Button>();
        public int SelectedDraft => BurgerDraftWorkspace.Selected;
        private int AvailablePatties => stock == null ? 0 : System.Math.Max(0,stock.Count-BurgerDraftWorkspace.OtherPatties(SelectedDraft));
        /// <summary>표시/버튼 연결용. 미완성 현재 슬롯의 마지막 재료가 있을 때만 취소 가능하다.</summary>
        public bool CanUndoIngredient => CanUseInput() && recipeLayers.Count>0;
        private const float SourceWidth = 1672, SourceHeight = 940;
        private const float BunWidth = 280;
        private const float DefaultLayerSpacing = 25, ThinLayerSpacing = 5;
        private const float OnionLayerSpacing = 14, CheeseLayerSpacing = 8;
        private const float TofuSeatLift = 8, TofuLayerSpacing = 21;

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
        public bool CanCompleteBurger => CanUseInput() && stock != null && KitchenPattyInventory.CanStoreBurger && completion.CanComplete(layers.Count, AvailablePatties) && (tutorialPlan == null || TutorialRecipeReady);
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
            if (TryCompleteBurger() && tutorialPlan == null) LoadDraft();
        }
        private void OnBackClicked()
        {
            var overlay = GetComponentInParent<BurgerAssemblyOverlay>();
            if (overlay == null && !Application.CanStreamedLevelBeLoaded("Kitchen")) return;
            if (!CanUseInput(true)) return;
            GameAudio.Play(SoundCue.Cancel);
            // 화면 닫기는 저장된 조립을 보존한다. 취소 버튼은 마지막 레이어만 되돌린다.
            if (overlay != null) overlay.Close();
            else BurgerKitchenReturn.LoadKitchen();
        }
        private void RefreshFinishButton()
        {
            if (finishButton != null) finishButton.interactable = CanCompleteBurger;
            if (backButton != null) backButton.interactable = CanUseInput(true);
            if(undoButton!=null)undoButton.interactable=CanUndoIngredient;
            for(int i=0;i<draftButtons.Count;i++) {
                var t=draftButtons[i].GetComponentInChildren<Text>();
                t.text=(i==SelectedDraft?"● ":"")+"햄버거 "+(i+1);
                draftButtons[i].interactable=CanUseInput() && i!=SelectedDraft;
            }
        }

        /// <summary>
        /// 완성 버튼에서 호출한다. 예정된 방해가 남아 있으면 한 층을 도마에 올리고 false를 반환해 되돌릴 기회를 준다.
        /// 실제 재료를 인벤토리에 저장하고 사용한 패티 수만큼 한 번 차감한 뒤 완성을 확정한다.
        /// 조립 없음/인벤토리 가득 참/패티 부족/입력 차단/이미 확정/처리 중이면 false이며 추가 등록·차감하지 않는다. 화면은 별도로 차감하지 않는다.
        /// </summary>
        public bool TryCompleteBurger()
        {
            if (!CanCompleteBurger) { if(CanUseInput()) GameAudio.Play(SoundCue.Rejected); return false; }
            if (TryAddSabotageBeforeCompletion())
            {
                RefreshFinishButton();
                return false;
            }
            if (pendingBurger == null) pendingBurger = new BurgerRecipe(recipeLayers);
            bool completed = completion.TryCompleteWithCommit(layers.Count, AvailablePatties,
                amount => amount == pendingBurger.PattyCount && KitchenPattyInventory.TryStoreBurger(pendingBurger, stock.TryConsume));
            if(completed) {
                BurgerDraftWorkspace.Clear(SelectedDraft); GameAudio.Play(SoundCue.BurgerReady);
                CookAndRun.Feedback.GameFeedback.BurstWorld(MapPoint(new Vector2(836, 650)), CookAndRun.Feedback.GameFeedback.Gold);
                KitchenInventoryView.CelebrateNewestBurger();
            }
            else GameAudio.Play(SoundCue.Rejected);
            RefreshFinishButton();
            return completed;
        }

        /// <summary>포장 정보 표시 담당: 저장된 실제 재료 종류로 기존 조립 스프라이트를 읽는다. 없으면 null이며 재료/주문은 변경하지 않는다.</summary>
        public Sprite IngredientArtwork(BurgerIngredient ingredient)
        {
            if (ingredient == BurgerIngredient.BottomBun) return bottomBun;
            if (BurgerRecipe.IsSabotage(ingredient))
            {
                // 포장 화면은 조립 프리팹에서 직접 조회하므로 Awake 이전에도 에셋을 읽는다.
                if (sabotageSettings == null) sabotageSettings = Resources.Load<KitchenTraySabotageSettings>("Stage4Sabotage/Settings");
                switch (ingredient)
                {
                    case BurgerIngredient.SpiralJelly: return legacySabotageSprites[0];
                    case BurgerIngredient.StarCrisp: return legacySabotageSprites[1];
                    case BurgerIngredient.ToyCar: return sabotageSettings?.toyCar;
                    case BurgerIngredient.Kimchi: return sabotageSettings?.kimchi;
                    case BurgerIngredient.Doenjang: return sabotageSettings?.doenjang;
                    case BurgerIngredient.Tofu: return sabotageSettings?.tofu;
                    case BurgerIngredient.Seaweed: return sabotageSettings?.seaweed;
                }
            }
            int index=(int)ingredient;return index>=0 && index<ingredients.Length?ingredients[index]:null;
        }
        private void Awake()
        {
            initializedFrame = Time.frameCount;
            sabotageSettings = Resources.Load<KitchenTraySabotageSettings>("Stage4Sabotage/Settings");
            if (sabotageSettings != null && sabotageSettings.oddIngredients != null)
            {
                var atlas = sabotageSettings.oddIngredients;
                legacySabotageSprites[0] = Sprite.Create(atlas, new Rect(35, 453, 572, 290), Vector2.one * .5f);
                legacySabotageSprites[1] = Sprite.Create(atlas, new Rect(645, 453, 572, 317), Vector2.one * .5f);
            }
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
            var run=Stage1Run.Instance;
            if(run!=null&&run.IsTutorial&&run.Batch!=null&&run.Batch.OrderIds.Length>0)
            {
                var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
                if(order?.expected?.burgers!=null&&order.expected.burgers.Count>0)tutorialPlan=TutorialBurgerPlan.FromOrder(order.expected.burgers[0]);

            }
            BuildHighlight();
            RefreshHighlight();
        }

        private void Start()
        {
            if (background != null && background.sprite != null && finishButton != null)
            {
                float top = float.MaxValue;
                foreach (var outline in ContainerOutlines)
                    foreach (var point in outline) top = Mathf.Min(top, point.y);
                finishButton.GetComponentInParent<BurgerAssemblyHud>()?.BindIngredientEdge(
                    background.transform, MapPoint(new Vector2(SourceWidth * .5f, top)));
            }
            EnsureInventoryView();
            BuildDraftControls();
            BurgerDraftWorkspace.Select(0);
            LoadDraft();
        }
        private void EnsureInventoryView()
        {
            if (FindFirstObjectByType<KitchenInventoryView>() != null) return;
            var config = Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
            if (config == null) return;
            var inventory = FindFirstObjectByType<KitchenPattyInventory>();
            if (inventory == null) {
                var storage = new GameObject("AssemblyInventory");
                storage.transform.SetParent(transform, false);
                inventory = storage.AddComponent<KitchenPattyInventory>();
            }
            var view = new GameObject("InventoryHUD", typeof(RectTransform));
            view.transform.SetParent(transform, false);
            view.AddComponent<KitchenInventoryView>().Initialize(inventory, config);
            view.GetComponent<Canvas>().sortingOrder = 210;
        }
        /// <summary>슬롯 버튼이 0~2 번호로 호출. 다른 버거의 재료/완성품을 변경하지 않는다.</summary>
        public bool SelectDraft(int index)
        {
            if(!CanUseInput() || (tutorialPlan != null && index != 0) || !BurgerDraftWorkspace.Select(index))return false;
            LoadDraft();if(index<draftButtons.Count)CookAndRun.Feedback.GameFeedback.Pulse((RectTransform)draftButtons[index].transform);return true;
        }
        void LoadDraft()
        {
            var saved=new List<BurgerIngredient>(BurgerDraftWorkspace.Read(SelectedDraft));
            foreach(var item in layers) { if(item!=null){item.gameObject.SetActive(false);Destroy(item.gameObject);} }
            layers.Clear();recipeLayers.Clear();accumulatedHeight=0;
            completion=new BurgerCompletionState();pendingBurger=null;
            foreach (var item in saved)
            {
                var sprite = IngredientArtwork(item);
                if (sprite == null) continue;
                if (item == BurgerIngredient.Patty) completion.TryAddPatty(int.MaxValue);
                AppendLayer(item, sprite);
            }
            selectedIngredientIndex = saved.Count == 0 || saved[saved.Count - 1] == BurgerIngredient.BottomBun ? 9 : Mathf.Clamp((int)saved[saved.Count - 1], 0, 9);RefreshHighlight();RefreshFinishButton();
        }
        /// <summary>취소 버튼/Backspace에서 호출. 마지막 이미지·구성·예약 패티를 함께 제거하며 실제 재고는 변경하지 않는다. 입력 차단/빈 슬롯은 false다.</summary>
        public bool TryUndoLastIngredient()
        {
            if(!CanUndoIngredient)return false;
            var selection = selectedIngredientIndex;
            if (NeedsOnionUndo) BurgerDraftWorkspace.PracticedOnionUndo = true;
            recipeLayers.RemoveAt(recipeLayers.Count - 1);
            BurgerDraftWorkspace.Save(SelectedDraft, recipeLayers);
            LoadDraft();
            selectedIngredientIndex = selection;
            RefreshHighlight();
            GameAudio.Play(SoundCue.Cancel);
            return true;
        }

        void BuildDraftControls()
        {
            if(finishButton==null || tutorialPlan!=null)return; // 튜토리얼은 한 주문만 연습한다. 본편의 3슬롯 탭은 유지한다.
            var canvas=finishButton.GetComponentInParent<Canvas>();
            var bar=new GameObject("BurgerDraftControls",typeof(RectTransform));bar.transform.SetParent(canvas.transform,false);
            var rect=(RectTransform)bar.transform;rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);
            draftControls=rect;
            rect.anchoredPosition=new Vector2(0,-88);rect.sizeDelta=new Vector2(-40,48);
            var layout=bar.AddComponent<HorizontalLayoutGroup>();layout.spacing=10;layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandWidth=true;
            for(int i=0;i<3;i++) {
                int index=i;var b=CookAndRun.Delivery.DeliveryReadableStyle.CreateButton(bar.transform,"BurgerSlot"+i,"");
                b.onClick.AddListener(()=>SelectDraft(index));draftButtons.Add(b);
            }
            undoButton=CookAndRun.Delivery.DeliveryReadableStyle.CreateButton(bar.transform,"UndoIngredient","재료 되돌리기");
            undoButton.onClick.AddListener(()=>TryUndoLastIngredient());
            if (Stage1Run.Instance?.IsStudio == true)
            {
                foreach (var border in bar.GetComponentsInChildren<DeliveryPixelButton>()) border.FitBorderToHeight();
                foreach (var label in bar.GetComponentsInChildren<Text>())
                {
                    label.rectTransform.offsetMin = new Vector2(4, 1);
                    label.rectTransform.offsetMax = new Vector2(-4, -1);
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 9;
                    label.resizeTextMaxSize = label.fontSize;
                }
            }
        }

        RectTransform draftControls;
        /// <summary>튜토리얼 배치 담당이 읽는 기존 햄버거 탭의 실제 영역. 생성 전 null이며 조립 상태를 바꾸지 않는다.</summary>
        public RectTransform DraftControls => draftControls;

        private bool CanUseInput(bool allowTutorialExit = false)
        {
            if (!isActiveAndEnabled || Stage1HUD.ReadingChefDialogue || (completion.IsLocked && !(allowTutorialExit && TutorialExitReady)) ||
                Time.timeScale <= 0 || (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)) return false;
            var flow = GameFlowController.Instance;
            if (flow != null && (flow.IsLoading || (flow.HasRun && !flow.CanAcceptActions))) return false;
            // 주문서는 참고용이다. 실제 상세 모달만 제작 입력을 막고 주문서 위 클릭은 UI 레이캐스트로 거른다.
            if (FindFirstObjectByType<BurgerDetailsPanel>() != null) return false;
            if (ruleWindows != null)
                foreach (var window in ruleWindows) if (window != null && window.IsOpen) return false;
            return true;
        }

        private void Update()
        {
            RefreshFinishButton();
            if(tutorialPlan!=null)RefreshHighlight();
            if (Time.frameCount <= initializedFrame || !CanUseInput()) return;
            var keyboard = Keyboard.current;
            if (keyboard != null) {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) { SelectDraft(0); return; }
                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) { SelectDraft(1); return; }
                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) { SelectDraft(2); return; }
                if (keyboard.backspaceKey.wasPressedThisFrame) { TryUndoLastIngredient(); return; }
                if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) SelectIngredient(-1);
                if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) SelectIngredient(1);
                if (keyboard.fKey.wasPressedThisFrame) {
                    HandleAssemblyInteraction();
                    return;
                }
            }
            bool placeFromMouse = Input.GetMouseButtonDown(0) && HandleMouseClick();
            if (placeFromMouse && tutorialPlan == null) TryPlaceSelectedIngredient();
        }

        private void HandleAssemblyInteraction()
        {
            // F는 항상 재료 추가다. 윗번이 중간에 들어갈 수 있으므로 저장은 완성 버튼에서만 요청한다.
            TryPlaceSelectedIngredient();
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
            if (!CanUseInput() || ingredients.Length == 0 || direction == 0) return;
            selectedIngredientIndex = (selectedIngredientIndex + direction + ingredients.Length) % ingredients.Length;
            GameAudio.Play(SoundCue.Click);
            RefreshHighlight();
        }

        /// <summary>F/통·트레이 왼쪽 클릭 입력 담당이 호출. 선택한 재료를 추가하며, 첫 레이어로 번을 선택하면 밑번, 이후 번은 윗번을 사용한다. 패티는 트레이 수량까지만 사용 예정으로 집계하며 실제 차감은 완성 시에만 한다. 실패는 false다.</summary>
        public bool TryPlaceSelectedIngredient()
        {
            if (!CanUseInput() || background == null || background.sprite == null || layerRoot == null) return false;
            if(tutorialPlan!=null && (NextTutorialIngredientIndex<0 || selectedIngredientIndex!=NextTutorialIngredientIndex))
            {
                tutorialFeedback = NeedsOnionUndo ? "Backspace 키로 방금 올린 양파를 빼세요." :
                    NextTutorialLayer is BurgerIngredient next ? TutorialBurgerPlan.IngredientObjectName(next) + " 선택한 뒤 F 키를 누르세요." :
                    "재료는 다 올렸어요. 햄버거 완성하기 버튼을 눌러 주세요.";
                feedbackUntil = Time.unscaledTime + 1.5f;
                GameAudio.Play(SoundCue.Rejected);
                return false;
            }
            bool addingBottomBun = layers.Count == 0 && selectedIngredientIndex == ingredients.Length - 1;
            Sprite sprite = addingBottomBun ? bottomBun : ingredients[selectedIngredientIndex];
            if (sprite == null) return false;
            var ingredient = addingBottomBun ? BurgerIngredient.BottomBun : (BurgerIngredient)selectedIngredientIndex;
            if (ingredient == BurgerIngredient.Patty && (stock == null || !completion.CanAddPatty(AvailablePatties)))
            {
                GameAudio.Play(SoundCue.Rejected);
                return false;
            }
            var replacement = ResolvePlacedIngredient(ingredient);
            if (replacement != ingredient)
            {
                sprite = IngredientArtwork(replacement);
                ingredient = replacement;
            }
            if (ingredient == BurgerIngredient.Patty && !completion.TryAddPatty(AvailablePatties)) return false;
            var renderer = AppendLayer(ingredient, sprite);
            BurgerDraftWorkspace.RecordPlacement(SelectedDraft, ingredient);
            BurgerDraftWorkspace.Save(SelectedDraft, recipeLayers);
            if (BurgerRecipe.IsSabotage(ingredient))
                CookAndRun.Feedback.GameFeedback.BurstWorld(renderer.bounds.center, new Color(.86f, .45f, 1));
            Vector2 center = Vector2.zero;
            foreach (var point in ContainerOutlines[selectedIngredientIndex]) center += point;
            center /= ContainerOutlines[selectedIngredientIndex].Length;
            renderer.gameObject.AddComponent<IngredientLandingFeedback>().Begin(MapPoint(center), selectedIngredientIndex);
            var path = highlightPaths[selectedIngredientIndex];
            var world = new Vector3[path.Length];
            for (int i = 0; i < path.Length; i++) world[i] = highlightRoot.TransformPoint(path[i]);
            CookAndRun.Feedback.GameFeedback.OutlineWorld(world, renderer);
            RefreshFinishButton();
            feedbackUntil = 0;
            RefreshHighlight();
            return true;
        }

        private static bool IsRegularSauce(BurgerIngredient ingredient) =>
            ingredient == BurgerIngredient.Ketchup || ingredient == BurgerIngredient.Mustard || ingredient == BurgerIngredient.Mayonnaise;

        private bool SabotageEnabled => tutorialPlan == null && GameplayLoadingBridge.HasBusinessRun &&
            sabotageSettings != null && sabotageSettings.AffectsBurger(GameplayLoadingBridge.CurrentChapterNumber);

        private BurgerIngredient ResolvePlacedIngredient(BurgerIngredient selected)
        {
            if (!SabotageEnabled) return selected;
            int slot = SelectedDraft;
            if (BurgerDraftWorkspace.NeedsSabotagePlan(slot))
            {
                int count = Random.Range(1, 3);
                int latest = Mathf.Clamp(sabotageSettings.latestIngredientInsertion, count, 12);
                int first = Random.Range(1, latest + 1);
                int second = 0;
                if (count == 2)
                {
                    second = Random.Range(1, latest);
                    if (second >= first) second++;
                    if (second < first) (first, second) = (second, first);
                }
                BurgerDraftWorkspace.PlanSabotage(slot, first, second);
            }
            if (!BurgerDraftWorkspace.ShouldReplaceIngredient(slot)) return selected;

            var replacement = BurgerDraftWorkspace.NextOddIngredient;
            return IngredientArtwork(replacement) != null ? replacement : selected;
        }

        private bool TryAddSabotageBeforeCompletion()
        {
            if (!SabotageEnabled || !BurgerDraftWorkspace.HasPendingSabotage(SelectedDraft)) return false;
            var ingredient = BurgerDraftWorkspace.NextOddIngredient;
            var sprite = IngredientArtwork(ingredient);
            if (sprite == null) return false;

            SpriteRenderer renderer;
            int topLayer = recipeLayers.Count - 1;
            if (recipeLayers[topLayer] == BurgerIngredient.TopBun)
            {
                recipeLayers.Insert(topLayer, ingredient);
                BurgerDraftWorkspace.Save(SelectedDraft, recipeLayers);
                LoadDraft();
                renderer = layers[topLayer];
            }
            else
            {
                renderer = AppendLayer(ingredient, sprite);
                BurgerDraftWorkspace.Save(SelectedDraft, recipeLayers);
            }
            BurgerDraftWorkspace.RecordPlacement(SelectedDraft, ingredient);
            CookAndRun.Feedback.GameFeedback.BurstWorld(renderer.bounds.center, new Color(.86f, .45f, 1));
            return true;
        }

        private SpriteRenderer AppendLayer(BurgerIngredient ingredient, Sprite sprite)
        {
            var renderer = new GameObject("Layer" + layers.Count + "_" + sprite.name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(layerRoot, false);
            renderer.sprite = sprite;
            renderer.sortingLayerID = background.sortingLayerID;
            renderer.sortingOrder = 10 + layers.Count;
            float displayWidth = ingredient switch
            {
                BurgerIngredient.ToyCar => BunWidth * .82f,
                BurgerIngredient.Kimchi => BunWidth * .86f,
                BurgerIngredient.Doenjang => 225,
                BurgerIngredient.Tofu => BunWidth * .84f,
                BurgerIngredient.Seaweed => BunWidth * .86f,
                _ => BurgerRecipe.IsSabotage(ingredient) ? 225 : BunWidth
            };
            float worldWidth = background.bounds.size.x * displayWidth / SourceWidth;
            float scale = worldWidth / sprite.bounds.size.x;
            renderer.transform.localScale = Vector3.one * scale;
            if (recipeLayers.Count > 0)
            {
                // 바로 아래 재료의 두께에 맞춰 간격을 적용한다. 단위는 배경 원본 이미지의 픽셀이다.
                BurgerIngredient below = recipeLayers[recipeLayers.Count - 1];
                bool thinLayer = below is BurgerIngredient.Olives or BurgerIngredient.Doenjang or BurgerIngredient.Seaweed || IsRegularSauce(below);
                accumulatedHeight += thinLayer ? ThinLayerSpacing :
                    below == BurgerIngredient.Onion ? OnionLayerSpacing :
                    below == BurgerIngredient.Cheese ? CheeseLayerSpacing :
                    below == BurgerIngredient.Tofu ? TofuLayerSpacing : DefaultLayerSpacing;
                // 두부의 앞면이 아래층을 너무 가리지 않도록 층의 기준 높이도 함께 올린다.
                if (ingredient == BurgerIngredient.Tofu && below != BurgerIngredient.Tofu)
                    accumulatedHeight += TofuSeatLift;
            }
            float pixelHeight = sprite.bounds.size.y / sprite.bounds.size.x * displayWidth;
            renderer.transform.position = MapPoint(new Vector2(836, 785 - accumulatedHeight - pixelHeight / 2)) -
                Vector3.Scale(sprite.bounds.center, renderer.transform.localScale);
            int ingredientIndex = (int)ingredient;
            if (bottomBun != null && (ingredient == BurgerIngredient.Olives || IsRegularSauce(ingredient) || ingredient == BurgerIngredient.Doenjang))
            {
                // 올리브·소스의 보이는 중심을 번 표면 안쪽에 맞춘다. 기존 층 높이와 이미지 배율은 그대로 사용한다.
                Vector3 visibleCenter = sprite.bounds.center;
                if (ingredient != BurgerIngredient.Doenjang)
                {
                    Vector2 center = OverlayVisibleCenters[ingredientIndex - 5];
                    visibleCenter = new Vector3(center.x * sprite.rect.width - sprite.pivot.x,
                        center.y * sprite.rect.height - sprite.pivot.y, 0) / sprite.pixelsPerUnit;
                }
                float surfaceCenterHeight = bottomBun.bounds.size.y / bottomBun.bounds.size.x * 140;
                // 얇고 넓은 소스는 타원형 표면의 중앙 쪽으로 15픽셀 보정한다.
                if (ingredientIndex >= 6) surfaceCenterHeight -= 15;
                renderer.transform.position = MapPoint(new Vector2(836, 785 - accumulatedHeight - surfaceCenterHeight)) -
                    Vector3.Scale(visibleCenter, renderer.transform.localScale);
            }
            layers.Add(renderer);
            recipeLayers.Add(ingredient);
            pendingBurger = null;
            return renderer;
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
                for (int p = 0; p < path.Count; p++) highlightPaths[i][p] = highlightRoot.InverseTransformPoint(MapPoint(path[p]));
            }
            float[] widths = { 12, 6, 2.5f };
            Color[] colors = { new Color(1, 0.75f, 0, 0.16f), new Color(1, 0.84f, 0.05f, 0.45f), new Color(1, 0.95f, 0.28f, 1) };
            for (int i = 0; i < widths.Length; i++)
            {
                var line = new GameObject("Glow" + i).AddComponent<LineRenderer>();
                line.transform.SetParent(highlightRoot, false);
                line.sharedMaterial = highlightMaterial;
                line.useWorldSpace = false;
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
            int index = TutorialNeedsOrderReview || TutorialRecipeReady || NeedsOnionUndo ? -1 : selectedIngredientIndex;
            if(highlightRoot!=null)highlightRoot.gameObject.SetActive(index>=0);
            if(index<0)return;
            Vector3[] path = highlightPaths[index];
            foreach (var line in highlights) { line.positionCount = path.Length; line.SetPositions(path); }
        }

        private void OnDestroy()
        {
            if (highlightMaterial != null) Destroy(highlightMaterial);
            foreach (var sprite in legacySabotageSprites) if (sprite != null) Destroy(sprite);
            if (runtimeOlives != null) Destroy(runtimeOlives);
        }
    }
}
