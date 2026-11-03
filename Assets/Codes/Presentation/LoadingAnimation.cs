using UnityEngine;

namespace CookAndRun.Presentation
{
    /// <summary>프론트 담당: Resources/LoadingAnimation에서 기존 시트와 재생 수치를 설정한다. 시간 단위는 초다.</summary>
    public sealed class LoadingAnimation : ScriptableObject
    {
        public Texture2D sheet;
        public int columns = 4, rows = 2;
        public float framesPerSecond = 8f;
        public float fadeSeconds = 0.6f, totalSeconds = 3f;
        public Vector2 displaySize = new Vector2(340, 340);
    }
}
