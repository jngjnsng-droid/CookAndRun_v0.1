using System.Collections;
using System.Collections.Generic;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Presentation
{
    /// <summary>스토리 뒤 규칙/타이머와 조리·포장 예고를 보여주는 튜토리얼 프론트. 시간/재화는 A에 맡긴다.</summary>
    public sealed class TutorialBriefing : MonoBehaviour
    {
        /// <summary>프론트/검증 담당이 현재 표시 여부를 읽는다. 진행과 시간을 변경하지 않는다.</summary>
        public bool IsVisible => root!=null && root.activeSelf;
        /// <summary>클릭 연결/검증 담당이 읽는 소개 확인 버튼. Present 전에는 null이며 직접 시계를 조작하지 않는다.</summary>
        public Button BeginButton { get; private set; }
        GameObject root, rulesCanvas; bool confirmed, holding;
        int loadingToken;
        readonly List<Sprite> owned=new List<Sprite>();
        /// <summary>KitchenOpening이 스토리 종료 뒤 호출. parent는 기존 Canvas다. 소개 확인 전까지 대기한다.
        /// 로딩 잠금 해제는 호출자가 맡으며, 파괴/취소 때 확인 처리하지 않는다.</summary>
        public IEnumerator Present(Transform parent)
        {
            var art=Resources.Load<GuidedTutorialArt>("GuidedTutorialArt");
            var panel=Build(parent,"TutorialBriefing",false);
            // 원본 왼쪽 투명 여백/잔여 픽셀을 제외한 실제 목재 프레임을 화면 중앙에 맞춘다.
            var rulesTexture=art.rulesBoard.texture;
            var rulesSprite=Sprite.Create(rulesTexture,new Rect(73f/1705*rulesTexture.width,23f/923*rulesTexture.height,
                1567f/1705*rulesTexture.width,873f/923*rulesTexture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            owned.Add(rulesSprite);
            panel.sizeDelta=new Vector2(1180,1180f*873/1567);
            var board=panel.gameObject.AddComponent<Image>();board.sprite=rulesSprite;board.preserveAspect=true;
            // 제공 원본의 투명 여백을 제외한 버튼 면만 사용한다. 원본 에셋/슬라이스는 보존한다.
            var texture=art.beginButtonAtlas;
            var buttonSprite=Sprite.Create(texture,new Rect(26f/2172*texture.width,164f/724*texture.height,
                2118f/2172*texture.width,400f/724*texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            owned.Add(buttonSprite);
            var buttonRect=Rect("BeginPractice",panel,new Vector2(0,-panel.rect.height*.35f),new Vector2(400,400f*400/2118));
            var picture=buttonRect.gameObject.AddComponent<Image>();picture.sprite=buttonSprite;picture.preserveAspect=true;
            BeginButton=buttonRect.gameObject.AddComponent<Button>();BeginButton.targetGraphic=picture;
            BeginButton.onClick.AddListener(()=>{
                if(GameplayLoadingBridge.ConfirmTutorialRules() && GameplayLoadingBridge.ConfirmTutorialBriefing())confirmed=true;
            });
            yield return WaitForConfirmation(parent,panel);
            root.SetActive(false);Destroy(root);
        }
        /// <summary>종전 규칙 단계로 연결된 회차의 호환 표시. 실제 새 튜토리얼은 스토리 직후 Present에서 규칙을 확인한다.
        /// parent는 안내 Canvas이며 소유 로딩 토큰은 확인/취소/파괴 때 한 번 해제한다.</summary>
        public IEnumerator PresentRules(Transform parent)
        {
            loadingToken=GameplayLoadingBridge.Begin();holding=true;
            rulesCanvas=new GameObject("TutorialRulesCanvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            rulesCanvas.transform.SetParent(parent,false);
            var canvas=rulesCanvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.overrideSorting=true;canvas.sortingOrder=270;
            var canvasRect=(RectTransform)rulesCanvas.transform;canvasRect.anchorMin=Vector2.zero;canvasRect.anchorMax=Vector2.one;canvasRect.sizeDelta=Vector2.zero;
            var panel=Build(rulesCanvas.transform,"TutorialRules");DrawRules(panel);
            BeginButton=Button(panel,"ConfirmStageRules","규칙을 확인했어요 · 다음",()=>{if(GameplayLoadingBridge.ConfirmTutorialRules())confirmed=true;});
            yield return WaitForConfirmation(rulesCanvas.transform,panel);
            root.SetActive(false);Release();Destroy(rulesCanvas);
        }
        void DrawRules(RectTransform panel)
        {
            Label("Title",panel,"Cook & Run!",254,58,40,true);
            Label("RuleSummary",panel,"주문대로 요리하고 배달해서\n제한시간 안에 주문 1개를 완료해요",160,100,26,true);
            DrawTimer(panel);
        }
        void DrawTimer(RectTransform panel)
        {
            // 기존 픽셀 타이머 숫자/화살표/실패 아이콘으로 시간 종료 → 게임오버를 설명한다.
            var digits=Resources.Load<Texture2D>("OrderHudArt/TimerDigits");
            if(digits!=null) {
                var zero=Sprite.Create(digits,new Rect(76,digits.height-339,229,277),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
                var colon=Sprite.Create(digits,new Rect(720,digits.height-976,92,180),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);owned.Add(zero);owned.Add(colon);
                for(int i=0;i<5;i++)Icon(panel,"TimerDigit"+i,i==2?colon:zero,new Vector2(-201+i*32,-15),new Vector2(i==2?18:40,56));
            }
            var guideArt=Resources.Load<GuidedTutorialArt>("GuidedTutorialArt");
            Icon(panel,"TimeToGameOver",guideArt!=null?guideArt.directionArrow:null,new Vector2(0,-15),new Vector2(52,42));
            var art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");Icon(panel,"FailureIcon",art!=null?art.Food("failure"):null,new Vector2(142,-4),new Vector2(60,60));
            var over=Label("GameOver",panel,"GAME OVER",26,58,27,true);over.rectTransform.anchoredPosition=new Vector2(142,-68);over.rectTransform.sizeDelta=new Vector2(210,48);over.color=new Color(.72f,.12f,.08f);
            var time=Label("TimeEnded",panel,"제한시간 종료",-6,48,24,true);time.rectTransform.anchoredPosition=new Vector2(-137,-83);time.rectTransform.sizeDelta=new Vector2(215,48);
        }
        RectTransform Build(Transform parent,string name,bool framed=true)
        {
            confirmed=false;
            root=new GameObject(name,typeof(RectTransform),typeof(Image));root.transform.SetParent(parent,false);
            root.GetComponent<Image>().color=new Color(0,0,0,.65f);
            var full=(RectTransform)root.transform;full.anchorMin=Vector2.zero;full.anchorMax=Vector2.one;full.sizeDelta=Vector2.zero;
            var panel=Rect("BriefingCard",root.transform,Vector2.zero,new Vector2(1180,640));if(framed)DeliveryReadableStyle.FramePanel(panel.gameObject);return panel;
        }
        IEnumerator WaitForConfirmation(Transform parent,RectTransform panel)
        {
            while(!confirmed && GameplayLoadingBridge.IsTutorialMode && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Kitchen") {
                var area=((RectTransform)parent).rect;
                panel.localScale=Vector3.one*Mathf.Min(1,(area.width-48)/panel.rect.width,(area.height-48)/panel.rect.height);
                yield return null;
            }
        }
        static Button Button(Transform parent,string name,string caption,UnityEngine.Events.UnityAction action) {
            var button=DeliveryReadableStyle.CreateButton(parent,name,caption);var rect=(RectTransform)button.transform;
            rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=new Vector2(0,-258);rect.sizeDelta=new Vector2(600,64);button.onClick.AddListener(action);return button;
        }
        static void Icon(Transform parent,string name,Sprite sprite,Vector2 position,Vector2 size) {
            var image=Rect(name,parent,position,size).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size) {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        static Text Label(string name,Transform parent,string value,float y,float height,int size,bool bold) {
            var text=Rect(name,parent,new Vector2(0,y),new Vector2(((RectTransform)parent).rect.width-32,height)).gameObject.AddComponent<Text>();
            DeliveryReadableStyle.TextStyle(text,size,bold);text.text=value;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;return text;
        }
        void Release(){if(holding){holding=false;GameplayLoadingBridge.End(loadingToken);}}
        void OnDisable(){Release();if(rulesCanvas!=null)rulesCanvas.SetActive(false);}
        void OnDestroy(){Release();if(rulesCanvas!=null)Destroy(rulesCanvas);foreach(var sprite in owned)if(sprite!=null)Destroy(sprite);}
    }
}
