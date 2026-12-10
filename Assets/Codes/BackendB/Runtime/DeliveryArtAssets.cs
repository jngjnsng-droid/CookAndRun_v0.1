using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed class DeliveryArtAssets : ScriptableObject
    {
        public Sprite receipt, bag, tooltip, confirmation, result, button, highlightedButton, pressedButton, prompt, close, selection;
        /// <summary>오프닝 주문서·안내 창에서 재사용하는 StageInfo_UI 배경.</summary>
        public Sprite stageInfoPanel;
        [SerializeField] Texture2D tutorialPanelSource;
        [SerializeField] Shader deliveryPixelShader;
        Sprite tutorialPanel;
        Material tutorialPanelMaterial;
        internal Sprite TutorialPanel => tutorialPanel != null || tutorialPanelSource == null ? tutorialPanel :
            tutorialPanel = Sprite.Create(tutorialPanelSource, new Rect(165, 253, 924, 247), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect, new Vector4(36, 36, 36, 36));
        internal Material TutorialPanelMaterial
        {
            get
            {
                if (tutorialPanelMaterial != null || deliveryPixelShader == null) return tutorialPanelMaterial;
                tutorialPanelMaterial = new Material(deliveryPixelShader) { hideFlags = HideFlags.HideAndDontSave };
                tutorialPanelMaterial.SetFloat("_PanelDesaturation", .85f);
                tutorialPanelMaterial.SetFloat("_AlphaThreshold", .01f);
                return tutorialPanelMaterial;
            }
        }
        public Sprite[] foods, actions;
        [SerializeField] Sprite foodSectionKey, deliverySectionKey;
        internal Sprite SectionKey(bool delivery) => delivery ? deliverySectionKey : foodSectionKey;
        /// <summary>주문서/영수증 표시 담당: 기존 주방 스프라이트의 올리브·케첩·머스터드·마요네즈 순서다.
        /// Food(id)로 읽으며 원본을 해제하거나 음식 판정에 사용하지 않는다.</summary>
        public Sprite[] extraIngredients;
        [SerializeField] Sprite[] specialIngredients;
        static readonly string[] ExtraIngredientIds = { "olives", "ketchup", "mustard", "mayonnaise" };
        static readonly string[] SpecialIngredientIds = { "toycar", "kimchi", "doenjang", "tofu", "seaweed" };

        internal Sprite BagIngredient(string id) => Food(id is "top-bun" or "bottom-bun" ? "bun" : id);

        /// <summary>주문서 표시 담당: 조립대 원본 그림. 소스 병 부분을 한 번 잘라 공용 아이콘으로 사용한다.
        /// Food가 반환한 Sprite는 이 에셋 소유이므로 화면에서 해제하지 않는다. 미연결 시 extraIngredients를 사용한다.</summary>
        public Sprite condimentSource;
        readonly Sprite[] condimentIcons = new Sprite[3];
        static System.Func<int,Sprite> beverageProvider;
        /// <summary>주방 표시 담당이 BeforeSceneLoad에서 등록하는 공용 음료 Sprite 조회. 인덱스는 일반 캔/병, 제로 캔/병 순서(0~3).
        /// 반환 Sprite는 주방 공용 캐시 소유이므로 View가 Destroy하지 않는다. 원본/종류 연결이 없으면 null을 반환한다.</summary>
        public static void SetBeverageProvider(System.Func<int,Sprite> provider) { beverageProvider=provider; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetProvider() { beverageProvider=null; }
        public Sprite Food(string id)
        {
            int extra=System.Array.IndexOf(ExtraIngredientIds,id);
            if(extra>0 && condimentSource!=null)return CondimentIcon(extra-1);
            if(extra>=0)return extraIngredients!=null && extra<extraIngredients.Length?extraIngredients[extra]:null;
            int special = System.Array.IndexOf(SpecialIngredientIds, id);
            if (special >= 0) return specialIngredients != null && special < specialIngredients.Length ? specialIngredients[special] : null;
            int beverage=id=="cola"?0:id=="cola-bottle"?1:id=="zero-cola"?2:id=="zero-cola-bottle"?3:-1;
            if(beverage>=0)return beverageProvider?.Invoke(beverage);
            string[] ids = { "bag", "burger", "cola", "fries", "bun", "patty", "cheese", "lettuce", "tomato", "onion", "success", "failure" };
            int index = System.Array.IndexOf(ids, id);
            return index >= 0 && foods != null && index < foods.Length ? foods[index] : null;
        }

        Sprite CondimentIcon(int index)
        {
            if(condimentIcons[index]!=null)return condimentIcons[index];
            // 조립대의 1672×940 기준 좌표. 납작한 소스 대신 실제 조작하는 병을 표시한다.
            Rect source=condimentSource.rect;
            float scaleX=source.width/1672f, scaleY=source.height/940f;
            float left=index==0?1221:index==1?1278:1335;
            var crop=new Rect(source.x+left*scaleX,source.y+(940-536)*scaleY,57*scaleX,117*scaleY);
            var icon=Sprite.Create(condimentSource.texture,crop,new Vector2(.5f,.5f),100);
            icon.name="OrderCondiment"+index;
            icon.hideFlags=HideFlags.HideAndDontSave;
            return condimentIcons[index]=icon;
        }

        void OnDisable()
        {
            if (tutorialPanel != null) { if (Application.isPlaying) Destroy(tutorialPanel); else DestroyImmediate(tutorialPanel); }
            if (tutorialPanelMaterial != null) { if (Application.isPlaying) Destroy(tutorialPanelMaterial); else DestroyImmediate(tutorialPanelMaterial); }
            tutorialPanel = null;
            tutorialPanelMaterial = null;
            for(int i=0;i<condimentIcons.Length;i++)
            {
                if(condimentIcons[i]==null)continue;
                if(Application.isPlaying)Destroy(condimentIcons[i]);else DestroyImmediate(condimentIcons[i]);
                condimentIcons[i]=null;
            }
        }
    }
}
