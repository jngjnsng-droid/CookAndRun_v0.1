using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>원본 PNG/meta를 변경하지 않고 실제 음식 영역을 잘라 중앙 정렬용 Sprite를 만든다. 호출한 표시 담당이 Destroy한다.</summary>
    public static class KitchenFoodSprites
    {
        public static Sprite Crop(Texture2D texture, Rect sourcePixels, Vector2 sourceSize, string label)
        {
            if (texture == null) return null;
            var scale = new Vector2(texture.width / sourceSize.x, texture.height / sourceSize.y);
            var rect = new Rect(Vector2.Scale(sourcePixels.position, scale), Vector2.Scale(sourcePixels.size, scale));
            rect.xMax = Mathf.Min(rect.xMax, texture.width);
            rect.yMax = Mathf.Min(rect.yMax, texture.height);
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            sprite.name = label;
            return sprite;
        }
        /// <summary>표시 담당이 0~8 프레임을 같은 크기로 잘라 만든다. 투명 여백/잘못된 자동 슬라이스로 바구니가 흔들리지 않는다.</summary>
        public static Sprite FryFrame(KitchenCookingConfig config, int index)
        {
            if (index < 0 || index > 8) return null;
            Rect rect = config.fryFirstFrameRect;
            rect.x += index * rect.width;
            return Crop(config.fryTexture, rect, config.frySourceSize, "FrenchFry_" + index);
        }
        public static Sprite Beverage(KitchenCookingConfig config, int index)
        {
            if (index < 0 || index >= 4 || config.beverageTextures == null || config.beverageTextures.Length <= index ||
                config.beverageTextureRects == null || config.beverageTextureRects.Length <= index) return null;
            return Crop(config.beverageTextures[index], config.beverageTextureRects[index], new Vector2(1254, 1254), "Beverage" + (index + 1));
        }
    }
}
