using System;
using UnityEngine;

namespace CookAndRun.Delivery
{
    public enum StudioGuestPose { Idle, Reach, Happy, Displeased }

    /// <summary>결승 배달과 안내창에서 공용으로 쓰는 원본 스프라이트 참조.</summary>
    public sealed class StudioCast : ScriptableObject
    {
        [Serializable]
        struct GuestPortraits
        {
            public Sprite idle, reach, happy, displeased;
        }

        public Sprite boss;
        public Sprite secretaryTripIdle, secretaryTrip, secretaryIdol, secretaryKickIdle, secretaryKick;
        public Sprite secretaryTripBack, secretaryKickBack, secretaryRun1, secretaryRun2;
        public Sprite courierFaceplant;
        /// <summary>프론트 에셋 담당: 기존 튜토리얼/3번의 꼬리 있는 말풍선 Texture2D를 연결한다.
        /// 배달 초기화 때 읽어 반격 대사에 재사용한다. 단위 없음. 누락 시 오류를 기록하며 판정·시간은 변경하지 않는다.</summary>
        public Texture2D counterSpeechBubble;
        /// <summary>프론트 에셋 담당: 튜토리얼 Player0.run이 쓰는 Player_Sprite_run0 원본 Texture2D를 에디터에서 연결한다.
        /// 배달 화면 초기화 때 읽어 땀 부분만 재사용한다. 단위는 원본 픽셀, 누락 시 오류를 기록하고 땀 표시를 생략한다. 판정/시계는 변경하지 않는다.</summary>
        public Texture2D tutorialRunSweatSource;
        [Tooltip("제2대기실에서 문틀을 짚으며 숙이기 시작하는 전신 자세")] public Sprite giantBrace;
        [SerializeField] GuestPortraits[] guests;

        /// <summary>프론트에서 결승 화면을 열 때 조회한다. 리소스 누락 시 null이며 원본의 수명은 Unity가 관리한다.</summary>
        public static StudioCast Load() => Resources.Load<StudioCast>("StudioCast");

        /// <summary>프론트에서 대기실 번호(1~3)와 응대 동작으로 원화를 읽는다. 미연결·범위 밖은 null이다.</summary>
        public Sprite Guest(int roomNumber, StudioGuestPose pose)
        {
            if (guests == null || roomNumber < 1 || roomNumber > guests.Length) return null;
            var guest = guests[roomNumber - 1];
            return pose switch
            {
                StudioGuestPose.Idle => guest.idle,
                StudioGuestPose.Reach => guest.reach,
                StudioGuestPose.Happy => guest.happy,
                StudioGuestPose.Displeased => guest.displeased,
                _ => null
            };
        }
    }
}
