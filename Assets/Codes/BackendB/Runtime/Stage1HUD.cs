using System;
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
        public RectTransform HeaderRect => statusGroup;
        public bool HasStagePanel => stagePanel != null;
        bool AssemblyOpen => CookAndRun.Cooking.BurgerAssemblyHud.Active != null || SceneManager.GetActiveScene().name=="Making_Burger";
        Stage1Run run;
        Stage1OrderBoard orderBoard;
        Stage1DeliveryController delivery;
        RectTransform kitchenInventory, burgerFinish;
        readonly Vector3[] reservedCorners=new Vector3[4];
        void OnEnable() {BindDisplayFlow();RefreshVisibility();}
        void RefreshVisibility()
        {
            var canvas=GetComponent<Canvas>();
            var flow=Flow.Instance;
            string scene=SceneManager.GetActiveScene().name;
            // 초기화 전과 시작 중간 씬에서는 HUD를 숨긴다. 오프닝 중에는 기존 로딩 잠금을 따른다.
            if(canvas!=null)canvas.enabled=run!=null && run.Batch!=null && flow!=null &&
                !flow.IsSwitchingScene && flow.Session.LoadingDepth==0 && scene!="MainPlay" && scene!="Stage1_Start";
        }
        void LateUpdate() {RefreshResponsiveLayout();}
        /// <summary>화면 표시 담당: 해상도/Free Aspect 변경 시 상단·하단 여백과 모달 배율만 갱신한다.
        /// Canvas 루트나 주인공/맵 Scale은 변경하지 않는다. 시간·돈·주문 상태에는 영향이 없다.</summary>
        public void RefreshResponsiveLayout()
        {
            var root=(RectTransform)transform;
            float width=root.rect.width,height=root.rect.height;
            if(width<1 || height<1)return;
            var top=HasCounterPanels?statusGroup:(RectTransform)status.transform.parent;
            bool kitchen=SceneManager.GetActiveScene().name=="Kitchen";
            bool assembly=AssemblyOpen;
            top.anchorMin=new Vector2(0,1);top.anchorMax=new Vector2(1,1);top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);top.sizeDelta=new Vector2(-32,84);
            if(!HasCounterPanels) {TopText(status,11,32,26);TopText(modeLabel,47,24,18);}
            modeLabel.gameObject.SetActive(!assembly);
            if(assembly && !HasCounterPanels) {
                if(burgerFinish==null)burgerFinish=GameObject.Find("Finish_Making_Burger_UI")?.transform as RectTransform;
                float available=width*.5f;
                if(burgerFinish!=null)available=Mathf.Min(available,InHudSpace(burgerFinish,root).xMin+width*.5f-32);
                top.anchorMin=top.anchorMax=top.pivot=new Vector2(0,1);
                top.anchoredPosition=new Vector2(16,-12);top.sizeDelta=new Vector2(Mathf.Max(120,available),48);
                if(!HasCounterPanels)TopText(status,6,34,24);
            }
            if(HasCounterPanels)LayoutCounterPanels(top);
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
                var buttons=assembly?new[]{orders}:run!=null && run.IsTutorial?new[]{travel,orders}:new[]{travel,orders,clear};
                float buttonWidth=Mathf.Min(260,(width-56)/3);
                for(int i=0;i<buttons.Length;i++) {
                    var rect=(RectTransform)buttons[i].transform;
                    rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                    float x=assembly?-nav.rect.width*.5f+16+buttonWidth*.5f:(i-(buttons.Length-1)*.5f)*(buttonWidth+12);
                    rect.anchoredPosition=new Vector2(x,0);rect.sizeDelta=new Vector2(buttonWidth,52);
                }
            }
            FitPanel(ordersPanel,760,610,width,height);FitPanel(resultPanel,610,620,width,height);FitPanel(pausePanel,440,220,width,height);
            if(delivery==null)delivery=UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();

        }
        void LayoutCounterPanels(RectTransform top)
        {
            var root=(RectTransform)transform;
            float scale=Mathf.Max(.05f,Mathf.Min(1,(root.rect.width-32)/1416f));
            float width=240*scale, gap=12*scale;
            top.anchorMin=new Vector2(0,1);top.anchorMax=Vector2.one;top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);
            PlaceCounterPanel(timerPanel,width,0);
            PlaceCounterPanel(moneyPanel,width,0);
            moneyPanel.rectTransform.anchoredPosition=new Vector2(width+gap,0);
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
            HeaderDetail(modeLabel,0,headerHeight+4,24,18);
            modeLabel.color=SceneManager.GetActiveScene().name=="Kitchen"?new Color(1,.95f,.8f):DeliveryReadableStyle.Ink;
            top.sizeDelta=new Vector2(-32,headerHeight+(modeLabel.gameObject.activeSelf?28:0));
            FitCounterValue(status);FitCounterValue(walletValue);
        }
        static float PanelHeight(Image image,float width) => image.sprite==null?width*576/2121:width*image.sprite.rect.height/image.sprite.rect.width;
        static void PlaceCounterPanel(Image image,float width,float offset)
        {
            var rect=image.rectTransform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(0,-offset);rect.sizeDelta=new Vector2(width,PanelHeight(image,width));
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
            stageSummary.text=tutorial?$"STAGE {session.ChapterNumber} · 튜토리얼":$"STAGE {session.ChapterNumber}   수익 {session.ChapterRevenue:N0} / {session.CurrentRules.RevenueTarget:N0}원";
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
            orderBoard=ordersPanel.AddComponent<Stage1OrderBoard>();orderBoard.Initialize(run,ordersText,ordersClose);
            BindDisplayFlow();
            travel.onClick.AddListener(()=>run.Travel(SceneManager.GetActiveScene().name=="Kitchen"?run.DeliveryScene:"Kitchen"));
            clear.onClick.AddListener(()=>run.Clear());orders.onClick.AddListener(()=>ordersPanel.SetActive(!ordersPanel.activeSelf));
            retry.onClick.AddListener(run.Retry);resume.onClick.AddListener(()=>Flow.Instance.SetPaused(false));
            menu.onClick.AddListener(()=>Flow.Instance.ReturnToMenu());ordersClose.onClick.AddListener(CloseOrders);
        }
        /// <summary>씬 전환/닫기 버튼에서 호출. 주문 조회는 시간을 멈추지 않으며 이전 정지 토큰도 해제한다.</summary>
        public void CloseOrders() {ordersPanel.SetActive(false);if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);}
        /// <summary>첫 주문 확인 연결에서 호출. 현재 주문을 기존 전체 주문 창에 표시하며 조회 중 영업 시간은 흐른다.</summary>
        public void OpenOrders() {ordersPanel.SetActive(true);}
        void Update()
        {
            RefreshVisibility();
            if(run==null || run.Batch==null)return;
            var f=Flow.Instance;var s=f.Session;
            bool playing=s.State==SessionState.Playing;
            if(!playing)CloseOrders();
            if(playing && ordersPanel.activeSelf && !s.IsPaused && UnityEngine.InputSystem.Keyboard.current!=null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) {
                f.ConsumePauseShortcut();CloseOrders();
            }
            bool kitchen=SceneManager.GetActiveScene().name=="Kitchen";
            bool apartment=SceneManager.GetActiveScene().name.StartsWith("Stage1_Delivery") || (run.IsTutorial && SceneManager.GetActiveScene().name==run.DeliveryScene);
            if(HasCounterPanels) {
                if(displayFlow!=f)BindDisplayFlow();
                RefreshCounters();
            }
            else {
                int seconds=(int)Math.Ceiling(s.RemainingSeconds);
                status.text=$"STAGE 1   {seconds/60:00}:{seconds%60:00}   수익 {s.ChapterRevenue:N0} / {s.CurrentRules.RevenueTarget:N0}원   보유 {s.Wallet:N0}원";
                if(run.IsTutorial) {
                    int elapsed=(int)s.ElapsedSeconds;
                    status.text=$"STAGE 0   튜토리얼   경과 {elapsed/60:00}:{elapsed%60:00}";
                }
                if(!run.IsTutorial && SceneManager.GetActiveScene().name=="Making_Burger")
                    status.text=$"STAGE 1   {seconds/60:00}:{seconds%60:00}   수익 {s.ChapterRevenue:N0} / {s.CurrentRules.RevenueTarget:N0}원";
            }
            modeLabel.text=run.practiceMode?"배달 연습 모드 · 연습용 봉투 사용":"조리·포장한 음식을 골라 요청대로 배달하세요.";
            if(run.IsTutorial)modeLabel.text="직접 조리·포장한 음식을 튜토리얼 주택에 정확히 배달하세요.";
            travelLabel.text=apartment?"가게로 돌아가기":"배달 시작";
            bool assembly=AssemblyOpen;
            travel.gameObject.SetActive(!assembly);
            clear.gameObject.SetActive(!assembly && !run.IsTutorial);
            travel.interactable=playing && f.CanAcceptActions && (apartment || kitchen);
            clear.interactable=!run.IsTutorial && playing && f.CanAcceptActions && s.ChapterRevenue>=s.CurrentRules.RevenueTarget;
            orders.interactable=playing && f.CanAcceptActions;
            pausePanel.SetActive(playing && s.IsPaused);
            resultPanel.SetActive(s.State==SessionState.Result);
            if(delivery==null)delivery=UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();
            var tutorial=run.IsTutorial?UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>():null;
            bool tutorialModal=tutorial!=null && (tutorial.ReceiptOpen || tutorial.view.window.activeSelf || tutorial.LastResult!=null);
            if(navigation!=null)navigation.SetActive(playing && !s.IsPaused && !ordersPanel.activeSelf && !tutorialModal && (delivery==null || !delivery.IsModalOpen));
            if(s.LastResult!=null) {
                var r=s.LastResult;resultImage.sprite=r.Passed?passed:failed;
                targetValue.text=$"{r.RevenueTarget:N0}원";revenueValue.text=$"{r.NetRevenue:N0}원";completedValue.text=$"{r.CompletedOrders}건";
                targetValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?63:84);
                revenueValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?-5:15);
                completedValue.rectTransform.anchoredPosition=new Vector2(130,r.Passed?-76:-55);
                resultText.rectTransform.anchoredPosition=new Vector2(0,r.Passed?-143:-137);
                resultText.text=$"보유 {r.WalletAtFinish:N0}원\n"+(r.Passed?"STAGE 2가 해금되었습니다.":"STAGE 1에 다시 도전하세요.");
                retry.gameObject.SetActive(!r.Passed);
                menu.GetComponent<RectTransform>().anchoredPosition=new Vector2(r.Passed?0:125,-220);
            }
            if(ordersPanel.activeSelf) {
                orderBoard.Refresh();
                ordersText.text=string.Join("\n\n",run.Batch.OrderIds.Select((id,i)=>{
                    var o=run.Batch.Delivery.ReadOrder(id);
                    string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:o.destinationId+"호";
                    string price=run.IsTutorial?"튜토리얼 주문":$"{o.displayPrice:N0}원";
                    return $"{i+1}. {destination} · {(run.Batch.Delivery.IsCompleted(id)?"완료":"미완료")} · {price}\n{o.requestText}\n{DeliveryJudge.Describe(o.expected)}";
                }))+"\n\n보유 봉투 "+run.Batch.Delivery.BagCount+"개";
            }
            f.SetBusinessClockSuspended(this,false);
        }
        void OnDisable()
        {
            if(displayFlow!=null)displayFlow.Changed-=RefreshCounters;
            displayFlow=null;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
        }
    }
}
