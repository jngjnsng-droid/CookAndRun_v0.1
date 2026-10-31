using UnityEngine;
namespace CookAndRun.Cooking
{
    /// <summary>프론트 담당: Resources/PackingSettings에서 포장대 좌표와 접근 거리를 조절한다. 좌표는 2048×682 원본 맵의 왼쪽 아래 기준 픽셀이다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Packing Settings")]
    public sealed class PackingSettings : ScriptableObject
    {
        public Vector2 tablePoint = new Vector2(1515, 310);
        [Min(0.01f)] public float interactionDistance = 0.9f;
        [Min(1)] public int bagCapacity = 5;
    }
}
