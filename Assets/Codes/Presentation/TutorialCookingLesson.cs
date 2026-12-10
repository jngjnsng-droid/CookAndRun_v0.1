using System.Collections;
using System.Collections.Generic;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
namespace CookAndRun.Presentation
{
    /// <summary>첫 패티 과열이나 재조리 시 상단 중앙에서 익음/탐/게이지를 설명한다. 음식 지급과 실제 조리 상태는 변경하지 않는다.</summary>
    public sealed class TutorialCookingLesson : MonoBehaviour
    {
        /// <summary>프론트/검증 담당이 현재 조리 안내 카드의 위치를 읽는다. Present 전에는 null이다.</summary>
        public RectTransform Panel { get; private set; }
        /// <summary>종전 연결 호환용. S 키 입력으로 확인하므로 항상 null이며 버튼을 만들지 않는다.</summary>
        public Button ContinueButton { get; private set; }
        GameObject root;bool confirmed;
        readonly List<Sprite> owned=new List<Sprite>();
        /// <summary>안내 담당이 0번 첫 패티의 Burnt 상태 또는 패티/재시도 튀김의 Cooking 상태에서 호출한다. fries=true는 튀김.
        /// cook/burn은 실제 설정 시간(초). 이동/조리를 잠그지 않고 S 키로 조리 시간 생략만 A에 요청한다. 자연 완성/다른 단계에서는 닫는다.</summary>
        public IEnumerator Present(Transform parent,bool fries,double cook,double burn)
        {
            root=new GameObject(fries?"FriesCookingLesson":"PattyCookingLesson",typeof(RectTransform),typeof(Canvas));root.transform.SetParent(parent,false);
            var full=(RectTransform)root.transform;full.anchorMin=Vector2.zero;full.anchorMax=Vector2.one;full.sizeDelta=Vector2.zero;
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.overrideSorting=true;canvas.sortingOrder=270;
            Panel=Rect("CookingLessonPanel",root.transform,Vector2.zero,new Vector2(580,250));DeliveryReadableStyle.FramePanel(Panel.gameObject);
            var config=Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
            Label(Panel,"Title",fries?"감자튀김":"패티 굽기",new Vector2(0,-25),new Vector2(548,44),32,true);
            Sprite raw,ready,burnt;
            if(fries) {raw=KitchenFoodSprites.FryerBasket(config,0,1);ready=KitchenFoodSprites.FryerBasket(config,0,7);burnt=KitchenFoodSprites.FryerBasket(config,0,8);owned.Add(raw);owned.Add(ready);owned.Add(burnt);}
            else {raw=config.rawPatty;ready=config.cookedPatty;burnt=config.burntPatty;}
            Sprite yellow=GaugeFill(config.gaugeYellow,new Rect(56,44,399,81)),red=GaugeFill(config.gaugeRed,new Rect(23,43,437,81));
            string[] captions={cook.ToString("0.#")+"초 조리","완성 · F 키로 챙기기",burn.ToString("0.#")+"초 후 탐"};
            Sprite[] pictures={raw,ready,burnt};
            for(int i=0;i<3;i++) {
                float x=(i-1)*185;
                Image(Panel,"StateImage"+i,pictures[i],new Vector2(x,-82),new Vector2(75,64));
                Label(Panel,"StateLabel"+i,captions[i],new Vector2(x,-130),new Vector2(182,36),22,true);
                var gauge=Image(Panel,"Gauge"+i,config.gaugeFrame,new Vector2(x,-169),new Vector2(144,54));
                if (i == 2) gauge.color = GrillSlotVisual.BurntFrame;
                var fill=Image(gauge.transform,"Fill",i==0?yellow:red,Vector2.zero,new Vector2(115,15.6f));
                fill.transform.SetAsFirstSibling();fill.rectTransform.anchorMin=fill.rectTransform.anchorMax=Vector2.one*.5f;
                fill.preserveAspect=false;fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fill.fillAmount=i==0?.65f:i==1?.25f:1;
            }
            var hint = Label(Panel, "StationAction", "", new Vector2(0,-218), new Vector2(548,38), 26, true);
            bool skipReleased = false;
            foreach(var graphic in root.GetComponentsInChildren<Graphic>())graphic.raycastTarget=false;
            var grill=Object.FindFirstObjectByType<GrillSystem>();var fryer=Object.FindFirstObjectByType<FryerSystem>();

            while(!confirmed && GameplayLoadingBridge.IsTutorialMode && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Kitchen") {
                bool cooking=fries ? fryer!=null && fryer.TutorialCookingState==PattyState.Cooking : grill!=null && grill.TutorialPattyState==PattyState.Cooking;
                bool practicing = !fries && grill != null && (grill.TutorialPattyState == PattyState.Burnt || grill.TutorialPattyState == PattyState.Empty);
                if ((!cooking && !practicing) || GameplayLoadingBridge.GuideStep!=(fries?TutorialGuideStep.RetryFries:TutorialGuideStep.CookPatty))break;
                hint.text = cooking ? "S 키를 누르면 조리 시간을 건너뛰어요." :
                    grill.TutorialPattyState == PattyState.Burnt ? "F 키를 눌러서 패티를 치우세요." : "다시 F 키를 눌러 새 패티를 올리세요.";
                bool visible = GameplayLoadingBridge.CanGuideTutorial && !BurgerAssemblyOverlay.BlocksKitchenInput;
                root.SetActive(visible);
                var skipKey = Keyboard.current?.sKey;
                if (!visible || !cooking || skipKey == null)
                    skipReleased = false;
                else if (!skipKey.isPressed)
                    skipReleased = true;
                else if (skipReleased)
                {
                    skipReleased = false;
                    confirmed = GameplayLoadingBridge.ConfirmTutorialCookingLesson(fries);
                }
                Layout();yield return null;
            }
            root.SetActive(false);Destroy(root);
        }
        Sprite GaugeFill(Sprite source,Rect area)
        {
            if(source==null)return null;
            var rect=new Rect(source.rect.x+area.x,source.rect.y+area.y,area.width,area.height);
            var sprite=Sprite.Create(source.texture,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);owned.Add(sprite);return sprite;
        }
        void Layout()
        {
            if(Panel==null || root==null)return;
            var area=((RectTransform)root.transform).rect;
            float scale=Mathf.Min(1,(area.width-48)/580,(area.height*.45f)/250);Panel.localScale=Vector3.one*scale;
            DeliveryUiLayout.AlignTutorialCard(Panel);
        }
        void LateUpdate(){Layout();}
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size) {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=Vector2.one*.5f;rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        static Image Image(Transform parent,string name,Sprite sprite,Vector2 position,Vector2 size) {
            var image=Rect(name,parent,position,size).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        static Text Label(Transform parent,string name,string value,Vector2 position,Vector2 size,int font,bool bold) {
            var text=Rect(name,parent,position,size).gameObject.AddComponent<Text>();DeliveryReadableStyle.TextStyle(text,font,bold);text.text=value;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;
        }
        void OnDisable(){if(root!=null)root.SetActive(false);}
        void OnDestroy(){if(root!=null)Destroy(root);foreach(var sprite in owned)if(sprite!=null)Destroy(sprite);}
    }
}
