using System.Collections;
using CookAndRun.Audio;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>학교 조리 설명 프론트. 오프닝 뒤 한 번만 표시하며 A의 소유 로딩 토큰으로 시간/입력을 함께 보류한다.</summary>
    public sealed class SchoolCookingBriefing : MonoBehaviour
    {
        GameObject root;RectTransform panel;Stage1Run run;int token;bool holding;
        /// <summary>안내/검증 담당이 읽는 표시 상태. 숨김/다른 회차에서는 false다.</summary>
        public bool IsVisible => root!=null && root.activeSelf;
        /// <summary>프론트 확인 버튼. 설명 표시 후 연결되며 클릭은 Confirm 한 경로만 사용한다.</summary>
        public Button BeginButton {get;private set;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() {SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode) {
            if(scene.name=="Kitchen")new GameObject("SchoolCookingBriefing").AddComponent<SchoolCookingBriefing>();
        }
        IEnumerator Start() {
            yield return null;run=Stage1Run.Instance;
            if(run==null || !run.IsSchool || run.SchoolCookingBriefingSeen){Destroy(gameObject);yield break;}
            var flow=GameFlowController.Instance;
            while(run!=null && !run.Ended && (flow.IsStage2OpeningPending || !flow.CanAcceptActions || GameplayLoadingBridge.IsTransitionActive))yield return null;
            if(run==null || run.Ended || run.SchoolCookingBriefingSeen)yield break;
            token=GameplayLoadingBridge.Begin();holding=true;Build();GameAudio.Play(SoundCue.MenuOpen);
        }
        void Build() {
            root=new GameObject("SchoolCookingBriefingCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=270;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            var shade=Node(root.transform,"Shade",Vector2.zero,Vector2.zero);shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;shade.gameObject.AddComponent<Image>().color=new Color(0,0,0,.6f);
            panel=Node(root.transform,"SchoolCookingRules",Vector2.zero,new Vector2(740,480));panel.gameObject.AddComponent<Image>();DeliveryReadableStyle.FramePanel(panel.gameObject);
            Label("Title","STAGE 2 · 조리 안내",new Vector2(0,188),new Vector2(680,48),30,TextAnchor.MiddleCenter);
            Label("Instructions","주문 문장을 직접 읽고 준비해요\n재료 추가·제외와 배달 요청은 문장에 적혀 있어요.\n기본 햄버거 구성은 ‘기본 레시피’에서 확인하세요.\n\n음료는 총 2개까지, 감자튀김은 1개\n같은 음료 2개 또는 서로 다른 음료 1개씩도 주문해요.\n\n포장창에서도 주문을 볼 수 있어요\n봉투에 반 이름 메모를 붙여 구별해 보세요.",new Vector2(0,3),new Vector2(660,292),22,TextAnchor.UpperLeft);
            BeginButton=DeliveryReadableStyle.CreateButton(panel,"SchoolCookingUnderstood","알겠어요 · 주문 확인");
            var r=(RectTransform)BeginButton.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(0,-185);r.sizeDelta=new Vector2(360,52);
            BeginButton.onClick.AddListener(Confirm);
        }
        /// <summary>프론트 확인 요청. 현재 설명만 닫고 자신의 토큰을 해제한다. 회차 기록 후 주문을 열며 재화/주문 생성은 하지 않는다.</summary>
        public void Confirm() {
            if(!IsVisible || run==null || run.Ended || GameplayLoadingBridge.IsSystemMenuOpen)return;
            run.SchoolCookingBriefingSeen=true;root.SetActive(false);Release();run.hud?.OpenOrders();
        }
        void LateUpdate() {
            if(!IsVisible)return;
            if(run==null || run.Ended){root.SetActive(false);Release();return;}
            var r=(RectTransform)root.transform;panel.localScale=Vector3.one*Mathf.Min(1,(r.rect.width-32)/740,(r.rect.height-32)/480);
        }
        void Release(){if(holding){GameplayLoadingBridge.End(token);holding=false;}}
        void OnDisable(){Release();}
        void OnDestroy(){Release();}
        static RectTransform Node(Transform parent,string name,Vector2 position,Vector2 size) {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=size;return r;
        }
        void Label(string name,string text,Vector2 position,Vector2 size,int font,TextAnchor alignment) {
            var label=Node(panel,name,position,size).gameObject.AddComponent<Text>();label.text=text;DeliveryReadableStyle.TextStyle(label,font);label.alignment=alignment;label.raycastTarget=false;
        }
    }
}
