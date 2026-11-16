using System.Collections;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>3번 첫 주방 진입에서 주방/배달 규칙을 연속 안내하는 프론트. 두 페이지 확인 동안 A의 소유 로딩 토큰으로 시간과 조작을 보류한다.</summary>
    [DefaultExecutionOrder(500)]
    public sealed class Stage3RuleBriefing : MonoBehaviour
    {
        static Stage1Run seenRun;
        static int seenAttempt=-1;
        static bool briefingSeen;
        Stage1Run run;
        int token;
        bool holding,cooking;
        GameObject root;
        RectTransform panel;

        /// <summary>프론트/검증 조회: 규칙 카드가 표시 중인지 읽는다. 시간/주문/재화를 변경하지 않는다.</summary>
        public bool IsVisible => root!=null && root.activeSelf;
        /// <summary>프론트/검증 조회: 두 규칙 안내에 앞서 스테이지 이름을 표시하는 동안 true다. 입력/시계 잠금은 계속 유지한다.</summary>
        public bool IsShowingTitle { get; private set; }
        /// <summary>프론트/검증 조회: 현재 페이지가 주방 안내면 true, 배달 안내면 false. 두 페이지 모두 첫 주방에서 표시한다.</summary>
        public bool IsKitchen => cooking;
        /// <summary>확인 버튼 연결/검증용. 표시 생성 뒤 읽으며 클릭은 Confirm에 연결된다. 생성 전에는 null이다.</summary>
        public Button BeginButton { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSeen()
        {
            seenRun=null;seenAttempt=-1;briefingSeen=false;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded-=Loaded;
            SceneManager.sceneLoaded+=Loaded;
        }
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            var current=Stage1Run.Instance;
            if(current!=null && current.StageNumber!=3)return;
            if(scene.name!="Kitchen")return;
            foreach(var item in scene.GetRootGameObjects())
                if(item.GetComponentInChildren<Stage3RuleBriefing>(true)!=null)return;
            var host=new GameObject("Stage3RuleBriefing");
            SceneManager.MoveGameObjectToScene(host,scene);
            var guide=host.AddComponent<Stage3RuleBriefing>();
            guide.cooking=true;
            guide.TryHold();
        }
        bool TryHold()
        {
            if(holding)return true;
            run=Stage1Run.Instance;
            var flow=GameFlowController.Instance;
            if(run==null || run.StageNumber!=3 || run.Ended || flow==null || !flow.HasRun || flow.IsStage3OpeningPending || flow.Session.ChapterNumber!=3)return false;
            if(seenRun!=run || seenAttempt!=run.AttemptToken) {
                seenRun=run;seenAttempt=run.AttemptToken;briefingSeen=false;
            }
            if(briefingSeen)return false;
            token=GameplayLoadingBridge.Begin();holding=true;
            return true;
        }
        IEnumerator Start()
        {
            // 통합판 오프닝이 끝난 뒤 이름과 규칙을 안내한다. 먼저 로딩 토큰을 잡으면 오프닝과 서로 기다리게 된다.
            while(GameplayLoadingBridge.IsStage3OpeningPending)yield return null;
            // 기존 Run이 준비된 첫 주방에서 두 규칙 페이지를 같은 잠금 아래 표시한다.
            if(!TryHold()){Destroy(gameObject);yield break;}
            // 자신의 안내 토큰 하나만 남은 뒤 표시해 씬 페이드의 입력 차단과 겹치지 않게 한다.
            while(holding && (GameplayLoadingBridge.IsSceneSwitching || GameplayLoadingBridge.IsTransitionActive || GameFlowController.Instance.Session.LoadingDepth>1))yield return null;
            if(!holding || run==null || run.Ended)yield break;
            IsShowingTitle=true;
            try {
                if(run.hud!=null)yield return run.hud.PresentStage3Introduction();
            } finally { IsShowingTitle=false; }
            if(!holding || run==null || run.Ended || run.AttemptToken!=token)yield break;
            Build();
        }
        void Build()
        {
            root=new GameObject("Stage3RulesCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=280;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            var shade=Node(root.transform,"Shade",Vector2.zero,Vector2.zero);
            shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;
            shade.gameObject.AddComponent<Image>().color=new Color(0,0,0,.65f);
            BuildPage();
        }
        void BuildPage()
        {
            panel=Node(root.transform,"Stage3RulesCard",Vector2.zero,new Vector2(1200,660));
            panel.gameObject.AddComponent<Image>();DeliveryReadableStyle.FramePanel(panel.gameObject);
            Label(panel,"Title",cooking?"3스테이지 주문 준비하기":"3스테이지 배달하기",new Vector2(0,275),new Vector2(1120,54),36);
            var art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            for(int i=0;i<3;i++) {
                var card=Node(panel,"GuideCard"+i,new Vector2((i-1)*382,12),new Vector2(354,400));
                card.gameObject.AddComponent<Image>().color=new Color(1,.93f,.75f);
                if(cooking)DrawKitchen(card,i,art);else DrawDelivery(card,i,art);
            }
            Label(panel,"Reminder",cooking?"주문 3건 모두 정확히! 재료·조립 순서·배달 조건을 확인하세요":"주방에서 확인한 배달 조건을 기억해 주세요",new Vector2(0,-231),new Vector2(1140,40),23);
            BeginButton=DeliveryReadableStyle.CreateButton(panel,"Stage3RulesUnderstood",cooking?"다음 · 배달 안내":"알겠어요 · 3스테이지 시작");
            var button=(RectTransform)BeginButton.transform;button.anchorMin=button.anchorMax=button.pivot=Vector2.one*.5f;
            button.anchoredPosition=new Vector2(0,-288);button.sizeDelta=new Vector2(470,58);
            BeginButton.onClick.AddListener(Confirm);
            DeliveryReadableStyle.TextStyle(BeginButton.GetComponentInChildren<Text>(),25);
            Fit();
        }
        void DrawKitchen(RectTransform card,int index,DeliveryArtAssets art)
        {
            string[] headings={"1  조립 순서 확인","2  순서대로 쌓기","3  배달 조건 기억"};
            string[] captions={"주문서의 아래 → 위 순서를\n먼저 확인해요","재료와 쌓는 순서를 함께 맞춰\n적힌 순서대로 조립해요","벨·노크·전달 방법을 확인하고\n주방에서 미리 외워 두세요"};
            CardText(card,headings[index],captions[index]);
            if(index==0) {
                var receipt=Node(card,"OrderExample",new Vector2(0,26),new Vector2(306,158));
                receipt.gameObject.AddComponent<Image>().color=new Color(1,.98f,.89f);
                Label(receipt,"OrderHeading","조립 순서 예시 · 아래 → 위",new Vector2(0,52),new Vector2(294,30),19);
                string[] items={"bun","lettuce","patty","bun"};
                for(int i=0;i<items.Length;i++) {
                    Picture(receipt,"Ingredient"+i,art.Food(items[i]),new Vector2(-112+i*75,0),new Vector2(48,48));
                    if(i<3)Label(receipt,"Arrow"+i,"→",new Vector2(-75+i*75,0),new Vector2(24,28),23);
                }
            } else if(index==1) {
                Picture(card,"Burger",art.Food("burger"),new Vector2(65,28),new Vector2(138,138));
                string[] items={"bun","lettuce","patty","bun"};
                for(int i=0;i<items.Length;i++) {
                    Picture(card,"Stack"+i,art.Food(items[i]),new Vector2(-66,-42+i*40),new Vector2(50,34));
                    Label(card,"StackNumber"+i,(i+1).ToString(),new Vector2(-112,-42+i*40),new Vector2(30,32),20);
                }
            } else {
                DrawActions(card,art);
                Picture(card,"RememberBag",art.Food("bag"),new Vector2(0,-50),new Vector2(54,56));
            }
        }
        void DrawDelivery(RectTransform card,int index,DeliveryArtAssets art)
        {
            string[] headings={"1  배달 조건은 블러","2  외운 방법으로 전달","3  전달 전 확인"};
            string[] captions={"배달 화면에서는 조건이 흐려져\n읽을 수 없어요","기억한 벨·노크 조건과\n전달 방법에 맞게 행동해요","배달할 집과 봉투를 확인하고\n요청한 방법으로 전달해요"};
            CardText(card,headings[index],captions[index]);
            if(index==0) {
                var receipt=Node(card,"RequestPreview",new Vector2(0,25),new Vector2(308,166));
                receipt.gameObject.AddComponent<Image>().color=new Color(1,.98f,.89f);
                Label(receipt,"RequestTitle","주문 요청사항",new Vector2(0,58),new Vector2(290,28),20);
                Picture(receipt,"Food",art.Food("burger"),new Vector2(-104,-4),new Vector2(54,54));
                var conditions=Node(receipt,"ConditionExample",new Vector2(44,-6),new Vector2(192,86));
                Label(conditions,"Conditions","벨 금지\n노크 후 직접 전달",Vector2.zero,new Vector2(184,76),22);
                DeliveryConditionBlur.Apply(conditions);
            } else if(index==1) {
                DrawActions(card,art);
                Label(card,"Methods","문 앞에 두기 · 직접 전달",new Vector2(0,-47),new Vector2(320,40),21);
            } else {
                Picture(card,"DeliveryBag",art.Food("bag"),new Vector2(-28,28),new Vector2(130,144));
                Picture(card,"Check",art.Food("success"),new Vector2(85,27),new Vector2(64,64));
            }
        }
        static void DrawActions(Transform parent,DeliveryArtAssets art)
        {
            string[] labels={"벨","노크","전달"};
            for(int i=0;i<3;i++) {
                Picture(parent,"Action"+i,art.actions[i],new Vector2(-98+i*98,51),new Vector2(62,62));
                Label(parent,"ActionLabel"+i,labels[i],new Vector2(-98+i*98,3),new Vector2(88,32),21);
            }
        }
        static void CardText(Transform card,string title,string caption)
        {
            Label(card,"Heading",title,new Vector2(0,156),new Vector2(338,52),27);
            Label(card,"Caption",caption,new Vector2(0,-130),new Vector2(338,92),23);
        }
        /// <summary>프론트 버튼 요청: 첫 페이지는 배달 안내로 이동하고 마지막 페이지는 토큰을 해제한다. 주문창은 사용자가 직접 연다. 종료/다른 회차/시스템 메뉴 중은 무시한다.</summary>
        public void Confirm()
        {
            if(!IsVisible || run==null || run.Ended || run.AttemptToken!=token || GameplayLoadingBridge.IsSystemMenuOpen)return;
            if(cooking) {
                cooking=false;
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                BuildPage();
                return;
            }
            briefingSeen=true;
            root.SetActive(false);Release();
            run.hud?.CloseOrders();
        }
        void LateUpdate()
        {
            if(!IsVisible)return;
            if(run==null || run.Ended || run.AttemptToken!=token){root.SetActive(false);Release();return;}
            Fit();
        }
        void Fit()
        {
            var area=((RectTransform)root.transform).rect;
            panel.localScale=Vector3.one*Mathf.Min(1,(area.width-32)/1200,(area.height-32)/660);
        }
        void Release(){if(holding){holding=false;GameplayLoadingBridge.End(token);}}
        void OnDisable(){if(root!=null)root.SetActive(false);Release();}
        void OnDestroy(){Release();}
        static RectTransform Node(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        static Text Label(Transform parent,string name,string value,Vector2 position,Vector2 size,int font)
        {
            var text=Node(parent,name,position,size).gameObject.AddComponent<Text>();text.text=value;
            DeliveryReadableStyle.TextStyle(text,font);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;
        }
        static void Picture(Transform parent,string name,Sprite sprite,Vector2 position,Vector2 size)
        {
            var image=Node(parent,name,position,size).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
        }
    }
}
