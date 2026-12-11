using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>학교 학생 응대 표시 담당. 기존 학생/문 연출 옆에 결제 선택과 거스름돈 조합만 표시한다.
    /// 주문/시간/재화는 변경하지 않으며 버튼 요청은 Stage1DeliveryController로 전달한다.</summary>
    public sealed class SchoolPaymentView : MonoBehaviour
    {
        RectTransform panel;
        bool studio;
        Text heading,details,total,message;
        GameObject choices,cash;
        readonly DeliveryKeyboardFocus keyboardFocus = new DeliveryKeyboardFocus();
        public bool IsOpen => gameObject.activeSelf;
        public void Bind(Stage1DeliveryController controller)
        {
            Bind(controller.Confirm,controller.OpenBag,controller.Close,amount=>controller.AddSchoolChange(amount),false,controller.firstPerson.npc.rectTransform);
        }
        RectTransform portrait, request;
        // 같은 선결제/거스름돈 패널에서 학교와 결승이 각각 자기 주문을 확정한다.
        internal void Bind(System.Action confirm,System.Action back,System.Action close,System.Action<int> adjust,bool studioDelivery,RectTransform portraitArea,RectTransform requestCard=null)
        {
            studio=studioDelivery;panel=(RectTransform)transform;
            portrait=portraitArea;request=requestCard;
            panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
            panel.sizeDelta=new Vector2(358,420);
            gameObject.AddComponent<Image>();DeliverySharedArtwork.Panel(gameObject);
            heading=Label(transform,"Heading",26,new Vector2(0,153),new Vector2(320,42));
            details=Label(transform,"Details",22,new Vector2(0,88),new Vector2(316,74));
            message=Label(transform,"Message",17,new Vector2(0,-177),new Vector2(318,43));
            choices=Group("PaymentChoices");cash=Group("CashInput");
            var ui=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            const float actionY=-126;
            var prepaid=Button(choices.transform,"Prepaid",DeliverySharedArtwork.ConfirmDelivery,Vector2.zero,new Vector2(154,48),confirm);
            DeliverySharedArtwork.PlaceFinalAction(prepaid,true,actionY);
            DeliverySharedArtwork.Action(prepaid,DeliverySharedArtwork.ConfirmDelivery,ui?.Food("bag"),SchoolGuideArt.Load().keyF,compact:true);
            prepaid.GetComponentInChildren<Text>().fontSize=18;
            DeliverySharedArtwork.PlaceFinalAction(Button(choices.transform,"Back",DeliverySharedArtwork.ReselectBag,Vector2.zero,new Vector2(154,48),back),false,actionY);
            Button(choices.transform,"Close",DeliverySharedArtwork.BackToCorridor,new Vector2(0,-65),new Vector2(308,40),close);
            total=Label(cash.transform,"ChangeGiven",23,new Vector2(0,31),new Vector2(320,42));
            total.fontStyle=FontStyle.Bold;
            total.color=new Color(.14f,.32f,.22f);
            int[] amounts={1000,5000,10000};
            for(int i=0;i<3;i++) {int amount=amounts[i];Button(cash.transform,"Add"+amount,$"+{amount:N0}원",new Vector2((i-1)*108,-17),new Vector2(104,46),()=>adjust(amount));}
            Button(cash.transform,"Reset","다시 계산",new Vector2(0,-67),new Vector2(308,40),()=>adjust(0));
            DeliverySharedArtwork.PlaceFinalAction(Button(cash.transform,"Back",DeliverySharedArtwork.ReselectBag,Vector2.zero,new Vector2(154,48),back),false,actionY);
            var giveChange=Button(cash.transform,"Confirm","거스름돈 주고 전달",Vector2.zero,new Vector2(154,48),confirm);
            DeliverySharedArtwork.PlaceFinalAction(giveChange,true,actionY);
            // 공용 확정 버튼(154×48) 안에 두 줄 문구가 잘리지 않도록 글자만 한 단계 줄인다.
            giveChange.GetComponentInChildren<Text>().resizeTextMaxSize=16;
            SchoolIllustratedGuide.Picture(transform,"CashIcon",SchoolGuideArt.Load().cash,new Vector2(-128,153),new Vector2(40,36));
            heading.rectTransform.anchoredPosition=new Vector2(20,153);heading.rectTransform.sizeDelta=new Vector2(250,42);
            if (studio)
            {
                StudioFirstPersonHandOff.DarkPanel(panel);
                foreach (var button in GetComponentsInChildren<Button>(true)) StudioFirstPersonHandOff.DarkButton(button);
                foreach (var label in GetComponentsInChildren<Text>(true)) label.color=StudioFirstPersonHandOff.Ivory;
                heading.color=StudioFirstPersonHandOff.Gold;
                total.color=StudioFirstPersonHandOff.Gold;
            }
            Hide();
        }
        public void ShowChoice()
        {
            keyboardFocus.Clear();
            gameObject.SetActive(true);transform.SetAsLastSibling();choices.SetActive(true);cash.SetActive(false);
            heading.text="선결제 전달";
            details.text=studio?"선택한 봉투를 손님에게 건네주세요.":"선택한 봉투를\n학생에게 건네주세요.";
            message.text=studio?"다른 주문을 건네면 패배해요.":"시간과 선생님 순찰은 계속돼요.\n오른쪽 위 경고등을 확인하세요.";
        }
        public void ShowCash(DeliveryOrder order,int change)
        {
            keyboardFocus.Clear();
            gameObject.SetActive(true);transform.SetAsLastSibling();choices.SetActive(false);cash.SetActive(true);
            heading.text="현금 결제";details.text=$"주문 금액  {order.displayPrice:N0}원\n받은 돈  {order.cashReceived:N0}원";
            UpdateCash(change);
        }
        // 선결제한 VIP에게 현금 수령으로 건네려는 경우. 복귀해 방식을 바꾸거나 그대로 전달을 확정할 수 있다.
        internal void ShowUnpaidCashChoice()
        {
            ShowChoice();heading.text="현금 받고 전달";
            details.text="손님이 현금을 내지 않았어요.";message.text="봉투를 건네면 결제 방식이 확정돼요.";
        }
        public void UpdateCash(int change)
        {
            total.text=$"입력한 거스름돈  {change:N0}원";
            message.text=studio?"버튼으로 금액을 더하세요.\n거스름돈이 틀리면 패배해요.":"버튼으로 금액을 더하세요.\n거스름돈이 틀리면 30% 감액돼요.";
        }
        public void ShowMessage(string value) {message.text=value;}
        public void Hide() {gameObject.SetActive(false);}
        internal bool ReadKeyboardActions()
        {
            if (!IsOpen) return false;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (choices.activeSelf && keyboard?.fKey.wasPressedThisFrame == true && !keyboardFocus.HasFocusWithin(transform))
                return false; // 선결제 화면의 기존 F 확정은 방향키로 버튼을 가리키기 전까지 유지한다.
            return keyboardFocus.Read(GetComponentsInChildren<Button>());
        }
        void LateUpdate()
        {
            var root=(RectTransform)transform.parent;
            var area=root.rect;
            float scale=Mathf.Min(1,area.width/1280f,area.height/720f);
            panel.localScale=Vector3.one*scale;
            // 문이나 인물이 중앙에 있으면 좌우 여백을 쓴다. 결승 우측 게이지 자리도 확보한다.
            var obstacles=DeliveryUiLayout.HudObstacles(root,panel);
            DeliveryUiLayout.Reserve(obstacles,portrait,root,14);
            DeliveryUiLayout.Reserve(obstacles,request,root,14);
            if(studio)area.xMax-=84*scale;
            var size=panel.rect.size*scale;
            panel.anchoredPosition=DeliveryUiLayout.Place(area,size,new Vector2(root.rect.center.x,area.yMin+16+size.y*.5f),obstacles);
        }
        GameObject Group(string name)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(transform,false);
            var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=panel.sizeDelta;return go;
        }
        static Text Label(Transform parent,string name,int size,Vector2 position,Vector2 dimensions)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var text=go.GetComponent<Text>();DeliveryReadableStyle.TextStyle(text,size);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            Place(text.rectTransform,position,dimensions);return text;
        }
        static Button Button(Transform parent,string name,string caption,Vector2 position,Vector2 dimensions,System.Action action)
        {
            var b=DeliveryReadableStyle.CreateButton(parent,name,caption);Place((RectTransform)b.transform,position,dimensions);b.onClick.AddListener(()=>action());
            DeliverySharedArtwork.Button(b,name=="Confirm");
            var label=b.GetComponentInChildren<Text>();label.resizeTextMaxSize=dimensions.x<120?16:dimensions.x<170?18:20;
            return b;
        }
        static void Place(RectTransform r,Vector2 position,Vector2 dimensions)
        {r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=dimensions;}
    }
}
