using UnityEngine;
namespace CookAndRun.Opening
{
    /// <summary>프론트의 5번 컷신 에셋 연결. 게임 규칙/주문/점수는 포함하지 않는다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage 5 Opening")]
    public sealed class Stage5OpeningSettings : ScriptableObject
    {
        /// <summary>프론트: 시작 전 연결할 원본 배경. 누락 시 완료/플레이 시작을 요청하지 않는다.</summary>
        public Sprite spotlight, kitchen;
        /// <summary>프론트: 좌상단부터 읽는 4×2 표정, 6×3 정지/걷기 프레임. 임포터가 발 피벗과 시트별 PPU를 맞춘다.</summary>
        public Sprite[] host, chef, rival, chefMotion, rivalMotion;
        /// <summary>프론트: 배경 기준 발바닥 높이(0~1)와 냉장고/시작 위치의 가로 비율. 향후 B는 현재 좌표를 읽고 배경과 함께 연결한다.</summary>
        public float floorY=.18f, chefMeetX=.466f, rivalMeetX=.537f, chefStartX=.371f, rivalStartX=.616f;
        /// <summary>프론트: 배경 높이에 대한 주인공 키 비율. 대표는 1.18배이며 프레임별 스케일 변경은 하지 않는다.</summary>
        public float characterHeight=.27f;
    }
}
