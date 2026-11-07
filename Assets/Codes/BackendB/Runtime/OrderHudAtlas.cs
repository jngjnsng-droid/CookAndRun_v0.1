using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>프론트 HUD 전용 아틀라스 절취. 원본 이미지는 보존한다.</summary>
    internal static class OrderHudAtlas
    {
        static Texture2D digits, requests, redCloseTexture;
        static readonly Sprite[] numbers = new Sprite[11];
        static Sprite folded, expanded, redClose;
        // 이미지 상단 기준으로 측정한 실제 불투명 영역. 셀 여백이 숫자마다 달라 고정 폭으로 자르지 않는다.
        static readonly RectInt[] digitBounds =
        {
            new(76,62,229,277), new(395,62,186,277), new(655,62,225,277),
            new(945,62,225,277), new(1229,62,246,277),
            new(77,425,222,288), new(368,425,228,288), new(656,425,228,288),
            new(939,425,236,288), new(1238,425,226,288), new(720,796,92,180)
        };

        public static Sprite Number(int value)
        {
            if (value < 0 || value > 10) return null;
            if (numbers[value] != null) return numbers[value];
            if (digits == null) digits = Resources.Load<Texture2D>("OrderHudArt/TimerDigits");
            if (digits == null) return null;
            var bounds = digitBounds[value];
            var rect = new Rect(bounds.x, digits.height - bounds.yMax, bounds.width, bounds.height);
            return numbers[value] = Sprite.Create(digits, rect, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        }

        public static Sprite RequestTab(bool open)
        {
            if (requests == null) requests = Resources.Load<Texture2D>("OrderHudArt/OrderRequests");
            if (requests == null) return null;
            if (open)
                return expanded ?? (expanded = Sprite.Create(requests, new Rect(900, requests.height - 328, 830, 221), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect));
            return folded ?? (folded = Sprite.Create(requests, new Rect(40, requests.height - 598, 810, 204), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect));
        }

        public static Sprite RedClose()
        {
            if(redCloseTexture==null)redCloseTexture=Resources.Load<Texture2D>("OrderHudArt/RedClose");
            if(redCloseTexture==null)return null;
            return redClose ?? (redClose=Sprite.Create(redCloseTexture,new Rect(150,162,977,906),
                new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect));
        }
    }
}
