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
        void LateUpdate() {RefreshResponsiveLayout();}
        /// <summary>화면 표시 담당: 해상도/Free Aspect 변경 시 상단·하단 여백과 모달 배율만 갱신한다.
        /// Canvas 루트나 주인공/맵 Scale은 변경하지 않는다. 시간·돈·주문 상태에는 영향이 없다.</summary>
        public void RefreshResponsiveLayout()
        {
            var root=(RectTransform)transform;
            float width=root.rect.width,height=root.rect.height;
            if(width<1 || height<1)return;
            var top=(RectTransform)status.transform.parent;
            top.anchorMin=new Vector2(0,1);top.anchorMax=new Vector2(1,1);top.pivot=new Vector2(.5f,1);
            top.anchoredPosition=new Vector2(0,-12);top.sizeDelta=new Vector2(-32,72);
            TopText(status,6,32,26);TopText(modeLabel,40,24,18);
            if(navigation!=null) {
                var nav=(RectTransform)navigation.transform;
                nav.anchorMin=Vector2.zero;nav.anchorMax=new Vector2(1,0);nav.pivot=new Vector2(.5f,0);
                nav.anchoredPosition=new Vector2(0,12);nav.sizeDelta=new Vector2(0,56);
                var buttons=new[]{travel,orders,clear};
                float buttonWidth=Mathf.Min(260,(width-56)/3);
                for(int i=0;i<buttons.Length;i++) {
                    var rect=(RectTransform)buttons[i].transform;
                    rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                    rect.anchoredPosition=new Vector2((i-1)*(buttonWidth+12),0);rect.sizeDelta=new Vector2(buttonWidth,52);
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
            travel.onClick.AddListener(()=>run.Travel(SceneManager.GetActiveScene().name=="Kitchen"?"Stage1_Delivery":"Kitchen"));
            clear.onClick.AddListener(()=>run.Clear());orders.onClick.AddListener(()=>ordersPanel.SetActive(!ordersPanel.activeSelf));
            retry.onClick.AddListener(run.Retry);resume.onClick.AddListener(()=>Flow.Instance.SetPaused(false));
            menu.onClick.AddListener(()=>Flow.Instance.ReturnToMenu());ordersClose.onClick.AddListener(CloseOrders);
        }
        /// <summary>씬 전환/닫기 버튼에서 호출. 주문 조회는 시간을 멈추지 않으며 이전 정지 토큰도 해제한다.</summary>
        public void CloseOrders() {ordersPanel.SetActive(false);if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);}
        void Update()
        {
            if(run==null || run.Batch==null)return;
            var f=Flow.Instance;var s=f.Session;
            bool playing=s.State==SessionState.Playing;
            if(!playing)CloseOrders();
            if(playing && ordersPanel.activeSelf && !s.IsPaused && UnityEngine.InputSystem.Keyboard.current!=null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) {
                f.ConsumePauseShortcut();CloseOrders();
            }
            bool apartment=SceneManager.GetActiveScene().name.StartsWith("Stage1_Delivery");
            int seconds=(int)Math.Ceiling(s.RemainingSeconds);
            status.text=$"STAGE 1   {seconds/60:00}:{seconds%60:00}   수익 {s.ChapterRevenue:N0} / {s.CurrentRules.RevenueTarget:N0}원   보유 {s.Wallet:N0}원";
            modeLabel.text=run.practiceMode?"배달 연습 모드 · 연습용 봉투 사용":"조리·포장한 음식을 골라 요청대로 배달하세요.";
            travelLabel.text=apartment?"가게로 돌아가기":"아파트로 배달";
            travel.interactable=playing && f.CanAcceptActions;
            clear.interactable=playing && f.CanAcceptActions && s.ChapterRevenue>=s.CurrentRules.RevenueTarget;
            orders.interactable=playing && !s.IsPaused;
            pausePanel.SetActive(playing && s.IsPaused);
            resultPanel.SetActive(s.State==SessionState.Result);
            if(delivery==null)delivery=UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();
            if(navigation!=null)navigation.SetActive(playing && !s.IsPaused && !ordersPanel.activeSelf && (delivery==null || !delivery.IsModalOpen));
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
                    return $"{i+1}. {o.destinationId}호 · {(run.Batch.Delivery.IsCompleted(id)?"완료":"미완료")} · {o.displayPrice:N0}원\n{o.requestText}\n{DeliveryJudge.Describe(o.expected)}";
                }))+"\n\n보유 봉투 "+run.Batch.Delivery.BagCount+"개";
            }
            f.SetBusinessClockSuspended(this,false);
        }
        void OnDisable() {if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);}
    }
}
