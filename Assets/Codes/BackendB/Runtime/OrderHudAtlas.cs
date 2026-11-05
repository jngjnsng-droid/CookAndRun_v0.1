using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>프론트 HUD 전용 아틀라스 절취. 원본 이미지는 보존한다.</summary>
    internal static class OrderHudAtlas
    {
        static Texture2D digits, requests;
        static readonly Sprite[] numbers = new Sprite[11];
        static Sprite folded, expanded;

        public static Sprite Number(int value)
        {
            if (value < 0 || value > 10) return null;
            if (numbers[value] != null) return numbers[value];
            if (digits == null) digits = Resources.Load<Texture2D>("OrderHudArt/TimerDigits");
            if (digits == null) return null;
            Rect rect;
            if (value == 10) rect = new Rect(712, 45, 110, 200);
            else
            {
                int column = value % 5;
                rect = new Rect(column * 307 + 55, value < 5 ? 680 : 325, 240, 305);
            }
            return numbers[value] = Sprite.Create(digits, rect, new Vector2(.5f, .5f), 100);
        }

        public static Sprite RequestTab(bool open)
        {
            if (requests == null) requests = Resources.Load<Texture2D>("OrderHudArt/OrderRequests");
            if (requests == null) return null;
            if (open)
                return expanded ?? (expanded = Sprite.Create(requests, new Rect(900, 555, 830, 225), new Vector2(.5f, .5f), 100));
            return folded ?? (folded = Sprite.Create(requests, new Rect(40, 285, 810, 210), new Vector2(.5f, .5f), 100));
        }
    }
}
