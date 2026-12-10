using System.Collections;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>튜토리얼 성공 후 선택 화면 프론트. 기존 지도를 오른쪽→왼쪽으로 보여준 뒤 데이터 순서로 안내한다.
    /// 게임 상태 요청은 A로 보내고 시간/재화/클리어를 직접 변경하지 않는다.</summary>
    public sealed class StageSelectionIntroduction : MonoBehaviour
    {
        StageMapScroller scroller;
        StageIntroductionContent content;
        CanvasGroup mapInput;
        bool previousInteractable,previousRaycasts,locked;
        GameObject overlay;
        RectTransform panel,artRow;
        Text heading,body,progress;
        Button next;
        int page=-1;
        /// <summary>프론트/검증 읽기: 소개 표시 중 여부. 비표시는 스테이지 시작을 의미하지 않는다.</summary>
        public bool IsVisible => overlay!=null && overlay.activeSelf;
        /// <summary>프론트/검증 읽기: 지도 이동 중 true. 이동이 끝나기 전에는 다음 버튼을 숨긴다.</summary>
        public bool IsTouring { get; private set; }
        /// <summary>프론트/검증 읽기: 현재 콘텐츠 페이지 ID. 이동 중은 tour, 생성 전은 빈 문자열이다.</summary>
        public string CurrentPageId => IsTouring?"tour":page>=0?content.pages[page].id:"";
        /// <summary>프론트/검증 읽기: 기존 생성된 다음/계속하기 버튼. 초기화 전 null이다.</summary>
        public Button NextButton => next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Connect() { SceneManager.sceneLoaded-=OnSceneLoaded;SceneManager.sceneLoaded+=OnSceneLoaded; }
        static void OnSceneLoaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="Stage_Select")return;
            var map=Object.FindFirstObjectByType<StageMapScroller>();
            if(map!=null && map.GetComponent<StageSelectionIntroduction>()==null)map.gameObject.AddComponent<StageSelectionIntroduction>();
        }
        IEnumerator Start()
        {
            // 완료 콜백/전환이 같은 프레임에 도착해도 A의 확정된 대기를 먼저 확인한다.
            yield return null;
            if(!GameplayLoadingBridge.StageIntroductionPending)yield break;
            while(GameplayLoadingBridge.IsSceneSwitching || GameplayLoadingBridge.IsTransitionActive || GameplayLoadingBridge.IsLoading)yield return null;
            scroller=GetComponent<StageMapScroller>();content=Resources.Load<StageIntroductionContent>("StageIntroductionContent");
            if(content==null || content.pages==null || content.pages.Length==0) { Debug.LogError("스테이지 소개 콘텐츠를 연결하세요.");yield break; }
            LockMap();Build();IsTouring=true;ShowTour();
            scroller.SetTourPosition(0);
            yield return Pan(0,1,content.outwardSeconds);
            yield return new WaitForSecondsRealtime(content.farEndPause);
            yield return Pan(1,0,content.returnSeconds);
            IsTouring=false;ShowPage(0);
        }
        void LockMap()
        {
            mapInput=GetComponent<CanvasGroup>();if(mapInput==null)mapInput=gameObject.AddComponent<CanvasGroup>();
            previousInteractable=mapInput.interactable;previousRaycasts=mapInput.blocksRaycasts;
            mapInput.interactable=false;mapInput.blocksRaycasts=false;locked=true;scroller.SetTouring(true);
        }
        IEnumerator Pan(float from,float to,float seconds)
        {
            float elapsed=0;
            while(elapsed<seconds) {
                elapsed+=Time.unscaledDeltaTime;scroller.SetTourPosition(Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,elapsed/seconds)));
                yield return null;
            }
            scroller.SetTourPosition(to);
        }
        void Build()
        {
            // 별도 루트로 만들어 지도 CanvasGroup의 입력 차단을 상속하지 않는다.
            overlay=new GameObject("StageIntroduction",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=overlay.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=260;
            var scaler=overlay.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var blocker=Rect("InputShield",overlay.transform,Vector2.zero,Vector2.zero);blocker.anchorMin=Vector2.zero;blocker.anchorMax=Vector2.one;
            blocker.gameObject.AddComponent<Image>().color=Color.clear;
            panel=Rect("StageIntroductionCard",overlay.transform,Vector2.zero,new Vector2(1160,300));DeliveryReadableStyle.FramePanel(panel.gameObject);
            heading=Label("Heading",panel,34,true);body=Label("Body",panel,26,false);progress=Label("Progress",panel,19,true);
            artRow=Rect("Motif",panel,new Vector2(-455,10),new Vector2(160,160));
            next=DeliveryReadableStyle.CreateButton(panel,"IntroductionNext","다음으로");
            next.navigation = new Navigation { mode = Navigation.Mode.None };
            next.onClick.AddListener(Advance);
            Layout();
        }
        void ShowTour()
        {
            heading.text=content.tourTitle;body.text=content.tourBody;progress.text="스테이지 둘러보기";
            artRow.gameObject.SetActive(false);next.gameObject.SetActive(false);Layout();
        }
        void ShowPage(int index)
        {
            page=index;var data=content.pages[index];heading.text=data.title;body.text=data.body;
            progress.text=(index+1)+" / "+content.pages.Length;
            next.gameObject.SetActive(true);next.GetComponentInChildren<Text>().text="스페이스바 · "+data.buttonLabel;
            foreach(Transform child in artRow)Destroy(child.gameObject);
            bool final=data.motif==StageIntroductionContent.Motif.Journey;
            artRow.gameObject.SetActive(!final);
            if(!final)DrawMotif(data.motif);
            Layout();
        }
        void Update()
        {
            if (!IsVisible || IsTouring || page < 0) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame)) Advance();
        }
        void Advance()
        {
            if(IsTouring || page<0)return;
            if(page+1<content.pages.Length){ShowPage(page+1);return;}
            if(!GameplayLoadingBridge.ConfirmStageIntroduction())return;
            Close();
        }
        void DrawMotif(StageIntroductionContent.Motif motif)
        {
            if(motif==StageIntroductionContent.Motif.Stages) {
                var icon=Label("StageSteps",artRow,38,true);icon.text="1~5";icon.rectTransform.sizeDelta=new Vector2(200,70);
                var caption=Label("StageStepsCaption",artRow,20,true);caption.text="자유롭게 선택";caption.rectTransform.anchoredPosition=new Vector2(0,-54);caption.rectTransform.sizeDelta=new Vector2(200,38);
            } else if(motif==StageIntroductionContent.Motif.Wallet) {
                var coin=Label("Savings",artRow,60,true);coin.text="₩";coin.color=new Color(.8f,.40f,.04f);coin.rectTransform.sizeDelta=new Vector2(150,90);
                var caption=Label("SavingsCaption",artRow,20,true);caption.text="차곡차곡";caption.rectTransform.anchoredPosition=new Vector2(0,-58);caption.rectTransform.sizeDelta=new Vector2(180,35);
            } else {
                var shop=GameObject.Find("ShopButton")?.GetComponent<Image>();
                var icon=Rect("ShopArtwork",artRow,Vector2.zero,new Vector2(180,140)).gameObject.AddComponent<Image>();
                icon.sprite=shop!=null?shop.sprite:null;icon.preserveAspect=true;icon.raycastTarget=false;
            }
        }
        void LateUpdate() { if(IsVisible)Layout(); }
        void Layout()
        {
            if(panel==null)return;
            bool final=!IsTouring && page>=0 && content.pages[page].motif==StageIntroductionContent.Motif.Journey;
            float height=IsTouring?170:final?390:330;
            panel.sizeDelta=new Vector2(1160,height);
            var root=(RectTransform)overlay.transform;
            float scale=Mathf.Min(1,(root.rect.width-64)/1160,(root.rect.height-120)/height);
            panel.localScale=Vector3.one*scale;
            panel.anchorMin=panel.anchorMax=new Vector2(.5f,0);panel.anchoredPosition=new Vector2(0,28+height*scale*.5f);
            progress.rectTransform.anchoredPosition=new Vector2(0,height*.5f-27);progress.rectTransform.sizeDelta=new Vector2(1080,28);
            heading.rectTransform.anchoredPosition=new Vector2(final||IsTouring?0:95,IsTouring?25:height*.5f-72);
            heading.rectTransform.sizeDelta=new Vector2(final||IsTouring?1080:860,52);
            body.rectTransform.anchoredPosition=new Vector2(final||IsTouring?0:95,IsTouring?-28:final?12:-9);
            body.rectTransform.sizeDelta=new Vector2(final||IsTouring?1080:860,final?148:IsTouring?50:124);
            var rect=(RectTransform)next.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.right;
            rect.anchoredPosition=new Vector2(-26,20);rect.sizeDelta=new Vector2(288,56);
        }
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        static Text Label(string name,Transform parent,int size,bool bold)
        {
            var text=Rect(name,parent,Vector2.zero,Vector2.zero).gameObject.AddComponent<Text>();
            DeliveryReadableStyle.TextStyle(text,size,bold);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;return text;
        }
        void Close()
        {
            if(locked) {
                locked=false;
                if(scroller!=null)scroller.SetTouring(false);
                if(mapInput!=null){mapInput.interactable=previousInteractable;mapInput.blocksRaycasts=previousRaycasts;}
            }
            if(overlay!=null){overlay.SetActive(false);Destroy(overlay);}
        }
        void OnDisable(){StopAllCoroutines();Close();}
        void OnDestroy(){Close();}
    }
}
