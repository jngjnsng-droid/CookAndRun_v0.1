using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>표시 담당의 선택적 현관 팩. 원본 manifest 순서/등록점만 보관하며 주문·시간을 변경하지 않는다.</summary>
    public sealed class DeliveryCutscenePack : ScriptableObject
    {
        public TextAsset manifest;
        public Sprite[] doorSequence,bellStates,bellHands;
        public Vector2[] doorHingeTop,doorHingeBottom,bellFingertips;
        public Rect[] doorOpaque;
        public Vector2 buttonPixel;
        public float bellPixelScale=.18f,bellHandScale=1;
        public float framingScale=.95f,framingY=-4;
    }
}
