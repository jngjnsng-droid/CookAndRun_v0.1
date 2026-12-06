using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>원본 PNG/meta를 변경하지 않고 기존 음식 영역을 표시한다. 일반 Sprite는 호출자가 해제하고 공용 음료 Sprite는 캐시가 소유한다.</summary>
    public static class KitchenFoodSprites
    {
        /// <summary>주방 표시 담당: F/C 상호작용 버튼은 높이 0.52 월드 단위로 통일한다.
        /// 원본 가로세로 비율은 유지하며 null은 배율 1을 반환한다. 음식/입력 상태는 변경하지 않는다.</summary>
        public static float InteractionPromptScale(Sprite sprite) => sprite==null ? 1 : .52f/Mathf.Max(.01f,sprite.bounds.size.y);
        static readonly Sprite[] beverages=new Sprite[4];
        static readonly System.Collections.Generic.List<Sprite> sharedBeverages=new System.Collections.Generic.List<Sprite>();
        static readonly Texture2D[] beverageTextures=new Texture2D[4];
        static readonly Rect[] beverageRects=new Rect[4];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBeverages()
        {
            foreach(var sprite in sharedBeverages)if(sprite!=null){if(Application.isPlaying)Object.Destroy(sprite);else Object.DestroyImmediate(sprite);}
            sharedBeverages.Clear();System.Array.Clear(beverages,0,4);System.Array.Clear(beverageTextures,0,4);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ConnectDeliveryBeverages()
        {
            CookAndRun.Delivery.DeliveryArtAssets.SetBeverageProvider(index=>Beverage(Resources.Load<KitchenCookingConfig>("KitchenCookingConfig"),index));
        }
        #if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void ConnectEditorDeliveryBeverages() { ConnectDeliveryBeverages(); }
        #endif
        /// <summary>주방/포장 View 해제 담당: 공용 음료 Sprite면 true. 씬을 닫아도 유지하며 View에서 해제하지 않는다.</summary>
        public static bool IsSharedBeverage(Sprite sprite) => sprite!=null && sharedBeverages.Contains(sprite);
        public static Sprite Crop(Texture2D texture, Rect sourcePixels, Vector2 sourceSize, string label, Vector2? pivot = null)
        {
            if (texture == null) return null;
            var scale = new Vector2(texture.width / sourceSize.x, texture.height / sourceSize.y);
            var rect = new Rect(Vector2.Scale(sourcePixels.position, scale), Vector2.Scale(sourcePixels.size, scale));
            rect.xMax = Mathf.Min(rect.xMax, texture.width);
            rect.yMax = Mathf.Min(rect.yMax, texture.height);
            var sprite = Sprite.Create(texture, rect, pivot ?? new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            sprite.name = label;
            return sprite;
        }
        /// <summary>표시 담당이 0~8 프레임을 같은 크기로 잘라 만든다. 투명 여백/잘못된 자동 슬라이스로 바구니가 흔들리지 않는다.</summary>
        public static Sprite FryFrame(KitchenCookingConfig config, int index)
        {
            if (index < 0 || index > 8) return null;
            Rect rect = config.fryFirstFrameRect;
            rect.x += index * rect.width;
            return Crop(config.fryTexture, rect, config.frySourceSize, "FrenchFry_" + index, config.fryerBasketPivot);
        }
        /// <summary>왼쪽/오른쪽 시트를 96×112 셀로 잘라 맵의 원본 픽셀 영역에 맞춰 표시한다.</summary>
        public static Sprite FryerBasket(KitchenCookingConfig config, int basketIndex, int frameIndex)
        {
            if (basketIndex < 0 || basketIndex > 1 || frameIndex < 0 || frameIndex > 8) return null;
            if (config.fryerBasketTextures == null || config.fryerBasketTextures.Length != 2 || config.fryerBasketTextures[basketIndex] == null)
                return FryFrame(config, frameIndex);
            return Crop(config.fryerBasketTextures[basketIndex], new Rect(frameIndex * 96, 0, 96, 112),
                new Vector2(864, 112), "FrenchFry_" + frameIndex);
        }
        /// <summary>인벤토리/포장 표시 담당이 완성품 ff_suc의 투명 여백을 제외한 Sprite를 만든다. 호출자가 해제한다.</summary>
        public static Sprite CookedFries(KitchenCookingConfig config)
            => Crop(config.fryInventoryTexture, config.fryInventoryRect, new Vector2(1254, 1254), "CookedFries_Inventory");
        /// <summary>주방/배달 공용 표시 담당: 기존 주방 텍스처/영역으로 만든 같은 Sprite 참조를 반환한다.
        /// 0~3은 일반 캔/병, 제로 캔/병. 연결 누락/범위 밖은 null이며 반환값은 공용 캐시가 소유한다.</summary>
        public static Sprite Beverage(KitchenCookingConfig config, int index)
        {
            if (config==null || index < 0 || index >= 4 || config.beverageTextures == null || config.beverageTextures.Length <= index ||
                config.beverageTextureRects == null || config.beverageTextureRects.Length <= index) return null;
            var texture=config.beverageTextures[index];var rect=config.beverageTextureRects[index];
            if(beverages[index]!=null && beverageTextures[index]==texture && beverageRects[index]==rect)return beverages[index];
            var sprite=Crop(texture,rect,new Vector2(1254,1254),"Beverage"+(index+1));
            beverages[index]=sprite;beverageTextures[index]=texture;beverageRects[index]=rect;
            if(sprite!=null)sharedBeverages.Add(sprite);return sprite;
        }
    }
}
