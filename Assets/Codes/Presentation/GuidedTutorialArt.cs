using UnityEngine;
namespace CookAndRun.Presentation
{
    /// <summary>사용자가 제공한 안내 이미지 참조. 원본 텍스처/슬라이스는 변경하지 않는다.</summary>
    public sealed class GuidedTutorialArt : ScriptableObject
    {
        public Sprite move, run, directionArrow;
        /// <summary>프론트 연결: 최초 규칙 안내와 시작 버튼의 사용자 제공 원본. 상태/시간은 변경하지 않는다.</summary>
        public Sprite rulesBoard;
        public Texture2D beginButtonAtlas;
        public Texture2D cookingAtlas, movementAtlas;
        public Texture2D calm, speaking, studying, realization, confident, surprised;
    }
}
