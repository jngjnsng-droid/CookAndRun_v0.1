using System;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>프론트 전용 집별 등록값. 좌표는 1280×720 합성 또는 원본 셀 픽셀(좌하 기준). 판정/주문과 독립적이다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage3 Delivery Art")]
    public sealed class Stage3DeliveryArt : ScriptableObject
    {
        [Serializable] public sealed class House
        {
            public string address;
            public string residentName,successLine,failureLine;
            public Sprite background;
            public Sprite[] npc,doors;
            public Vector2[] feet,hinges,handles;
            public Vector2 foot,hinge,bell;
            /// <summary>프론트 등록: 모든 단일문 포즈는 foot에 고정한다. closeFoot는 이전 등록과의 호환값이며 foot과 같다.</summary>
            public Vector2 closeFoot;
            public float framingScale=1;
            public Vector2 framingOffset;
            public Rect[] npcOpaque,doubleOpaque;
            // 바깥으로 열린 문의 실내 쪽 손잡이. 같은 집 닫힌 문의 원본 픽셀을 원형 메시로 재사용한다.
            public Rect insideKnobPixels;
            public Vector2[] insideKnobs;
            public Rect opening,receivedBag;
            public Rect npcOpening;
            public Rect closedDoor;
            public Vector2 knock,groundBag;
            public float npcScale,doorScale;
            public Vector2 leftReach,leftPull,rightReach,rightPull;
            public bool closeWithNpcLeft;
            // 프론트: v1.2의 원근이 그려진 포즈를 그대로 사용한다. 각 셀의 두 경첩과 손 접점은 좌하 픽셀이다.
            public Vector2[] hingeTops,doorContacts;
            public float[] doorPoseScales;
            public Sprite[] leftDoors,doubleClose;
            public Vector2[] leftHinges,leftHingeTops,leftContacts,doubleFeet;
            public float[] leftPoseScales;
            public Vector2 leftHinge;
            public float doubleScale;
            public Vector2 rightCloseFoot,leftCloseFoot,doubleRightHand,doubleLeftHand;
            public float receivedBagAngle;
        }
        /// <summary>프론트 연결: 기존 튜토리얼 말풍선 원본. 3번 조우 대사에서 읽으며 미연결 시 기본 배경을 유지한다.</summary>
        public Texture2D tugSpeechBubble;
        public House[] houses;
        public DeliveryFirstPersonMotionPack playerHands;
        public Sprite bag;
        public Rect bagOpaque;
    }
}
