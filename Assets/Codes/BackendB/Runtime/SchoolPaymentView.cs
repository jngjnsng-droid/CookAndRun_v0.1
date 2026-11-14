using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>학교 학생 응대 표시 담당. 기존 학생/문 연출 옆에 결제 선택과 거스름돈 조합만 표시한다.
    /// 주문/시간/재화는 변경하지 않으며 버튼 요청은 Stage1DeliveryController로 전달한다.</summary>
    public sealed class SchoolPaymentView : MonoBehaviour
    {
        Stage1DeliveryController owner;
        RectTransform panel;
        Text heading,details,total,message;
        GameObject choices,cash;
        public bool IsOpen => gameObject.activeSelf;
        public void Bind(Stage1DeliveryController controller)
        {
            owner=controller;panel=(RectTransform)transform;
            panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
            panel.sizeDelta=new Vector2(358,420);
            gameObject.AddComponent<Image>();DeliverySharedArtwork.Panel(gameObject);
            heading=Label(transform,"Heading",26,new Vector2(0,153),new Vector2(320,42));
            details=Label(transform,"Details",22,new Vector2(0,88),new Vector2(316,74));
            message=Label(transform,"Message",17,new Vector2(0,-160),new Vector2(318,50));
            choices=Group("PaymentChoices");cash=Group("CashInput");
            var ui=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            PaymentButton("Prepaid","F  봉투 건네기",20,ui?.Food("bag"),owner.Confirm);
            Button(choices.transform,"Back","봉투 다시 선택",new Vector2(0,-54),new Vector2(308,40),owner.OpenBag);
            Button(choices.transform,"Close","응대 취소",new Vector2(0,-119),new Vector2(308,40),owner.Close);
            total=Label(cash.transform,"ChangeGiven",23,new Vector2(0,31),new Vector2(320,42));
            int[] amounts={1000,5000,10000};
            for(int i=0;i<3;i++) {int amount=amounts[i];Button(cash.transform,"Add"+amount,$"+{amount:N0}원",new Vector2((i-1)*108,-17),new Vector2(104,46),()=>owner.AddSchoolChange(amount));}
            Button(cash.transform,"Reset","다시 계산",new Vector2(-81,-67),new Vector2(156,40),()=>owner.AddSchoolChange(0));
            Button(cash.transform,"Back","봉투 다시 선택",new Vector2(81,-67),new Vector2(156,40),owner.OpenBag);
            Button(cash.transform,"Confirm","거스름돈 주고 전달",new Vector2(0,-112),new Vector2(320,44),owner.Confirm);
            SchoolIllustratedGuide.Picture(transform,"CashIcon",SchoolGuideArt.Load().cash,new Vector2(-128,153),new Vector2(40,36));
            heading.rectTransform.anchoredPosition=new Vector2(20,153);heading.rectTransform.sizeDelta=new Vector2(250,42);
            Hide();
        }
        public void ShowChoice()
        {
            gameObject.SetActive(true);transform.SetAsLastSibling();choices.SetActive(true);cash.SetActive(false);
            heading.text="선결제 전달";details.text="선택한 봉투를\n학생에게 건네주세요.";message.text="시간과 선생님 순찰은 계속돼요.\n오른쪽 위 경고등을 확인하세요.";
        }
        public void ShowCash(DeliveryOrder order,int change)
        {
            gameObject.SetActive(true);transform.SetAsLastSibling();choices.SetActive(false);cash.SetActive(true);
            heading.text="현금 결제";details.text=$"주문 금액  {order.displayPrice:N0}원\n받은 돈  {order.cashReceived:N0}원";
            UpdateCash(change);
        }
        public void UpdateCash(int change)
        {
            total.text=$"거슬러 줄 돈  {change:N0}원";message.text="버튼으로 금액을 더하세요.\n거스름돈이 틀리면 30% 감액돼요.";
        }
        public void ShowMessage(string value) {message.text=value;}
        public void Hide() {gameObject.SetActive(false);}
        void LateUpdate()
        {
            var area=((RectTransform)transform.parent).rect;
            float scale=Mathf.Min(1,area.width/1280f,area.height/720f);
            panel.localScale=Vector3.one*scale;
            panel.anchoredPosition=new Vector2(area.xMax-(24+panel.rect.width*.5f)*scale,-30*scale);
        }
        GameObject Group(string name)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(transform,false);
            var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=panel.sizeDelta;return go;
        }
        void PaymentButton(string name,string caption,float y,Sprite icon,System.Action action)
        {
            var b=DeliveryReadableStyle.CreateButton(choices.transform,name,caption);
            Place((RectTransform)b.transform,new Vector2(0,y),new Vector2(308,66));
            DeliverySharedArtwork.Action(b,"봉투 건네기",icon,SchoolGuideArt.Load().keyF);
            b.onClick.AddListener(()=>action());
        }
        static Text Label(Transform parent,string name,int size,Vector2 position,Vector2 dimensions)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var text=go.GetComponent<Text>();DeliveryReadableStyle.TextStyle(text,size);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            Place(text.rectTransform,position,dimensions);return text;
        }
        static void Button(Transform parent,string name,string caption,Vector2 position,Vector2 dimensions,System.Action action)
        {
            var b=DeliveryReadableStyle.CreateButton(parent,name,caption);Place((RectTransform)b.transform,position,dimensions);b.onClick.AddListener(()=>action());
            DeliverySharedArtwork.Button(b,name=="Confirm");
            var label=b.GetComponentInChildren<Text>();label.fontSize=dimensions.x<120?16:dimensions.x<170?18:20;
        }
        static void Place(RectTransform r,Vector2 position,Vector2 dimensions)
        {r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=dimensions;}
    }
}
