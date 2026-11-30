using System;
using CookAndRun.Audio;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CookAndRun.Progression;
using Flow=CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Delivery
{
    /// <summary>편집 시점에 저장한 공통 HUD. UI는 상태를 읽고 Run/Flow에 요청만 한다.</summary>
    public sealed class Stage1HUD : MonoBehaviour
    {
        /// <summary>첫 주방 오프닝 프론트가 씬 진입 때 true, 주문서 확인·화면 종료 때 false로 지정한다.
        /// HUD는 표시만 숨기며 주문·시간·재화를 변경하지 않는다.</summary>
        public static bool OpeningOrderPending { get; set; }
        /// <summary>오프닝 담당이 첫 주문 알림 연출을 마친 뒤 true로 설정한다. 이때 왼쪽 위 주문 버튼만 표시한다.</summary>
        public static bool OpeningOrderReady { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOpeningOrderPending() { OpeningOrderPending = false; OpeningOrderReady = false; }
        public Text status,ordersText,resultText,modeLabel,targetValue,revenueValue,completedValue;
        public Button travel,clear,orders,retry,resume,menu,ordersClose;
        public Text travelLabel;
        public GameObject ordersPanel,resultPanel,pausePanel;
        public GameObject navigation;
        public Image resultImage;
        public Sprite passed,failed;
        [SerializeField] RectTransform statusGroup;
        [SerializeField] Image timerPanel, moneyPanel, stagePanel;
        [SerializeField] Text walletValue, stageSummary;
        Flow displayFlow;
        bool HasCounterPanels => statusGroup != null && timerPanel != null && moneyPanel != null && walletValue != null && stageSummary != null;
        /// <summary>조립 화면 표시 담당이 읽는 공용 헤더와 스테이지 이미지 연결 여부.</summary>
        public RectTransform HeaderRect => UseCounterPanels ? statusGroup : timerRoot;
        public bool HasStagePanel => stagePanel != null;
        // 4번 주방과 조립은 3번의 중앙 타이머와 주문 창을 공유한다.
        bool UsesStage4CookingLayout => run != null && run.StageNumber == 4 &&
            (SceneManager.GetActiveScene().name == "Kitchen" || AssemblyOpen);
        internal bool UsesParkDeliveryLayout => run?.StageNumber == 4 && SceneManager.GetActiveScene().name == "Stage4_Delivery";
        bool UseCounterPanels => HasCounterPanels && run != null && !run.IsTutorial && !run.IsSchool &&
            Flow.Instance != null && Flow.Instance.Session.ChapterNumber > 1 && run.StageNumber != 3 && !UsesStage4CookingLayout && !UsesParkDeliveryLayout;
        bool AssemblyOpen => CookAndRun.Cooking.BurgerAssemblyHud.Active != null || SceneManager.GetActiveScene().name=="Making_Burger";
        Stage1Run run;
        float residentialOrderFit=1;
        string fittedDestination;
        Vector2 fittedLayoutSize;
        int introductionAttempt = -1;
        float introductionAge;
        const float Stage3TitleSeconds=3;
        Canvas titleOnlyCanvas;
        RectTransform titleOnlyBanner;
        RectTransform titleOnlyFrame;
        readonly System.Collections.Generic.Dictionary<Canvas,bool> titleHiddenCanvases=new System.Collections.Generic.Dictionary<Canvas,bool>();
        /// <summary>프론트/검증 읽기: 현재 3번 스테이지 이름 배너의 표시 상태. 시간이나 진행 상태는 변경하지 않는다.</summary>
        public bool Stage3IntroductionVisible => run != null && run.StageNumber == 3 &&
            introductionAttempt == run.AttemptToken && introductionAge < Stage3TitleSeconds &&
            SceneManager.GetActiveScene().name == "Kitchen" && !AssemblyOpen;
        Stage1OrderBoard orderBoard;
        /// <summary>3번 시작 안내 담당이 자기 입력/시계 잠금을 유지한 채 호출한다. 이름 전용 배너를 3초(실시간) 표시하고 다른 Canvas를 숨긴다.
        /// 반환 뒤 다음 규칙 안내로 진행한다. 취소/다른 회차에는 배너를 정리하며 A의 시간/재화를 직접 변경하지 않는다.</summary>
        public System.Collections.IEnumerator PresentStage3Introduction()
        {
            yield return PresentStageIntroduction(3, "경쟁사의 견제");
        }
        /// <summary>5번 프론트 시작 담당이 잠금 유지 중 호출. 기존 3초 제목 배너를 재사용한다. 시간/주문 변경 없음.</summary>
        public System.Collections.IEnumerator PresentStage5Introduction()
        {
            yield return PresentStageIntroduction(5, "경쟁사와 승부");
        }
        System.Collections.IEnumerator PresentStageIntroduction(int stage, string title)
        {
            if(run==null || run.StageNumber!=stage || !HasStagePanel)yield break;
            int attempt=run.AttemptToken;
            introductionAttempt=attempt;
            introductionAge=0;
            CloseOrders();
            BuildTitleOnlyCanvas(stage, title);
            try {
                while(run!=null && !run.Ended && run.AttemptToken==attempt && introductionAge<Stage3TitleSeconds) {
                    HideOtherTitleCanvases();
                    LayoutTitleOnly();
                    RefreshVisibility();
                    RefreshResponsiveLayout();
                    yield return null;
                    if (!GameplayLoadingBridge.IsSystemMenuOpen) introductionAge+=Time.unscaledDeltaTime;
                }
            } finally {
                if(introductionAttempt==attempt)introductionAge=Stage3TitleSeconds;
                RestoreTitleCanvases();
                RefreshVisibility();
                RefreshResponsiveLayout();
            }
        }
        void BuildTitleOnlyCanvas(int stage, string title)
        {
            var host=new GameObject("Stage3TitleCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            titleOnlyCanvas=host.GetComponent<Canvas>();
            titleOnlyCanvas.renderMode=RenderMode.ScreenSpaceOverlay;titleOnlyCanvas.sortingOrder=280;titleOnlyCanvas.pixelPerfect=true;
            var scaler=host.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            titleOnlyBanner=new GameObject("Stage3TitleBanner",typeof(RectTransform)).GetComponent<RectTransform>();
            titleOnlyBanner.SetParent(host.transform,false);
            titleOnlyFrame=TitleDecoration("TitleFrame",Vector2.one*.5f,Vector2.zero,Vector2.zero,Color.white);
            var frame=titleOnlyFrame.GetComponent<Image>();frame.sprite=stagePanel.sprite;frame.preserveAspect=false;
            TitleText("StageNumber","STAGE " + stage,27,new Vector2(0,22),new Color(.69f,.13f,.07f));
            TitleText("StageName",title,32,new Vector2(0,-17),new Color(.19f,.10f,.05f));
            for(int side=0;side<2;side++) {
                float sign=side==0?-1:1;
                var diamond=TitleDecoration("Diamond"+side,new Vector2(.5f+sign*.425f,.5f),Vector2.zero,new Vector2(13,13),new Color(.48f,.27f,.07f));
                diamond.localRotation=Quaternion.Euler(0,0,45);
                var fill=TitleDecoration("DiamondGold",Vector2.one*.5f,Vector2.zero,new Vector2(9,9),new Color(1,.70f,.14f));
                fill.SetParent(diamond,false);
                TitleDecoration("StageLine"+side,Vector2.one*.5f,new Vector2(sign*148,22),new Vector2(74,3),new Color(.75f,.61f,.41f));
            }
            LayoutTitleOnly();
        }
        void TitleText(string name,string value,int font,Vector2 position,Color color)
        {
            var rect=new GameObject(name,typeof(RectTransform),typeof(Text)).GetComponent<RectTransform>();
            rect.SetParent(titleOnlyBanner,false);rect.anchoredPosition=position;rect.sizeDelta=new Vector2(380,42);
            var label=rect.GetComponent<Text>();DeliveryReadableStyle.TextStyle(label,font,true);
            label.text=value;label.color=color;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
        }
        RectTransform TitleDecoration(string name,Vector2 anchor,Vector2 position,Vector2 size,Color color)
        {
            var rect=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(titleOnlyBanner,false);rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=position;rect.sizeDelta=size;
            var image=rect.GetComponent<Image>();image.color=color;image.raycastTarget=false;return rect;
        }
        void LayoutTitleOnly()
        {
            if(titleOnlyBanner==null || titleOnlyCanvas==null)return;
            float width=Mathf.Min(560,((RectTransform)titleOnlyCanvas.transform).rect.width-32);
            titleOnlyBanner.anchorMin=titleOnlyBanner.anchorMax=titleOnlyBanner.pivot=new Vector2(.5f,1);
            titleOnlyBanner.anchoredPosition=new Vector2(0,-24);titleOnlyBanner.sizeDelta=new Vector2(width,width*124/560);
            // StageInfo_UI 원본의 위아래 투명 여백을 보정해 두 줄 제목이 프레임 안에 놓이게 한다.
            titleOnlyFrame.sizeDelta=new Vector2(width,titleOnlyBanner.sizeDelta.y*1.85f);
        }
        void HideOtherTitleCanvases()
        {
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
                if(canvas==titleOnlyCanvas)continue;
                if(!titleHiddenCanvases.ContainsKey(canvas))titleHiddenCanvases.Add(canvas,canvas.enabled);
                canvas.enabled=false;
            }
        }
        void RestoreTitleCanvases()
        {
            foreach(var entry in titleHiddenCanvases)if(entry.Key!=null)entry.Key.enabled=entry.Value;
            titleHiddenCanvases.Clear();
            if(titleOnlyCanvas!=null){titleOnlyCanvas.gameObject.SetActive(false);Destroy(titleOnlyCanvas.gameObject);}
            titleOnlyCanvas=null;titleOnlyBanner=null;titleOnlyFrame=null;
        }
        bool automaticDestinationView;
        bool destinationOrdersCollapsed, ordersBeforeDestination;
        string previousDestination;
        Stage1DeliveryController delivery;
        RectTransform timerRoot;
        /// <summary>표시 배치 담당이 매 프레임 읽는 기존 타이머 영역(Canvas 단위). 초기화 전 null이며 시간 변경 요청이 아니다.</summary>
        public RectTransform TimerRect => UseCounterPanels ? timerPanel.rectTransform : timerRoot;
        Image[] timerDigits;
        int shownSeconds=-1;
        RectTransform kitchenInventory, burgerFinish;
        bool orderArrivalVisible;
        Stage1Batch announcedBatch;
        int announcedBatchNumber=-1;
        bool unreadOrders;
        float arrivalAge;
        readonly Vector3[] reservedCorners=new Vector3[4];
        void OnEnable() {BindDisplayFlow();RefreshVisibility();}
        void RefreshVisibility()
        {
            var canvas=GetComponent<Canvas>();
            var flow=Flow.Instance;
            string scene=SceneManager.GetActiveScene().name;
            // 초기화 전과 시작 중간 씬에서는 HUD를 숨긴다. 오프닝 중에는 기존 로딩 잠금을 따른다.
            if(canvas!=null)canvas.enabled=run!=null && run.Batch!=null && flow!=null &&
                titleOnlyCanvas==null && !flow.IsSwitchingScene && !flow.IsStage1OpeningPending && !flow.IsStage3OpeningPending && !flow.IsStage2OpeningPending && !flow.IsEndingPending && flow.Session.LoadingDepth==0 && scene!="MainPlay" && scene!="Stage1_Start" && scene!="Stage2_Start" && scene!="Stage5_Start";
        }
        void LateUpdate() {
            SyncDestinationOrders();
            RefreshResponsiveLayout();
            // 작은 타이머 UI(0/1번)에는 재화 칸이 없다. 숨긴 칸을 따라가는 정산 금액 효과도 생략한다.
            CookAndRun.Feedback.SessionFeedback.Bind(TimerRect, UseCounterPanels && !(run != null && run.IsStudio && delivery != null && delivery.IsModalOpen) ? moneyPanel.rectTransform : null,
                resultImage!=null?resultImage.rectTransform:null);
        }
        void SyncDestinationOrders()
        {
            if(run==null || run.Batch==null || orderBoard==null || Flow.Instance==null)return;
            bool apartment=SceneManager.GetActiveScene().name==run.DeliveryScene || SceneManager.GetActiveScene().name.StartsWith("Stage1_Delivery");
            if(delivery==null)delivery=UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();
            var tutorial=run.IsTutorial?UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>():null;
            string id=delivery!=null?delivery.ActiveDestinationId:
                tutorial!=null && (tutorial.InteractionStage==1 || tutorial.InteractionStage==2 || tutorial.InteractionStage==4)?tutorial.data.order.destinationId:null;
            // 공원에서는 방문한 NPC에 상관없이 플레이어가 고른 주문을 펼친다.
            if (id != null && delivery != null && delivery.UsesParkInteraction)
                id = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]).destinationId;
            bool previous=automaticDestinationView;automaticDestinationView=apartment && id!=null;
            if(automaticDestinationView && (!previous || previousDestination!=id)) {
                if(!previous)ordersBeforeDestination=ordersPanel.activeSelf;
                destinationOrdersCollapsed=false;
            }
            previousDestination=id;
            bool exists=orderBoard.SetDestinationMode(automaticDestinationView,id);
            ordersClose.gameObject.SetActive(!automaticDestinationView);
            var residential=DeliveryUiLayout.ResidentialFirstPerson;
            bool residentSpeaking=residential!=null && residential.Phase==DeliveryPresentationPhase.Reacting;
            // 튜토리얼도 내부 스테이지 번호는 1이다. 아파트 컨트롤러 조건을 적용하면
            // 튜토리얼 주문 카드가 매 프레임 닫혀 요청 확인 기록까지 누락된다.
            bool showRequests=!run.IsTutorial && run.StageNumber==1?delivery!=null && delivery.ShowCurrentOrderRequests:!residentSpeaking;
            if(automaticDestinationView || previous)ordersPanel.SetActive((automaticDestinationView?exists && showRequests && !destinationOrdersCollapsed:ordersBeforeDestination) && Flow.Instance.Session.State==SessionState.Playing && !Flow.Instance.Session.IsPaused);
            if(ordersPanel.activeSelf)orderBoard.Refresh();
        }
        /// <summary>화면 표시 담당: 해상도/Free Aspect 변경 시 상단·하단 여백과 모달 배율만 갱신한다.
        /// Canvas 루트나 주인공/맵 Scale은 변경하지 않는다. 시간·돈·주문 상태에는 영향이 없다.</summary>
        public void RefreshResponsiveLayout()
        {
            LayoutTitleOnly();
            var root=(RectTransform)transform;
            float width=root.rect.width,height=root.rect.height;
            if(width<1 || height<1)return;
            var top=HasCounterPanels?statusGroup:(RectTransform)status.transform.parent;
            string scene=SceneManager.GetActiveScene().name;
            bool kitchen=GameplayLoadingBridge.IsKitchenScene(scene);
            bool parkDelivery=UsesParkDeliveryLayout;
            bool assembly=AssemblyOpen;
            bool stage4OrderBesideTools = UsesStage4CookingLayout && assembly && ordersPanel.activeInHierarchy;
            top.anchorMin=new Vector2(0,1);top.anchorMax=new Vector2(1,1);top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);top.sizeDelta=new Vector2(-32,84);
            bool introduction = Stage3IntroductionVisible;
            top.gameObject.SetActive(UseCounterPanels || introduction);
            if (run != null && run.StageNumber == 3 && HasCounterPanels)
            {
                var background = top.GetComponent<Image>();
                if (background != null) background.enabled = false;
                timerPanel.gameObject.SetActive(false);
                moneyPanel.gameObject.SetActive(false);
                if (stagePanel != null) stagePanel.gameObject.SetActive(introduction);
                if (introduction) LayoutStage3Introduction(width);
            }
            if(timerRoot!=null) {
                timerRoot.anchorMin=timerRoot.anchorMax=timerRoot.pivot=new Vector2(.5f,1);
                timerRoot.anchoredPosition=new Vector2(0,introduction ? -190 : -12);
                if (run != null && run.StageNumber == 4) timerRoot.localScale = Vector3.one;
            }
            if(UseCounterPanels)LayoutCounterPanels(top);
            var requestRect=(RectTransform)orders.transform;
            bool compact=run!=null;
            requestRect.anchorMin=requestRect.anchorMax=requestRect.pivot=new Vector2(compact?0:1,1);
            float requestWidth=compact?Mathf.Min(164,width*.26f):Mathf.Min(300,width*.42f);
            float requestHeight=requestWidth*204f/810f;
            float requestTop=compact?(width<620?88f:12f):width<900?88f:12f;
            requestRect.anchoredPosition=new Vector2(compact?16:-16,-requestTop);
            requestRect.sizeDelta=new Vector2(requestWidth,requestHeight);
            // 새 주문은 버튼만 짧게 강조한다. 버튼 아래에 별도 안내 칸을 만들지 않는다.
            bool arrivalVisible=orderArrivalVisible && !assembly;
            requestRect.localScale=Vector3.one*(arrivalVisible && arrivalAge<2 ? 1+.025f*Mathf.Sin(arrivalAge*Mathf.PI*4) : 1);
            if(assembly && !HasCounterPanels) {
                if(burgerFinish==null)burgerFinish=GameObject.Find("Finish_Making_Burger_UI")?.transform as RectTransform;
                float available=width*.5f;
                if(burgerFinish!=null)available=Mathf.Min(available,InHudSpace(burgerFinish,root).xMin+width*.5f-32);
                top.anchorMin=top.anchorMax=top.pivot=new Vector2(0,1);
                top.anchoredPosition=new Vector2(16,-12);top.sizeDelta=new Vector2(Mathf.Max(120,available),48);
                if(!HasCounterPanels)TopText(status,6,34,24);
            }
            if(navigation!=null) {
                var nav=(RectTransform)navigation.transform;
                nav.anchorMin=Vector2.zero;nav.anchorMax=new Vector2(1,0);nav.pivot=new Vector2(.5f,0);
                float bottom=12;
                if(kitchen || assembly) {
                    if(kitchenInventory==null)kitchenInventory=GameObject.Find("CookInven")?.transform as RectTransform;
                    // 별도 Canvas 배율도 고려해 실제 보관함 윗변보다 위에 배치한다. 요리 UI 자체는 이동하지 않는다.
                    if(kitchenInventory!=null)bottom=Mathf.Max(bottom,InHudSpace(kitchenInventory,root).yMax+height*.5f+12);
                }
                nav.anchoredPosition=new Vector2(0,bottom);nav.sizeDelta=new Vector2(0,56);
                var buttons=assembly?Array.Empty<Button>():run!=null && run.IsTutorial?new[]{travel}:new[]{travel};
                float buttonWidth=Mathf.Min(260,(width-56)/3);
                for(int i=0;i<buttons.Length;i++) {
                    var rect=(RectTransform)buttons[i].transform;
                    rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                    float x=assembly?-nav.rect.width*.5f+16+buttonWidth*.5f:(i-(buttons.Length-1)*.5f)*(buttonWidth+12);
                    rect.anchoredPosition=new Vector2(x,0);rect.sizeDelta=new Vector2(buttonWidth,52);
                }
            }
            var orderRect=(RectTransform)ordersPanel.transform;
            // 튜토리얼/아파트의 주방과 조립에서 같은 상단 배치. 학교/Stage3의 모드는 유지한다.
            if(orderBoard!=null)orderBoard.SetAssemblyMode(assembly || kitchen && run!=null && (run.IsTutorial || run.IsStudio || run.StageNumber==1));
            orderRect.anchorMin=orderRect.anchorMax=orderRect.pivot=new Vector2(compact?0:1,1);
            float panelTop=requestTop+requestHeight+8;
            if(DeliveryUiLayout.ResidentialFirstPerson!=null || (parkDelivery && automaticDestinationView))panelTop=16;
            if(compact && DeliveryUiLayout.Visible(timerRoot))
                panelTop=Mathf.Max(panelTop,root.rect.yMax-InHudSpace(timerRoot,root).yMin+8);
            if(run!=null && run.IsStudio && UseCounterPanels)
                panelTop=Mathf.Max(panelTop,root.rect.yMax-InHudSpace(top,root).yMin+8);
            if(run!=null && (run.IsTutorial || run.IsSchool || run.IsStudio || run.StageNumber==1)) {
            bool tutorialKitchenOrder = run.IsTutorial && (kitchen || assembly) && orderBoard != null;
            bool schoolAssembly=assembly && run!=null;
            if(schoolAssembly && !tutorialKitchenOrder && CookAndRun.Cooking.BurgerAssemblyHud.Active!=null)
                panelTop=Mathf.Max(panelTop,root.rect.yMax-InHudSpace(CookAndRun.Cooking.BurgerAssemblyHud.Active.ToolbarBottom,root).yMin+8);
            orderRect.anchoredPosition=new Vector2(compact?16:-16,-panelTop);
            bool studioAssembly = assembly && run.IsStudio && orderBoard != null;
            // 조립 주문서는 상단 안내 옆의 실제 너비로 다시 배치한다. 본문은 원래 배율로 읽고 아래로 스크롤한다.
            Vector2 tutorialSize = Vector2.zero;
            if (tutorialKitchenOrder)
            {
                float availableWidth = Mathf.Max(1, width * .32f - 24);
                float availableHeight = Mathf.Max(1, (assembly ? height * .43f : height * .66f) - panelTop - 12);
                tutorialSize = new Vector2(Mathf.Floor(Mathf.Min(540, availableWidth)), Mathf.Floor(Mathf.Min(284, availableHeight)));
            }
            orderBoard?.SetTutorialKitchenSize(tutorialSize);
            if (tutorialKitchenOrder)
            {
                orderRect.sizeDelta = tutorialSize;
                orderRect.localScale = Vector3.one;
            }
            else if (studioAssembly)
            {
                // 넓이는 화면에 맞추고 높이만 실제 재료 통 바로 위에서 끝낸다.
                float trayTop = CookAndRun.Cooking.BurgerAssemblyHud.Active?.IngredientTopIn(root) ?? height * .43f;
                float freeHeight = Mathf.Max(1, trayTop - panelTop - 8);
                float usableWidth = width - 16 - Mathf.Max(16, width * .065f); // 오른쪽 사장 게이지
                float scale = Mathf.Min(usableWidth / SchoolOrderBoard.StudioWidth, freeHeight / 108f);
                scale = Mathf.Max(.05f, scale);
                orderBoard?.SetStudioAssemblyHeight(Mathf.Clamp(Mathf.FloorToInt(freeHeight / scale), 108, 212));
                orderRect.sizeDelta = orderBoard.PanelSize;
                orderRect.localScale = Vector3.one * scale;
            }
            else
            {
                orderBoard?.SetStudioAssemblyHeight(0);
                var panelSize=orderBoard!=null?orderBoard.PanelSize:new Vector2(Stage1OrderBoard.PanelWidth,Stage1OrderBoard.HeightFor(run));
                orderRect.sizeDelta=compact?panelSize:new Vector2(760,610);
                if(compact)orderRect.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(1,
                    (width-32)/panelSize.x,((schoolAssembly?height*.43f:height)-panelTop-12)/panelSize.y));
            }
            } else {
            if(run!=null && (run.StageNumber==3 || UsesStage4CookingLayout) && assembly)panelTop=12;
            orderRect.anchoredPosition=new Vector2(compact?16:-16,-panelTop);
            float panelWidth=automaticDestinationView?Stage1OrderBoard.ResidentialPanelWidth:Stage1OrderBoard.PanelWidth;
            bool expandedOrders=run!=null && (run.StageNumber==1 || run.StageNumber==3 || UsesStage4CookingLayout || parkDelivery);
            orderBoard?.SetKitchenLayout(expandedOrders);
            float orderHeight=expandedOrders?Stage1OrderBoard.KitchenPanelHeight:Stage1OrderBoard.PanelHeight;
            if(automaticDestinationView)orderHeight=Stage1OrderBoard.ResidentialPanelHeight;
            if(parkDelivery && orderBoard!=null)orderHeight=orderBoard.ParkPanelHeight;
            orderRect.sizeDelta=compact?new Vector2(panelWidth,orderHeight):new Vector2(760,610);
            // 4번 조립의 주문 원문을 가리지 않도록 좁은 화면에도 오른쪽 도구 공간을 확보한다.
            float horizontalInset = stage4OrderBesideTools ? 224 : 32;
            if(compact)ordersPanel.transform.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(1,
                (width-horizontalInset)/panelWidth,(height-panelTop-12)/orderHeight));
            if (stage4OrderBesideTools && timerRoot != null)
            {
                float left = InHudSpace(orderRect, root).xMax + 12;
                float right = root.rect.xMax - 16;
                float available = right - left;
                if (available > 0)
                {
                    timerRoot.anchoredPosition = new Vector2((left + right) * .5f - root.rect.center.x, -12);
                    timerRoot.localScale = Vector3.one * Mathf.Min(1, available / timerRoot.rect.width);
                }
            }
            }
            if(!compact)FitPanel(ordersPanel,760,610,width,height);
            FitResidentialOrderAwayFromFace(root,orderRect);
            FitPanel(resultPanel,610,620,width,height);FitPanel(pausePanel,440,220,width,height);
            if(delivery==null)delivery=UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();

        }
        void FitResidentialOrderAwayFromFace(RectTransform root,RectTransform card)
        {
            var resident=DeliveryUiLayout.ResidentialFirstPerson;
            if(resident==null){residentialOrderFit=1;fittedDestination=null;return;}
            if(fittedDestination!=previousDestination || fittedLayoutSize!=root.rect.size) {
                fittedDestination=previousDestination;fittedLayoutSize=root.rect.size;residentialOrderFit=1;
            }
            if(!resident.npc.gameObject.activeSelf)return;
            var face=resident.IsParkView ? resident.ParkBodyBounds(root) : resident.Stage3FaceBounds(root);
            var corner=root.InverseTransformPoint(card.TransformPoint(card.rect.xMin,card.rect.yMax,0));
            float leftSpace=face.xMin-corner.x-12,topSpace=corner.y-face.yMax-12;
            float fit=Mathf.Max(leftSpace/card.rect.width,topSpace/card.rect.height);
            // 좁은 화면에서도 얼굴을 가리지 않게 왼쪽 위 카드만 맞춘다.
            // 같은 현관에서는 최소 배율을 유지해 눈 깜빡임마다 카드가 흔들리지 않도록 한다.
            residentialOrderFit=Mathf.Min(residentialOrderFit,Mathf.Clamp(fit,.1f,1));
            card.localScale=Vector3.one*Mathf.Min(card.localScale.x,residentialOrderFit);
        }
        void LayoutStage3Introduction(float availableWidth)
        {
            if (stagePanel == null) return;
            float width = Mathf.Min(760, availableWidth - 32);
            var rect = stagePanel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, PanelHeight(stagePanel, width));
            stagePanel.preserveAspect = true;
            stagePanel.raycastTarget = false;
            var value = stageSummary.rectTransform;
            value.anchorMin = new Vector2(.08f, .32f);
            value.anchorMax = new Vector2(.92f, .69f);
            value.anchoredPosition = value.sizeDelta = Vector2.zero;
            stageSummary.alignment = TextAnchor.MiddleCenter;
            stageSummary.supportRichText = true;
            stageSummary.resizeTextForBestFit = true;
            stageSummary.resizeTextMinSize = 1;
            stageSummary.resizeTextMaxSize = 32;
            stageSummary.horizontalOverflow = HorizontalWrapMode.Wrap;
            stageSummary.raycastTarget = false;
        }
        void LayoutCounterPanels(RectTransform top)
        {
            var root=(RectTransform)transform;
            float scale=Mathf.Max(.05f,Mathf.Min(1,(root.rect.width-32)/1416f));
            float width=240*scale, gap=12*scale;
            top.anchorMin=new Vector2(0,1);top.anchorMax=Vector2.one;top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);
            timerPanel.gameObject.SetActive(!run.IsStudio);
            PlaceCounterPanel(timerPanel,width);
            PlaceCounterPanel(moneyPanel,width);
            CounterValueArea(status);CounterValueArea(walletValue);
            var oldBackground=top.GetComponent<Image>();if(oldBackground!=null)oldBackground.enabled=false;
            float headerHeight=PanelHeight(timerPanel,width);
            if(stagePanel!=null) {
                var rect=stagePanel.rectTransform;float stageWidth=400*scale;
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
                rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(stageWidth,PanelHeight(stagePanel,stageWidth));
                stagePanel.preserveAspect=true;stagePanel.raycastTarget=false;
                var value=stageSummary.rectTransform;
                value.anchorMin=new Vector2(.08f,.34f);value.anchorMax=new Vector2(.92f,.67f);
                value.anchoredPosition=value.sizeDelta=Vector2.zero;
                stageSummary.alignment=TextAnchor.MiddleCenter;stageSummary.raycastTarget=false;
                stageSummary.resizeTextForBestFit=false;stageSummary.horizontalOverflow=HorizontalWrapMode.Overflow;
                headerHeight=Mathf.Max(headerHeight,rect.sizeDelta.y);
                FitCounterValue(stageSummary);
            }
            else HeaderDetail(stageSummary,width*2+gap+16,6,32,26);
            // 결승은 왼쪽에 주문 버튼을 두고 중앙에 진행 상황, 오른쪽에 보유금을 표시한다.
            float counterLeft=run.IsStudio?top.rect.width-2*width-gap:0;
            timerPanel.rectTransform.anchoredPosition=new Vector2(counterLeft,-(headerHeight-PanelHeight(timerPanel,width))/2);
            moneyPanel.rectTransform.anchoredPosition=new Vector2(counterLeft+width+gap,-(headerHeight-PanelHeight(moneyPanel,width))/2);
            // 주문 도착 문구는 별도 알림 카드가 소유한다. 헤더에서 재배치하지 않는다.
            modeLabel.color=GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name)?new Color(1,.95f,.8f):DeliveryReadableStyle.Ink;
            top.sizeDelta=new Vector2(-32,headerHeight);
            FitCounterValue(status);FitCounterValue(walletValue);
        }
        static float PanelHeight(Image image,float width) => image.sprite==null?width*576/2121:width*image.sprite.rect.height/image.sprite.rect.width;
        static void PlaceCounterPanel(Image image,float width)
        {
            var rect=image.rectTransform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.sizeDelta=new Vector2(width,PanelHeight(image,width));
            image.preserveAspect=true;image.raycastTarget=false;
        }
        static void CounterValueArea(Text value)
        {
            var rect=value.rectTransform;rect.anchorMin=new Vector2(.27f,.23f);rect.anchorMax=new Vector2(.91f,.77f);
            rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=Vector2.zero;
            value.alignment=TextAnchor.MiddleCenter;value.raycastTarget=false;value.supportRichText=false;
            value.resizeTextForBestFit=false;value.horizontalOverflow=HorizontalWrapMode.Overflow;value.verticalOverflow=VerticalWrapMode.Truncate;
        }
        static void HeaderDetail(Text value,float inset,float offset,float height,int maximum)
        {
            TopText(value,offset,height,maximum);
            value.rectTransform.anchoredPosition=new Vector2(inset/2,-offset);
            value.rectTransform.sizeDelta=new Vector2(-inset,height);
        }
        static void FitCounterValue(Text value)
        {
            if(value.font==null || value.rectTransform.rect.width<=0)return;
            int maximum=Mathf.Max(1,Mathf.Min(30,Mathf.FloorToInt(value.rectTransform.rect.height*.85f)));
            var settings=value.GetGenerationSettings(Vector2.zero);settings.fontSize=maximum;settings.resizeTextForBestFit=false;
            float preferred=value.cachedTextGeneratorForLayout.GetPreferredWidth(value.text,settings)/value.pixelsPerUnit;
            float height=value.cachedTextGeneratorForLayout.GetPreferredHeight(value.text,settings)/value.pixelsPerUnit;
            // 공용 글꼴의 실제 줄 높이도 맞춰 숫자 전체가 잘리지 않게 한다.
            float fit=Mathf.Min(1,(value.rectTransform.rect.width-4)/Mathf.Max(1,preferred),
                (value.rectTransform.rect.height-2)/Mathf.Max(1,height));
            value.fontSize=Mathf.Max(1,Mathf.FloorToInt(maximum*fit));
        }
        void BindDisplayFlow()
        {
            var current=Flow.Instance;
            if(displayFlow!=current) {
                if(displayFlow!=null)displayFlow.Changed-=RefreshCounters;
                displayFlow=current;
                if(displayFlow!=null)displayFlow.Changed+=RefreshCounters;
            }
            RefreshCounters();
        }
        void RefreshCounters()
        {
            if(!HasCounterPanels || displayFlow==null || displayFlow.Session==null)return;
            var session=displayFlow.Session;
            bool tutorial=run!=null && run.IsTutorial;
            int seconds=tutorial?(int)session.ElapsedSeconds:(int)Math.Ceiling(session.RemainingSeconds);
            status.text=$"{seconds/60:00}:{seconds%60:00}";
            walletValue.text=$"{session.Wallet:N0}원";
            stageSummary.text=run!=null && run.StageNumber==3 ? "<color=#B12418>STAGE 3</color>\n경쟁사의 견제" : tutorial?$"STAGE {session.ChapterNumber} · 튜토리얼":$"STAGE {session.ChapterNumber}{(Flow.Instance!=null && Flow.Instance.IsDeliveryPractice?" · 연습":"")}   성공 {session.AccurateOrders} / 3건 · 처리 {session.CompletedOrders}";
            FitCounterValue(status);FitCounterValue(walletValue);
        }
        Rect InHudSpace(RectTransform target,RectTransform root)
        {
            target.GetWorldCorners(reservedCorners);
            var source=target.GetComponentInParent<Canvas>();var destination=GetComponent<Canvas>();
            Camera from=source!=null && source.renderMode!=RenderMode.ScreenSpaceOverlay?source.worldCamera:null;
            Camera to=destination!=null && destination.renderMode!=RenderMode.ScreenSpaceOverlay?destination.worldCamera:null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,RectTransformUtility.WorldToScreenPoint(from,reservedCorners[0]),to,out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,RectTransformUtility.WorldToScreenPoint(from,reservedCorners[2]),to,out var max);
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        static void TopText(Text text,float offset,float height,int maximum)
        {
            var rect=text.rectTransform;rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-offset);rect.sizeDelta=new Vector2(-24,height);
            text.resizeTextForBestFit=true;text.resizeTextMinSize=12;text.resizeTextMaxSize=maximum;
        }
        static void FitPanel(GameObject panel,float width,float height,float availableWidth,float availableHeight)
        {panel.transform.localScale=Vector3.one*Mathf.Clamp(Mathf.Min((availableWidth-32)/width,(availableHeight-184)/height),.1f,1);}
        void Start()
        {
            run=Stage1Run.Instance;run.EnsureStarted();
            DeliveryReadableStyle.ApplyTree(transform);
            DeliveryReadableStyle.SkinButton(travel);DeliveryReadableStyle.AddDeliveryIcon(travel);
            DeliveryReadableStyle.TextStyle(status,0,true);
            foreach(var value in new[]{targetValue,revenueValue,completedValue})DeliveryReadableStyle.TextStyle(value,27,true);
            DeliveryReadableStyle.TextStyle(resultText,20);
            foreach(var button in new[]{retry,menu,orders,clear,resume})DeliveryReadableStyle.SkinButton(button);
            if(!HasCounterPanels)DeliveryReadableStyle.FramePanel(status.transform.parent.gameObject);
            BuildTimer();
            orders.transform.SetParent(transform,false);
            var requestImage=orders.GetComponent<Image>();
            requestImage.sprite=OrderHudAtlas.RequestTab(false);requestImage.preserveAspect=true;requestImage.enabled=true;
            var generatedFrame=orders.transform.Find("PixelFrame");if(generatedFrame!=null)generatedFrame.gameObject.SetActive(false);
            orders.targetGraphic=requestImage;
            var requestLabel=orders.GetComponentInChildren<Text>(true);if(requestLabel!=null)requestLabel.gameObject.SetActive(false);
            modeLabel.gameObject.SetActive(false);
            orderBoard=ordersPanel.AddComponent<Stage1OrderBoard>();orderBoard.Initialize(run,ordersText,ordersClose);
            BindDisplayFlow();
            travel.onClick.AddListener(()=>run.Travel(GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name)?run.DeliveryScene:"Kitchen"));
            clear.gameObject.SetActive(false);orders.onClick.AddListener(()=> { if(ordersPanel.activeSelf) CloseOrders(); else OpenOrders(); });
            retry.onClick.AddListener(run.Retry);resume.onClick.AddListener(()=>Flow.Instance.SetPaused(false));
            menu.onClick.AddListener(()=> { if(Flow.Instance.IsStageClearPending) Flow.Instance.ConfirmStageClear(run.AttemptToken); else if(run.IsTutorial) Flow.Instance.ReturnToMenu(); else Flow.Instance.ReturnToStageSelection(); });
            menu.GetComponentInChildren<Text>(true).text=run.IsTutorial?"메인 메뉴":"스테이지 선택";ordersClose.onClick.AddListener(CloseOrders);
        }
        /// <summary>씬 전환/닫기 버튼에서 호출. 주문 조회는 시간을 멈추지 않으며 이전 정지 토큰도 해제한다.</summary>
        public void CloseOrders() {destinationOrdersCollapsed=automaticDestinationView;if(ordersPanel.activeSelf && Flow.Instance!=null && Flow.Instance.Session.State==SessionState.Playing)GameAudio.Play(SoundCue.Cancel);ordersPanel.SetActive(false);if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);}
        /// <summary>오프닝/주문 버튼에서 호출. 현재 묶음의 도착 안내를 확인 처리하고 기존 주문창을 연다.
        /// 주문·정산 상태는 바꾸지 않으며 조회 중 영업 시간은 흐른다.</summary>
        public void OpenOrders() {
            if (!ordersPanel.activeSelf) OrderLessonPage = 0;
            destinationOrdersCollapsed=false;
            if(!ordersPanel.activeSelf)GameAudio.Play(SoundCue.OrderPaper);
            ordersPanel.SetActive(true);
            // 오프닝에서 이미 알린 첫 주문이나 직접 열어 확인한 주문은 다시 도착 알림을 내지 않는다.
            announcedBatch=run?.Batch;announcedBatchNumber=run?.Batch?.BatchNumber ?? -1;
            unreadOrders=false;orderArrivalVisible=false;
        }
        /// <summary>주문 버튼/E키 담당: 현재 요청사항 표시만 전환한다. 재화·시간·배달 상태는 변경하지 않는다.
        /// 준비 전/정지/로딩/종료/비활성 화면/문자 입력 중은 false로 유지한다. 인자·단위 없음.</summary>
        public bool ToggleOrders()
        {
            var f=Flow.Instance;var canvas=GetComponent<Canvas>();
            var selected=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (!AllowsOrderInput) return false;
            if(run?.Batch==null || f==null || !f.CanAcceptActions || f.IsSystemMenuOpen ||
                (run.IsStudio && delivery!=null && delivery.IsModalOpen) ||
                GameplayLoadingBridge.IsTransitionActive || canvas==null || !canvas.enabled ||
                (selected!=null && selected.GetComponentInParent<UnityEngine.UI.InputField>()!=null))return false;
            if(OpeningOrderPending) {
                if(!OpeningOrderReady || !orders.interactable)return false;
                orders.onClick.Invoke();return true;
            }
            if(ordersPanel.activeSelf)CloseOrders();else OpenOrders();
            return true;
        }
        /// <summary>튜토리얼 표시 담당이 주문창 대사를 그릴 때 읽는다. 0은 재료, 1은 사이드, 2는 닫기 안내다.</summary>
        public int OrderLessonPage { get; private set; }
        /// <summary>튜토리얼 프론트가 생성 직후 등록하고 파괴할 때 해제하는 하단 대사창. 입력 담당은 활성 상태 동안 주문서 키와 이동을 보류한다.</summary>
        public static GameObject ChefDialogue { get; set; }
        /// <summary>주방 입력 담당이 매 프레임 읽는다. 대사가 보이면 true이며 창 등록 전과 닫은 후에는 false다.</summary>
        public static bool ReadingChefDialogue => ChefDialogue != null && ChefDialogue.activeInHierarchy;
        bool orderSpaceReleased;
        bool GuidedKitchen => run != null && run.IsTutorial && SceneManager.GetActiveScene().name == "Kitchen";
        bool ReadingFirstOrder => GuidedKitchen && GameplayLoadingBridge.GuideStep == TutorialGuideStep.ReadOrder;
        bool AllowsOrderInput => !GuidedKitchen || (!ReadingChefDialogue && (AssemblyOpen || GameplayLoadingBridge.GuideStep == TutorialGuideStep.AssembleBurger ||
            (ReadingFirstOrder && (!ordersPanel.activeSelf || OrderLessonPage == 2))));
        void Update()
        {
            var canvas=GetComponent<Canvas>();
            if(OpeningOrderPending && GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name))
            {
                orderArrivalVisible=false;
                bool ready=OpeningOrderReady && run!=null;
                if(canvas!=null)canvas.enabled=ready;
                orders.gameObject.SetActive(ready);
                orders.interactable=ready && !ReadingChefDialogue && Flow.Instance!=null && Flow.Instance.CanAcceptActions && !Flow.Instance.IsSystemMenuOpen;
                if(timerRoot!=null)timerRoot.gameObject.SetActive(false);
                if(statusGroup!=null)statusGroup.gameObject.SetActive(false);
                if(navigation!=null)navigation.SetActive(false);
                ordersPanel.SetActive(false);
                if(ready && UnityEngine.InputSystem.Keyboard.current?.eKey.wasPressedThisFrame==true)ToggleOrders();
                return;
            }
            RefreshVisibility();
            if(timerRoot!=null)timerRoot.gameObject.SetActive(!UseCounterPanels && !automaticDestinationView &&
                !(delivery != null && delivery.ParkDeliveryUiFocused) && (run==null || (!run.IsTutorial && !run.IsStudio)));
            if(run==null || run.Batch==null)return;
            var f=Flow.Instance;var s=f.Session;
            bool playing=s.State==SessionState.Playing;
            if(!playing)CloseOrders();
            if (ReadingFirstOrder && !ReadingChefDialogue && ordersPanel.activeSelf && f.CanAcceptActions && OrderLessonPage < 2)
            {
                bool pressed = UnityEngine.InputSystem.Keyboard.current?.spaceKey.isPressed == true;
                if (orderSpaceReleased && pressed) OrderLessonPage++;
                orderSpaceReleased = !pressed;
            }
            else orderSpaceReleased = false;
            ordersClose.interactable = AllowsOrderInput;
            if(UnityEngine.InputSystem.Keyboard.current?.eKey.wasPressedThisFrame==true)ToggleOrders();
            if(AllowsOrderInput && playing && ordersPanel.activeSelf && (!automaticDestinationView || run.StageNumber!=1) && !s.IsPaused && UnityEngine.InputSystem.Keyboard.current!=null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame && !f.PauseShortcutConsumedThisFrame) {
                f.ConsumePauseShortcut();CloseOrders();
            }
            RefreshVisibility();
            if(displayFlow!=f)BindDisplayFlow();
            RefreshCounters();
            bool kitchen=GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name);
            if (!kitchen && run.StageNumber == 3 && introductionAttempt == run.AttemptToken)
                introductionAge = Stage3TitleSeconds;
            if (run.StageNumber == 3 && kitchen && f.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive)
            {
                if (introductionAttempt != run.AttemptToken)
                {
                    introductionAttempt = run.AttemptToken;
                    introductionAge = 0;
                }
                introductionAge += Time.deltaTime;
            }
            bool apartment=SceneManager.GetActiveScene().name==run.DeliveryScene || SceneManager.GetActiveScene().name.StartsWith("Stage1_Delivery");
            // 이동 중에는 전체 주문을 직접 조회하고, 현관 상호작용 중에는 그 집의 주문만 자동 표시한다.
            var tutorial=run.IsTutorial?UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>():null;
            SyncDestinationOrders();
            int seconds=run.IsTutorial?(int)s.ElapsedSeconds:(int)Math.Ceiling(s.RemainingSeconds);
            if (!run.IsStudio) SetTimer(seconds);
            travelLabel.text=run.stageData!=null && run.practiceMode?"연습 종료 · 스테이지 선택":apartment?"가게로 돌아가기":"배달 시작";
            bool assembly=AssemblyOpen;
            travel.gameObject.SetActive(!assembly);
            clear.gameObject.SetActive(false);
            bool encounterBusy=delivery!=null && (delivery.GetComponent<Stage3TugView>()?.IsShowing??false);
            travel.interactable=(!GuidedKitchen || GameplayLoadingBridge.GuideStep == TutorialGuideStep.Deliver) && playing && f.CanAcceptActions && !encounterBusy && (apartment || kitchen);
            clear.interactable=false;
            orders.interactable=AllowsOrderInput && playing && f.CanAcceptActions && !encounterBusy;
            pausePanel.SetActive(playing && s.IsPaused && !f.IsSystemMenuOpen);
            resultPanel.SetActive(!StudioFirstPersonHandOff.ShowingHandoff && s.State==SessionState.Result && !f.IsEndingPending && !f.Stage2DeliveryPresentationHeld &&
                (run.IsStudio || f.IsStageClearPending || s.LastResult?.Passed==false));
            if(delivery==null)delivery=UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();
            bool tutorialModal=tutorial!=null && (tutorial.ReceiptOpen || tutorial.view.window.activeSelf || tutorial.LastResult!=null || (tutorial.firstPerson!=null && tutorial.firstPerson.IsOpen));
            orders.gameObject.SetActive(playing && !automaticDestinationView && !s.IsPaused && (run.IsTutorial && !apartment || !ordersPanel.activeSelf) && !tutorialModal &&
                (delivery==null || !delivery.IsModalOpen));
            if(navigation!=null)navigation.SetActive(playing && !s.IsPaused && (apartment || run.IsTutorial || !ordersPanel.activeSelf) && !tutorialModal && (delivery==null || !delivery.IsModalOpen));
            if(kitchen)UpdateOrderArrival(playing && f.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive &&
                canvas!=null && canvas.enabled && orders.gameObject.activeSelf);
            else orderArrivalVisible=false;
            if(s.LastResult!=null) {
                var r=s.LastResult;resultImage.sprite=r.Passed?passed:failed;
                targetValue.text="3건 모두 성공";revenueValue.text=$"{r.NetRevenue:N0}원";completedValue.text=$"{r.CompletedOrders}건 (성공 {r.AccurateOrders})";
                targetValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?63:84);
                revenueValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?-5:15);
                completedValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?-76:-55);
                resultText.rectTransform.anchoredPosition=new Vector2(0,r.Passed?-143:-137);
                resultText.text=run.stageData!=null && run.practiceMode?"연습 결과 · 일반 저장/해금에 반영되지 않습니다.\n"+(r.Passed?"연습 배달 완료":"연습에 다시 도전하세요."):
                    $"보유 {r.WalletAtFinish:N0}원\n"+(r.Passed?
                        (s.ChapterNumber==4?"3건 모두 성공! 확인하면 스테이지 선택으로 돌아갑니다.":"3건 모두 성공! 확인하면 엔딩을 시작합니다."):
                        $"성공 {r.AccurateOrders} / 3건 · 다시 도전하세요.");
                if (run.IsStudio && r.Passed) resultText.text = $"세 대기실 모두 정확히 배달했어요!\n보유 {r.WalletAtFinish:N0}원";
                menu.GetComponentInChildren<Text>(true).text=f.IsStageClearPending?"확인":"스테이지 선택";
                retry.gameObject.SetActive(!r.Passed);
                menu.GetComponent<RectTransform>().anchoredPosition=new Vector2(r.Passed?0:125,-220);
            }
            if(ordersPanel.activeSelf) {
                orderBoard.Refresh();
                if(!run.IsTutorial)
                ordersText.text=string.Join("\n\n",run.Batch.OrderIds.Select((id,i)=>{
                    var o=run.Batch.Delivery.ReadOrder(id);
                    string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:
                        run.StageNumber==4?run.stageData.ResidentAppearance(o.customerId):run.DestinationLabel(o.destinationId);
                    string price=run.IsTutorial?"튜토리얼 주문":$"{o.displayPrice:N0}원";
                    return $"{i+1}. {destination} · {(run.Batch.Delivery.IsCompleted(id)?"완료":"미완료")} · {price}\n{o.requestText}\n{DeliveryJudge.Describe(o.expected)}";
                }))+"\n\n보유 봉투 "+run.Batch.Delivery.BagCount+"개";
            }
            f.SetBusinessClockSuspended(this,false);
        }
        void OnDisable()
        {
            RestoreTitleCanvases();
            if(displayFlow!=null)displayFlow.Changed-=RefreshCounters;
            displayFlow=null;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
        }
        void UpdateOrderArrival(bool visible)
        {
            if(run.IsTutorial || run.Ended) {orderArrivalVisible=false;return;}
            // 포장/선택/왕복은 주문 묶음을 바꾸지 않는다. 로딩·일시정지·모달 중 도착은 표시 가능한 때까지 보류한다.
            if(visible && (announcedBatch!=run.Batch || announcedBatchNumber!=run.Batch.BatchNumber)) {
                announcedBatch=run.Batch;announcedBatchNumber=run.Batch.BatchNumber;unreadOrders=true;arrivalAge=0;
                if(!(Flow.Instance.Session.ChapterNumber==2 && run.Batch.BatchNumber==1))GameAudio.Play(SoundCue.OrderArrived);
            }
            orderArrivalVisible=visible && unreadOrders && !ordersPanel.activeSelf;
            if(orderArrivalVisible)arrivalAge+=Time.unscaledDeltaTime;
        }
        void BuildTimer()
        {
            timerRoot=new GameObject("중앙 타이머",typeof(RectTransform)).GetComponent<RectTransform>();
            timerRoot.SetParent(transform,false);timerRoot.sizeDelta=new Vector2(260,72);
            timerDigits=new Image[5];
            for(int i=0;i<5;i++) {
                var item=new GameObject("숫자 "+i,typeof(RectTransform),typeof(Image));item.transform.SetParent(timerRoot,false);
                var rect=(RectTransform)item.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(40,56);
                var image=item.GetComponent<Image>();image.preserveAspect=true;image.raycastTarget=false;timerDigits[i]=image;
            }
            SetTimer(0);
        }
        void SetTimer(int totalSeconds)
        {
            if(timerDigits==null)return;
            if(shownSeconds==totalSeconds)return;
            shownSeconds=totalSeconds;
            int minutes=Mathf.Clamp(totalSeconds/60,0,99),seconds=Mathf.Clamp(totalSeconds%60,0,59);
            int[] values={minutes/10,minutes%10,10,seconds/10,seconds%10};
            float totalWidth=0;
            for(int i=0;i<5;i++) {
                var sprite=OrderHudAtlas.Number(values[i]);
                timerDigits[i].sprite=sprite;
                float glyphWidth=sprite!=null?56f*sprite.rect.width/sprite.rect.height:40f;
                timerDigits[i].rectTransform.sizeDelta=new Vector2(glyphWidth,56);
                totalWidth+=glyphWidth;
            }
            totalWidth+=4*5;
            float x=-totalWidth*.5f;
            for(int i=0;i<5;i++) {
                float glyphWidth=timerDigits[i].rectTransform.sizeDelta.x;
                timerDigits[i].rectTransform.anchoredPosition=new Vector2(x+glyphWidth*.5f,0);
                x+=glyphWidth+5;
            }
        }
    }
}
