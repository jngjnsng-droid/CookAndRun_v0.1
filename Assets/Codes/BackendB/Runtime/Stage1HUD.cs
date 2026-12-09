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
        /// <summary>조립·배달 표시 담당이 읽는 공용 헤더. 결승은 상단 카운터와 타이머를 쓰지 않아 null을 반환한다.</summary>
        public RectTransform HeaderRect => run?.IsStudio == true ? null : UseCounterPanels ? statusGroup : timerRoot;
        public bool HasStagePanel => stagePanel != null;
        // 4번 주방과 조립은 3번의 중앙 타이머와 주문 창을 공유한다.
        bool UsesStage4CookingLayout => run != null && run.StageNumber == 4 &&
            (SceneManager.GetActiveScene().name == "Kitchen" || AssemblyOpen);
        internal bool UsesParkDeliveryLayout => run?.StageNumber == 4 && SceneManager.GetActiveScene().name == "Stage4_Delivery";
        bool UseCounterPanels => HasCounterPanels && run != null && !run.IsTutorial && !run.IsSchool && !run.IsStudio &&
            Flow.Instance != null && Flow.Instance.Session.ChapterNumber > 1 && run.StageNumber != 3 && !UsesStage4CookingLayout && !UsesParkDeliveryLayout;
        bool AssemblyOpen => CookAndRun.Cooking.BurgerAssemblyHud.Active != null || SceneManager.GetActiveScene().name=="Making_Burger";
        bool packingOverlayVisible, ordersBeforePacking;
        Image clearConditionPlate;
        Image resultFooter;
        Sprite footerPaper;
        Sprite continueArtwork;
        /// <summary>포장 담당이 창을 열거나 닫을 때 알려 준다. 포장 중에는 포장 화면의 주문창만 표시한다.</summary>
        public void SetPackingOverlayVisible(bool visible)
        {
            if (packingOverlayVisible == visible) return;
            packingOverlayVisible = visible;
            if (visible)
            {
                ordersBeforePacking = ordersPanel != null && ordersPanel.activeSelf;
                if (ordersPanel != null) ordersPanel.SetActive(false);
                if (orders != null) orders.gameObject.SetActive(false);
                if (travel != null) travel.gameObject.SetActive(false);
            }
            else if (ordersBeforePacking && ordersPanel != null && Flow.Instance?.Session.State == SessionState.Playing)
            {
                ordersPanel.SetActive(true);
                orderBoard?.Refresh();
            }
        }
        Stage1Run run;
        float residentialOrderFit=1;
        string fittedDestination;
        Vector2 fittedLayoutSize;
        const float Stage5TitleSeconds=3;
        /// <summary>튜토리얼 조립에서 재료 통 위에 남기는 다음 재료 화살표 띠 높이(HUD UI 단위).
        /// 화살표 간격 10 + 길이 78 + 왕복 20(1920 기준 안내 캔버스)을 HUD 1280 기준으로 바꾼 약 72에 여유 12를 더한다.</summary>
        const float TutorialArrowBand=84;
        Canvas titleOnlyCanvas;
        RectTransform titleOnlyBanner;
        RectTransform titleOnlyFrame;
        readonly System.Collections.Generic.Dictionary<Canvas,bool> titleHiddenCanvases=new System.Collections.Generic.Dictionary<Canvas,bool>();
        Stage1OrderBoard orderBoard;
        /// <summary>5번 프론트 시작 담당이 잠금 유지 중 호출. 기존 3초 제목 배너를 재사용한다. 시간/주문 변경 없음.</summary>
        public System.Collections.IEnumerator PresentStage5Introduction()
        {
            if(run==null || run.StageNumber!=5 || !HasStagePanel)yield break;
            int attempt=run.AttemptToken;
            float titleAge=0;
            CloseOrders();
            BuildTitleOnlyCanvas(5, "경쟁사와 승부");
            try {
                while(run!=null && !run.Ended && run.AttemptToken==attempt && titleAge<Stage5TitleSeconds) {
                    HideOtherTitleCanvases();
                    LayoutTitleOnly();
                    RefreshVisibility();
                    RefreshResponsiveLayout();
                    yield return null;
                    if (!GameplayLoadingBridge.IsSystemMenuOpen) titleAge+=Time.unscaledDeltaTime;
                }
            } finally {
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
            // 재화 칸을 표시하는 화면에만 정산 금액 효과를 연결한다.
            CookAndRun.Feedback.SessionFeedback.Bind(TimerRect, UseCounterPanels ? moneyPanel.rectTransform : null,
                resultImage!=null?resultImage.rectTransform:null);
        }
        void SyncDestinationOrders()
        {
            if(packingOverlayVisible || run==null || run.Batch==null || orderBoard==null || Flow.Instance==null)return;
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
            bool tutorialHandoffFinished = tutorial != null && tutorial.LastResult != null;
            if(automaticDestinationView || previous || tutorialHandoffFinished)
                ordersPanel.SetActive(!tutorialHandoffFinished && (automaticDestinationView?exists && showRequests && !destinationOrdersCollapsed:ordersBeforeDestination) && Flow.Instance.Session.State==SessionState.Playing && !Flow.Instance.Session.IsPaused);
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
            top.anchorMin=new Vector2(0,1);top.anchorMax=new Vector2(1,1);top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);top.sizeDelta=new Vector2(-32,84);
            top.gameObject.SetActive(UseCounterPanels && Flow.Instance?.Session.State != SessionState.Result);
            if(timerRoot!=null) {
                timerRoot.anchorMin=timerRoot.anchorMax=timerRoot.pivot=new Vector2(.5f,1);
                timerRoot.anchoredPosition=new Vector2(0,-12);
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
            // 주방과 조립에서 같은 순서로 주문 음식, 조리 규칙, 재료를 표시한다.
            orderBoard?.SetCooking(assembly || kitchen);
            orderBoard?.SetAssemblyMode(assembly || kitchen);
            orderRect.anchorMin=orderRect.anchorMax=orderRect.pivot=new Vector2(compact?0:1,1);
            float panelTop=requestTop+requestHeight+8;
            if(DeliveryUiLayout.ResidentialFirstPerson!=null || (parkDelivery && automaticDestinationView))panelTop=16;
            if(compact && DeliveryUiLayout.Visible(timerRoot))
                panelTop=Mathf.Max(panelTop,root.rect.yMax-InHudSpace(timerRoot,root).yMin+8);
            // 튜토리얼도 1~5스테이지와 같은 Stage형 주방 주문창(음식 왼쪽 · 조리 재료 오른쪽)을 쓴다.
            orderBoard?.SetTutorialKitchenSize(Vector2.zero);
            if (orderBoard != null)
            {
                bool tutorialAssembly = assembly && run != null && run.IsTutorial;
                var assemblyHud = CookAndRun.Cooking.BurgerAssemblyHud.Active;
                // 본편 조립은 버튼 줄 아래에 둔다. 튜토리얼은 주문 버튼 바로 아래에서 시작하고 오른쪽 위 버튼과 나란히 둔다.
                if (assembly && assemblyHud != null && !tutorialAssembly)
                    panelTop = Mathf.Max(panelTop, root.rect.yMax - InHudSpace(assemblyHud.ToolbarBottom, root).yMin + 8);
                orderRect.anchoredPosition = new Vector2(16, -panelTop);
                if (assembly)
                {
                    float trayTop = assemblyHud?.IngredientTopIn(root) ?? height * .43f;
                    // 튜토리얼은 재료 통 위에 다음 재료 화살표가 들어갈 띠를 남긴다.
                    float freeHeight = Mathf.Max(1, trayTop - panelTop - 8 - (tutorialAssembly ? TutorialArrowBand : 0));
                    float usableWidth = width - 16 - Mathf.Max(16, width * .065f);
                    if (tutorialAssembly && assemblyHud != null && DeliveryUiLayout.Visible(assemblyHud.FinishButton))
                        usableWidth = Mathf.Max(1, InHudSpace(assemblyHud.FinishButton, root).xMin - root.rect.xMin - 16 - 12);
                    usableWidth = LeftOfRivalGauge(root, usableWidth);
                    float panelWidth = tutorialAssembly ? SchoolOrderBoard.TutorialStudioWidth : SchoolOrderBoard.StudioWidth;
                    float minimumHeight = tutorialAssembly ? 196f : 164f;
                    float scale = Mathf.Max(.02f, Mathf.Min(1f, usableWidth / panelWidth, freeHeight / minimumHeight));
                    orderBoard.SetCookingLayoutHeight(Mathf.Clamp(Mathf.FloorToInt(freeHeight / scale), (int)minimumHeight, 242));
                    orderRect.sizeDelta = orderBoard.PanelSize;
                    orderRect.localScale = Vector3.one * scale;
                }
                else
                {
                    orderBoard.SetCookingLayoutHeight(kitchen ? (run != null && run.IsTutorial ? 242 : 222) : 0);
                    var panelSize = orderBoard.PanelSize;
                    orderRect.sizeDelta = panelSize;
                    // 결승은 우측 사장 게이지 왼쪽까지만 펼친다. 4:3처럼 좁은 화면에서도 넓은 주방 주문창이 게이지를 가리지 않는다.
                    float usableWidth = LeftOfRivalGauge(root, width - 32);
                    orderRect.localScale = Vector3.one * Mathf.Max(.1f, Mathf.Min(1f,
                        usableWidth / panelSize.x, (height - panelTop - 12) / panelSize.y));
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
        void LayoutCounterPanels(RectTransform top)
        {
            var root=(RectTransform)transform;
            float scale=Mathf.Max(.05f,Mathf.Min(1,(root.rect.width-32)/1416f));
            float width=240*scale, gap=12*scale;
            top.anchorMin=new Vector2(0,1);top.anchorMax=Vector2.one;top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);
            timerPanel.gameObject.SetActive(true);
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
            timerPanel.rectTransform.anchoredPosition=new Vector2(0,-(headerHeight-PanelHeight(timerPanel,width))/2);
            moneyPanel.rectTransform.anchoredPosition=new Vector2(width+gap,-(headerHeight-PanelHeight(moneyPanel,width))/2);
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
            stageSummary.text=tutorial?$"STAGE {session.ChapterNumber} · 튜토리얼":$"STAGE {session.ChapterNumber}{(Flow.Instance!=null && Flow.Instance.IsDeliveryPractice?" · 연습":"")}   성공 {session.AccurateOrders} / 3건 · 처리 {session.CompletedOrders}";
            FitCounterValue(status);FitCounterValue(walletValue);
        }
        // 왼쪽 16 여백에서 시작하는 주문창이 결승 우측 게이지와 12 간격을 두도록 쓸 수 있는 폭을 줄인다. 게이지가 없으면 그대로다.
        float LeftOfRivalGauge(RectTransform root,float usableWidth)
        {
            var gauge=CookAndRun.Stage5.Stage5RivalGauge.VisiblePanel;
            if(gauge!=null && DeliveryUiLayout.Visible(gauge))
                usableWidth=Mathf.Min(usableWidth,InHudSpace(gauge,root).xMin-root.rect.xMin-16-12);
            return Mathf.Max(1,usableWidth);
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
            foreach(var button in new[]{retry,menu})
            {
                button.transform.Find("PixelFrame").GetComponent<DeliveryPixelButton>().UseResultPalette();
                var colors=button.colors;
                colors.highlightedColor=new Color(1,.97f,.89f);colors.selectedColor=colors.highlightedColor;
                colors.pressedColor=new Color(.84f,.77f,.64f);button.colors=colors;
                var caption=button.GetComponentInChildren<Text>(true);
                caption.resizeTextMaxSize=24;
            }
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
            if(packingOverlayVisible)return;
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
            if(packingOverlayVisible || run?.Batch==null || f==null || !f.CanAcceptActions || f.IsSystemMenuOpen ||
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
        bool AllowsOrderInput => GuidedKitchen ? !ReadingChefDialogue && (AssemblyOpen || GameplayLoadingBridge.GuideStep == TutorialGuideStep.AssembleBurger ||
            (ReadingFirstOrder && (!ordersPanel.activeSelf || OrderLessonPage == 2))) :
            run == null || !run.IsTutorial || SceneManager.GetActiveScene().name != run.DeliveryScene || !ReadingChefDialogue;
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
                Flow.Instance?.Session.State != SessionState.Result &&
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
            bool apartment=SceneManager.GetActiveScene().name==run.DeliveryScene || SceneManager.GetActiveScene().name.StartsWith("Stage1_Delivery");
            // 이동 중에는 전체 주문을 직접 조회하고, 현관 상호작용 중에는 그 집의 주문만 자동 표시한다.
            var tutorial=run.IsTutorial?UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>():null;
            SyncDestinationOrders();
            int seconds=run.IsTutorial?(int)s.ElapsedSeconds:(int)Math.Ceiling(s.RemainingSeconds);
            if (!run.IsStudio) SetTimer(seconds);
            travelLabel.text=(run.stageData!=null || run.IsStudio) && run.practiceMode?"연습 종료 · 스테이지 선택":apartment?"가게로 돌아가기":"배달 시작";
            bool assembly=AssemblyOpen;
            travel.gameObject.SetActive(!assembly && !packingOverlayVisible);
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
            orders.gameObject.SetActive(playing && !packingOverlayVisible && !automaticDestinationView && !s.IsPaused && (run.IsTutorial && !apartment || !ordersPanel.activeSelf) && !tutorialModal &&
                (delivery==null || !delivery.IsModalOpen));
            if(navigation!=null)navigation.SetActive(playing && !s.IsPaused && (apartment || run.IsTutorial || !ordersPanel.activeSelf) && !tutorialModal && (delivery==null || !delivery.IsModalOpen));
            if(kitchen)UpdateOrderArrival(playing && f.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive &&
                canvas!=null && canvas.enabled && orders.gameObject.activeSelf);
            else orderArrivalVisible=false;
            if(s.LastResult!=null) {
                var r=s.LastResult;
                SetResultArtwork(r.Passed);
                int totalOrders=r.CompletedOrderTarget>0?r.CompletedOrderTarget:r.CompletedOrders;
                string successSummary=totalOrders>0 && r.AccurateOrders==totalOrders
                    ?$"{totalOrders}건 모두 성공":$"{totalOrders}건 중 {r.AccurateOrders}건 성공";
                targetValue.text=successSummary;revenueValue.text=$"{r.NetRevenue:N0}원";completedValue.text=$"{r.CompletedOrders}건 (성공 {r.AccurateOrders})";
                targetValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?63:84);
                revenueValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?-5:15);
                completedValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?-76:-55);
                resultText.rectTransform.anchoredPosition=new Vector2(0,r.Passed?-143:-137);
                resultText.text=(run.stageData!=null || run.IsStudio) && run.practiceMode?"연습 결과 · 일반 저장/해금에 반영되지 않습니다.\n"+(r.Passed?"연습 배달 완료":"연습에 다시 도전하세요."):
                    $"보유 {r.WalletAtFinish:N0}원\n"+(r.Passed?
                        successSummary+"! "+(s.ChapterNumber==4?"계속하면 스테이지 선택으로 돌아갑니다.":"계속하면 엔딩을 시작합니다."):
                        $"성공 {r.AccurateOrders} / 3건 · 다시 도전하세요.");
                if (run.IsStudio && r.Passed && !run.practiceMode) resultText.text = $"세 대기실 모두 정확히 배달했어요!\n보유 {r.WalletAtFinish:N0}원";
                if (r.ClearBonus > 0) resultText.text += $"\n클리어 보상 +{r.ClearBonus:N0}원";
                menu.GetComponentInChildren<Text>(true).text=f.IsStageClearPending?"확인":"스테이지 선택";
                var menuImage=menu.GetComponent<Image>();
                var menuFrame=menu.transform.Find("PixelFrame");
                menu.GetComponentInChildren<Text>(true).gameObject.SetActive(!r.Passed);
                if(menuFrame!=null)menuFrame.gameObject.SetActive(!r.Passed);
                menuImage.enabled=r.Passed;
                if(r.Passed){menuImage.sprite=continueArtwork;menuImage.type=Image.Type.Simple;menuImage.preserveAspect=true;menuImage.color=Color.white;menu.targetGraphic=menuImage;}
                else if(menuFrame!=null)menu.targetGraphic=menuFrame.GetComponent<DeliveryPixelButton>();
                retry.gameObject.SetActive(!r.Passed);
                menu.GetComponent<RectTransform>().anchoredPosition=new Vector2(r.Passed?0:125,-220);
                menu.GetComponent<RectTransform>().sizeDelta=new Vector2(r.Passed?280:245,r.Passed?82:60);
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
        void SetResultArtwork(bool success)
        {
            Sprite sprite=success?passed:failed;
            if(clearConditionPlate!=null && resultImage.sprite==sprite)return;
            resultImage.sprite=sprite;
            if(sprite==null)return;
            if(success && continueArtwork==null)
            {
                var art=sprite.rect;
                continueArtwork=Sprite.Create(sprite.texture,new Rect(art.x+art.width*.095f,art.y+art.height*.061f,
                    art.width*.438f,art.height*.130f),Vector2.one*.5f,sprite.pixelsPerUnit);
            }
            // 기존 단색 '원화 버튼 덮개' 대신 결과 원화의 빈 설명 칸 자체를
            // 하단 전체에 이어 붙인다. 설명과 확인 버튼을 하나의 원화 테두리 안에 담는다.
            if(resultFooter==null)
            {
                var cover=resultPanel.transform.Find("원화 버튼 덮개");
                if(cover==null)cover=DeliveryAssetLayout.Container(resultPanel.transform,"원화 버튼 덮개");
                resultFooter=cover.GetComponent<Image>();
                if(resultFooter==null)resultFooter=cover.gameObject.AddComponent<Image>();
                cover.SetSiblingIndex(resultText.transform.GetSiblingIndex());
                resultFooter.raycastTarget=false;
            }
            if(footerPaper!=null)Destroy(footerPaper);
            var paper=sprite.rect;
            float footerTop=success?.673f:.657f, footerHeight=success?.123f:.114f;
            footerPaper=Sprite.Create(sprite.texture,new Rect(paper.x+paper.width*.089f,paper.y+paper.height*(1-footerTop-footerHeight),
                paper.width*.822f,paper.height*footerHeight),Vector2.one*.5f,sprite.pixelsPerUnit,0,SpriteMeshType.FullRect,
                new Vector4(18,18,18,18));
            resultFooter.sprite=footerPaper;resultFooter.type=Image.Type.Sliced;resultFooter.color=Color.white;
            resultFooter.pixelsPerUnitMultiplier=paper.width/resultImage.rectTransform.rect.width;
            DeliveryAssetLayout.Place(resultFooter.rectTransform,resultImage,new Rect(
                sprite.rect.x+paper.width*.089f,sprite.texture.height-sprite.rect.yMax+paper.height*footerTop,
                paper.width*.822f,paper.height*(success?.274f:.270f)));
            if(clearConditionPlate==null)
            {
                var plate=DeliveryAssetLayout.Container(resultPanel.transform,"ClearConditionPlate");
                clearConditionPlate=plate.gameObject.AddComponent<Image>();
                clearConditionPlate.raycastTarget=false;
                DeliverySharedArtwork.Label(plate,"ClearCondition","클리어 조건",Vector2.zero,new Vector2(116,36),25);
            }
            // 결과 원화에 남아 있던 금액 기준 문구 위에 현재 조건의 제목을 표시한다.
            clearConditionPlate.color=success?new Color32(233,217,189,255):new Color32(208,213,183,255);
            DeliveryAssetLayout.Place(clearConditionPlate.rectTransform,resultImage,
                success?new Rect(165,449,285,75):new Rect(217,424,234,70));
        }
        void OnDestroy(){if(footerPaper!=null)Destroy(footerPaper);if(continueArtwork!=null)Destroy(continueArtwork);}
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
