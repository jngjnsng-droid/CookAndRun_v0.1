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
        Stage1Run run;
        Stage1DeliveryController delivery;
        RectTransform kitchenInventory, burgerFinish;
        readonly Vector3[] reservedCorners=new Vector3[4];
        void LateUpdate() {RefreshResponsiveLayout();}
        /// <summary>화면 표시 담당: 해상도/Free Aspect 변경 시 상단·하단 여백과 모달 배율만 갱신한다.
        /// Canvas 루트나 주인공/맵 Scale은 변경하지 않는다. 시간·돈·주문 상태에는 영향이 없다.</summary>
        public void RefreshResponsiveLayout()
        {
            var root=(RectTransform)transform;
            float width=root.rect.width,height=root.rect.height;
            if(width<1 || height<1)return;
            var top=(RectTransform)status.transform.parent;
            bool kitchen=SceneManager.GetActiveScene().name=="Kitchen";
            bool assembly=SceneManager.GetActiveScene().name=="Making_Burger";
            top.anchorMin=new Vector2(0,1);top.anchorMax=new Vector2(1,1);top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);top.sizeDelta=new Vector2(-32,72);
            TopText(status,6,32,26);TopText(modeLabel,40,24,18);
            modeLabel.gameObject.SetActive(!assembly);
            if(run!=null && run.IsTutorial && SceneManager.GetActiveScene().name==run.DeliveryScene) {
                // 기존 튜토리얼 영수증/미니맵을 이동시키지 않고 그 실제 아래쪽에 공통 시간을 표시한다.
                float offset=12;
                var tutorial=UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>();
                if(tutorial!=null)offset=Mathf.Max(offset,height*.5f-InHudSpace(tutorial.view.receiptButton.GetComponent<RectTransform>(),root).yMin+12);
                var minimap=UnityEngine.Object.FindFirstObjectByType<DeliveryMinimap>();
                if(minimap!=null && minimap.panel!=null)offset=Mathf.Max(offset,height*.5f-InHudSpace(minimap.panel,root).yMin+12);
                top.anchoredPosition=new Vector2(0,-offset);
            }
            if(assembly) {
                if(burgerFinish==null)burgerFinish=GameObject.Find("Finish_Making_Burger_UI")?.transform as RectTransform;
                float available=width*.5f;
                if(burgerFinish!=null)available=Mathf.Min(available,InHudSpace(burgerFinish,root).xMin+width*.5f-32);
                top.anchorMin=top.anchorMax=top.pivot=new Vector2(0,1);
                top.anchoredPosition=new Vector2(16,-12);top.sizeDelta=new Vector2(Mathf.Max(120,available),48);
                TopText(status,6,34,24);
            }
            if(navigation!=null) {
                var nav=(RectTransform)navigation.transform;
                nav.anchorMin=Vector2.zero;nav.anchorMax=new Vector2(1,0);nav.pivot=new Vector2(.5f,0);
                float bottom=12;
                if(kitchen) {
                    if(kitchenInventory==null)kitchenInventory=GameObject.Find("CookInven")?.transform as RectTransform;
                    // 별도 Canvas 배율도 고려해 실제 보관함 윗변보다 위에 배치한다. 요리 UI 자체는 이동하지 않는다.
                    if(kitchenInventory!=null)bottom=Mathf.Max(bottom,InHudSpace(kitchenInventory,root).yMax+height*.5f+12);
                }
                nav.anchoredPosition=new Vector2(0,bottom);nav.sizeDelta=new Vector2(0,56);
                var buttons=run!=null && run.IsTutorial?new[]{travel,orders}:new[]{travel,orders,clear};
                float buttonWidth=Mathf.Min(260,(width-56)/3);
                for(int i=0;i<buttons.Length;i++) {
                    var rect=(RectTransform)buttons[i].transform;
                    rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                    rect.anchoredPosition=new Vector2((i-(buttons.Length-1)*.5f)*(buttonWidth+12),0);rect.sizeDelta=new Vector2(buttonWidth,52);
                }
            }
            FitPanel(ordersPanel,760,610,width,height);FitPanel(resultPanel,610,620,width,height);FitPanel(pausePanel,440,220,width,height);
            if(delivery==null)delivery=UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();
            if(delivery!=null && delivery.selectedReceiptLabel!=null) {
                var label=delivery.selectedReceiptLabel;
                var rect=label.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;
                rect.anchoredPosition=new Vector2(-16,-98);rect.sizeDelta=new Vector2(Mathf.Min(560,Mathf.Max(100,((RectTransform)delivery.view.transform).rect.width-280)),36);
                label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=18;
                var background=delivery.view.transform.Find("선택 주문 배경") as RectTransform;
                if(background!=null) {background.anchorMin=background.anchorMax=background.pivot=Vector2.one;background.anchoredPosition=rect.anchoredPosition;background.sizeDelta=rect.sizeDelta;}
            }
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
            travel.onClick.AddListener(()=>run.Travel(SceneManager.GetActiveScene().name=="Kitchen"?run.DeliveryScene:"Kitchen"));
            clear.onClick.AddListener(()=>run.Clear());orders.onClick.AddListener(()=>ordersPanel.SetActive(!ordersPanel.activeSelf));
            retry.onClick.AddListener(run.Retry);resume.onClick.AddListener(()=>Flow.Instance.SetPaused(false));
            menu.onClick.AddListener(()=> { if(run.IsTutorial) Flow.Instance.ReturnToMenu(); else Flow.Instance.ReturnToStageSelection(); });
            menu.GetComponentInChildren<Text>(true).text=run.IsTutorial?"메인 메뉴":"스테이지 선택";ordersClose.onClick.AddListener(CloseOrders);
        }
        /// <summary>씬 전환/닫기 버튼에서 호출. 주문 조회는 시간을 멈추지 않으며 이전 정지 토큰도 해제한다.</summary>
        public void CloseOrders() {ordersPanel.SetActive(false);if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);}
        /// <summary>첫 주문 확인 연결에서 호출. 현재 주문을 기존 전체 주문 창에 표시하며 조회 중 영업 시간은 흐른다.</summary>
        public void OpenOrders() {ordersPanel.SetActive(true);}
        void Update()
        {
            if(run==null || run.Batch==null)return;
            var f=Flow.Instance;var s=f.Session;
            bool playing=s.State==SessionState.Playing;
            if(!playing)CloseOrders();
            if(playing && ordersPanel.activeSelf && !s.IsPaused && UnityEngine.InputSystem.Keyboard.current!=null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame && !f.PauseShortcutConsumedThisFrame) {
                f.ConsumePauseShortcut();CloseOrders();
            }
            var canvas=GetComponent<Canvas>();
            if(canvas!=null)canvas.enabled=!f.IsSwitchingScene && s.LoadingDepth==0 && SceneManager.GetActiveScene().name!="MainPlay";
            bool kitchen=SceneManager.GetActiveScene().name=="Kitchen";
            bool apartment=SceneManager.GetActiveScene().name.StartsWith("Stage1_Delivery") || (run.IsTutorial && SceneManager.GetActiveScene().name==run.DeliveryScene);
            int seconds=(int)Math.Ceiling(s.RemainingSeconds);
            status.text=$"STAGE 1   {seconds/60:00}:{seconds%60:00}   수익 {s.ChapterRevenue:N0} / {s.CurrentRules.RevenueTarget:N0}원   보유 {s.Wallet:N0}원";
            if(run.IsTutorial) {
                int elapsed=(int)s.ElapsedSeconds;
                status.text=$"STAGE 0   튜토리얼   경과 {elapsed/60:00}:{elapsed%60:00}";
            }
            if(!run.IsTutorial && SceneManager.GetActiveScene().name=="Making_Burger")
                status.text=$"STAGE 1   {seconds/60:00}:{seconds%60:00}   수익 {s.ChapterRevenue:N0} / {s.CurrentRules.RevenueTarget:N0}원";
            modeLabel.text=run.practiceMode?"배달 연습 모드 · 연습용 봉투 사용":"조리·포장한 음식을 골라 요청대로 배달하세요.";
            if(run.IsTutorial)modeLabel.text="직접 조리·포장한 음식을 튜토리얼 주택에 정확히 배달하세요.";
            travelLabel.text=apartment?"가게로 돌아가기":run.IsTutorial?"튜토리얼로 배달":"아파트로 배달";
            clear.gameObject.SetActive(!run.IsTutorial);
            travel.interactable=playing && f.CanAcceptActions && (apartment || kitchen);
            clear.interactable=!run.IsTutorial && playing && f.CanAcceptActions && s.ChapterRevenue>=s.CurrentRules.RevenueTarget;
            orders.interactable=playing && f.CanAcceptActions;
            pausePanel.SetActive(playing && s.IsPaused && !f.IsSystemMenuOpen);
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
                ordersText.text=string.Join("\n\n",run.Batch.OrderIds.Select((id,i)=>{
                    var o=run.Batch.Delivery.ReadOrder(id);
                    string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:o.destinationId+"호";
                    string price=run.IsTutorial?"튜토리얼 주문":$"{o.displayPrice:N0}원";
                    return $"{i+1}. {destination} · {(run.Batch.Delivery.IsCompleted(id)?"완료":"미완료")} · {price}\n{o.requestText}\n{DeliveryJudge.Describe(o.expected)}";
                }))+"\n\n보유 봉투 "+run.Batch.Delivery.BagCount+"개";
            }
            f.SetBusinessClockSuspended(this,false);
        }
        void OnDisable() {if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);}
    }
}
