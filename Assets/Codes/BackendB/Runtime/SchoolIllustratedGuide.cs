using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>기존 학교 설명 패널에 그림 카드만 배치한다. 시계 잠금/확인 처리는 원래 컨트롤러를 사용한다.</summary>
    internal static class SchoolIllustratedGuide
    {
        public static void Build(RectTransform panel,bool cooking,Button confirm)
        {
            panel.sizeDelta=new Vector2(960,552);
            foreach(var name in new[]{"Title","Instructions"}){var old=panel.Find(name);if(old!=null)old.gameObject.SetActive(false);}
            var art=SchoolGuideArt.Load();var ui=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            Label(panel,"IllustratedTitle",cooking?"학교 주문 준비하기":"학교에서 배달하기",new Vector2(0,224),new Vector2(900,46),30);
            for(int i=0;i<3;i++) {
                var card=Node(panel,"GuideCard"+i,new Vector2((i-1)*300,28),new Vector2(282,326));
                card.gameObject.AddComponent<Image>().color=new Color(1,.93f,.75f);
                var heading=Label(card,"Heading","",new Vector2(0,126),new Vector2(266,42),23);
                var caption=Label(card,"Caption","",new Vector2(0,-103),new Vector2(258,92),21);
                if(cooking && i==0) {
                    heading.text="1  주문 확인";caption.text="음식·재료 옆 ×숫자 확인\n교환학생은 주문 문장 읽기";
                    Picture(card,"Receipt",ui?.receipt,new Vector2(-52,15),new Vector2(98,136));
                    Picture(card,"ExchangeStudent",Student(art,3),new Vector2(63,10),new Vector2(100,142));
                } else if(cooking && i==1) {
                    heading.text="2  음식 준비";caption.text="음료는 최대 2개\n감자튀김은 1개";
                    Picture(card,"Burger",ui?.Food("burger"),new Vector2(-84,20),new Vector2(68,68));
                    Picture(card,"DrinkOne",ui?.Food("cola"),new Vector2(-21,20),new Vector2(49,82));
                    Picture(card,"DrinkTwo",ui?.Food("zero-cola"),new Vector2(32,20),new Vector2(49,82));
                    Picture(card,"Fries",ui?.Food("fries"),new Vector2(91,20),new Vector2(58,76));
                } else if(cooking) {
                    heading.text="3  반 이름 메모";caption.text="포장대에서 C → 포장\n봉투에 배달할 반을 적어요";
                    Picture(card,"Bag",ui?.Food("bag"),new Vector2(-24,18),new Vector2(105,130));
                    var tag=Node(card,"ClassNote",new Vector2(55,6),new Vector2(104,45));tag.gameObject.AddComponent<Image>().color=new Color(1,.98f,.89f);
                    Label(tag,"Class","1-3반",Vector2.zero,new Vector2(100,42),22);
                } else if(i==0) {
                    heading.text="A / D  걷기";caption.text="빨간 경계에 닿으면 실패\n문 앞에서 미리 숨으세요";
                    Picture(card,"Teacher",art?.teacher,new Vector2(32,17),new Vector2(113,146));
                    var line=Node(card,"DangerRange",new Vector2(-43,-47),new Vector2(126,7));line.gameObject.AddComponent<Image>().color=new Color(1,.18f,.05f);
                    Label(card,"Arrow","◀",new Vector2(-110,-47),new Vector2(30,30),25).color=new Color(1,.18f,.05f);
                } else if(i==1) {
                    heading.text="C  숨기 / 나오기";caption.text="문 앞에서 바로 숨기\n선생님은 계속 순찰해요";
                    Picture(card,"Door",art?.door,new Vector2(0,13),new Vector2(126,154));
                    Label(card,"Hidden","숨어 있어요",new Vector2(0,-14),new Vector2(180,32),19).color=new Color(.1f,.4f,.3f);
                } else {
                    heading.text="F  배달 가방";caption.text="문 앞에서 학생에게 전달\n응대 중에도 발각돼요";
                    Picture(card,"Classroom",art?.classroom?.background,new Vector2(0,17),new Vector2(258,145));
                    Picture(card,"Student",Student(art,0),new Vector2(5,6),new Vector2(72,118));
                }
            }
            Label(panel,"GuideReminder",cooking?"왼쪽은 음식·재료 수량, 오른쪽은 배달·결제 요청 · 포장 중에도 시간은 흘러요":"응대 중 경고등: 노랑 5초 이내 / 빨강 3초 이내 · 거리 ÷ 선생님 속도 기준",new Vector2(0,-168),new Vector2(904,38),20);
            Place((RectTransform)confirm.transform,new Vector2(0,-222),new Vector2(370,52));
            confirm.GetComponentInChildren<Text>().text=cooking?"알겠어요 · 주문 확인":"알겠어요 · 배달 시작";
        }
        public static void Fit(RectTransform panel)
        {
            var root=(RectTransform)panel.GetComponentInParent<Canvas>().transform;
            panel.localScale=Vector3.one*Mathf.Min(1,(root.rect.width-28)/960,(root.rect.height-28)/552);
        }
        static Sprite Student(SchoolGuideArt art,int index)
        {var customers=art?.classroom?.customers;return customers!=null && index<customers.Length && customers[index].poses.Length>0?customers[index].poses[0]:null;}
        internal static Image Picture(Transform parent,string name,Sprite sprite,Vector2 position,Vector2 size)
        {
            var image=Node(parent,name,position,size).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        static RectTransform Node(Transform parent,string name,Vector2 position,Vector2 size)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);Place(r,position,size);return r;}
        static void Place(RectTransform r,Vector2 p,Vector2 s){r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=p;r.sizeDelta=s;}
        static Text Label(Transform parent,string name,string caption,Vector2 position,Vector2 size,int font)
        {var text=Node(parent,name,position,size).gameObject.AddComponent<Text>();text.text=caption;DeliveryReadableStyle.TextStyle(text,font);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;}
    }
}
