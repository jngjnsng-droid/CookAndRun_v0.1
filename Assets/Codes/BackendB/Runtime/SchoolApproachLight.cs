using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>학교 문 앞 1인칭 화면 전용 경고등. F 진입부터 선택/확인/응대/내려놓기 동안 표시하며 판정/순찰/시계는 변경하지 않는다.</summary>
    public sealed class SchoolApproachLight : MonoBehaviour
    {
        internal const float NoticeSeconds = 7f, UrgentSeconds = 5f;
        internal const int ClearLevel = 0, NoticeLevel = 1, UrgentLevel = 2;
        RectTransform panel;
        Image lamp;
        Text caption;
        /// <summary>표시/검증 담당 읽기: 0 꺼짐, 1 노랑(7초 이내), 2 빨강(5초 이내). 숨겨진 때는 0이다.</summary>
        public int Level {get;private set;}
        public bool Visible => panel!=null && panel.gameObject.activeSelf;
        public RectTransform Panel => panel;
        /// <summary>학교 화면 생성 담당이 기존 배달 Canvas 아래에서 한 번 호출한다. 기존 프레임 안에 픽셀 경고등을 배치한다.</summary>
        public void Initialize()
        {
            panel=(RectTransform)transform;
            panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one;
            panel.sizeDelta=new Vector2(252,80);
            gameObject.AddComponent<Image>();DeliverySharedArtwork.Panel(gameObject);
            var group=gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
            var rim=Node("LampRim",new Vector2(-83,0),new Vector2(54,54)).gameObject.AddComponent<Image>();rim.color=new Color(.20f,.09f,.04f);
            lamp=Node("Lamp",new Vector2(-83,0),new Vector2(42,42)).gameObject.AddComponent<Image>();
            Label("Heading","선생님 접근",new Vector2(28,17),new Vector2(164,28),20);
            caption=Label("Warning","경고 없음",new Vector2(28,-14),new Vector2(164,29),20);
            foreach(var graphic in GetComponentsInChildren<Graphic>())graphic.raycastTarget=false;
            Refresh(false,float.PositiveInfinity);
        }
        /// <summary>학교 순찰 담당이 매 프레임 호출. visible은 문 앞 1인칭 화면 여부, seconds는 거리/속도 기준 초다.
        /// 7초 이하 노랑, 5초 이하 빨강이며 7초를 넘으면 꺼진다. 시간/정산 변경이나 이벤트 구독은 없다.</summary>
        public void Refresh(bool visible,float seconds)
        {
            gameObject.SetActive(visible);
            Level=visible?LevelAt(seconds):ClearLevel;
            lamp.color=Level==UrgentLevel?new Color(1,.12f,.06f):Level==NoticeLevel?new Color(1,.78f,.03f):new Color(.35f,.32f,.25f);
            caption.text=Level==UrgentLevel?"5초 이내!":Level==NoticeLevel?"7초 이내":"경고 없음";
            caption.color=Level==UrgentLevel?new Color(.72f,.10f,.04f):new Color(.25f,.14f,.05f);
            if(!visible)return;
            RefreshLayout();
            transform.SetAsLastSibling();
        }
        void RefreshLayout()
        {
            var area=((RectTransform)transform.parent).rect;float scale=Mathf.Min(1,area.width/1280f,area.height/720f);
            panel.localScale=Vector3.one*scale;panel.anchoredPosition=new Vector2(-20,-20)*scale;
        }
        internal static int LevelAt(float seconds) =>
            float.IsNaN(seconds) || seconds>NoticeSeconds?ClearLevel:seconds<=UrgentSeconds?UrgentLevel:NoticeLevel;
        RectTransform Node(string name,Vector2 position,Vector2 size)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(transform,false);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=size;return r;
        }
        Text Label(string name,string text,Vector2 position,Vector2 size,int font)
        {
            var label=Node(name,position,size).gameObject.AddComponent<Text>();DeliveryReadableStyle.TextStyle(label,font);
            label.text=text;label.alignment=TextAnchor.MiddleCenter;return label;
        }
    }
}
