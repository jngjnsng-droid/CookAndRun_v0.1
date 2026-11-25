using UnityEngine;

namespace CookAndRun.Opening
{
    /// <summary>프론트: 4번 엔딩 표시 설정. Resources에서 재생 전에 읽으며 게임 진행/보상은 변경하지 않는다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage 4 Ending")]
    public sealed class Stage4EndingSettings : ScriptableObject
    {
        /// <summary>프론트 연결: 좌상단부터 1번인 주인공 8컷/최초 비서 8컷/앉은 대표 통합 6컷. 누락 시 기존 결과로 복구한다.</summary>
        public Sprite[] chef, secretary, boss;
        /// <summary>프론트 연결: 실제 공원 파노라마와 최신 통유리 대표실. 원본 PNG를 재사용한다.</summary>
        public Sprite park, office;
        /// <summary>프론트 조정: 배경 내부 발 위치와 카메라 중심(0~1). 공원 원본 확인 후 산책로에 맞춘다.</summary>
        public Vector2 parkChefFeet=new Vector2(.44f,.22f), parkSecretaryFeet=new Vector2(.56f,.22f), parkFocus=new Vector2(.5f,.46f);
        /// <summary>프론트 조정: 배경 높이 10인 월드 단위 고정 크기/카메라 반높이. 프레임별 확대는 하지 않는다.</summary>
        public float parkChefHeight=2.2f, parkSecretaryHeight=2.7f, parkViewSize=3.3f;
        /// <summary>프론트 조정: 대표는 오른쪽 붉은 러그, 비서는 주인공 왼쪽 뒤. 배경 내 발 위치(0~1).</summary>
        public Vector2 officeChefFeet=new Vector2(.39f,.14f), officeSecretaryFeet=new Vector2(.23f,.18f), officeBossFeet=new Vector2(.71f,.14f);
        /// <summary>프론트 조정: 월드 단위 고정 키. 대표는 책상/의자 포함 크기이며 별도 가구를 만들지 않는다.</summary>
        public float officeChefHeight=2.4f, officeSecretaryHeight=2.9f, officeBossHeight=3.5f;
        /// <summary>프론트 조정: 화면/공원 음향의 페이드 시간(초). 메뉴 정지 중에는 진행하지 않는다.</summary>
        public float fadeSeconds=.7f;
    }
}
