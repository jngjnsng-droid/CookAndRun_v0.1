using System;
using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>프론트 전용: Stage1 손님과 현관 원화/접점. 판정·시간·재화·주문 상태는 저장하지 않는다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage1 Delivery Art")]
    public sealed class Stage1DeliveryArt : ScriptableObject
    {
        [Serializable]
        public sealed class Customer
        {
            public string id;
            public string displayName;
            public CookAndRun.Audio.NpcVoice voice;
            [TextArea] public string greetingLine,noOrderLine,completedLine,successLine,failureLine;
            public Sprite[] poses;
            public Rect[] opaque;
            public Rect receivedBag;
        }
        // 프론트 연결: 101~105호 고정 주민 순서. 배달 주문 추첨 순서와 별개다.
        public Customer[] customers;
        public Sprite background, bag;
        public Rect bagOpaque;
        public Sprite classroomInterior;
        public Sprite[] doors;
        public Rect[] doorOpaque;
        public Vector2[] doorHinges;
        public DeliveryFirstPersonMotionPack playerHands;
        public Rect doorway = new Rect(-182,-266,360,560);
        public Vector2 bellPoint = new Vector2(275,57);
        public Vector2 npcFoot = new Vector2(-8,-260);
        public float npcHeight = 430;
        public bool normalizeDoorHeight;
        public TextAsset manifest;
    }
}
