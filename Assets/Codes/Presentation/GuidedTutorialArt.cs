using UnityEngine;
namespace CookAndRun.Presentation
{
    /// <summary>사용자가 제공한 안내 이미지 참조. 원본 텍스처/슬라이스는 변경하지 않는다.</summary>
    public sealed class GuidedTutorialArt : ScriptableObject
    {
        public Sprite move, run, directionArrow;
        public Texture2D cookingAtlas, movementAtlas;
    }
}
