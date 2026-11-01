using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>Kitchen의 기존 씬을 수정하지 않고 햄버거 조리 장소와 안내 이미지를 연결한다.</summary>
    public sealed class BurgerCookingConfig : ScriptableObject
    {
        public Sprite makingBurgerUI;
        public Vector2 preparationPoint = new Vector2(1010, 310);
        public float interactionDistance = 0.9f;
        public float promptWidth = 3.2f;
        public Vector3 promptOffset = new Vector3(0, 1.05f, 0);
    }
}
