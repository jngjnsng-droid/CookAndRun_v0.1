using System;
using UnityEngine;

namespace CookAndRun.Opening
{
    /// <summary>프론트: 5번 최종 엔딩 표현 설정. 에셋/대사/초 단위 시간만 연결하며 승패·재화는 A가 관리한다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage 5 Ending")]
    public sealed class Stage5EndingSettings : ScriptableObject
    {
        /// <summary>프론트: 재생 전에 연결. 각 시트는 좌상단부터 1~8번(사회자 반응은 1~2번), 발 피벗/고정 PPU를 사용한다.</summary>
        public Sprite[] chef, rival, homeChef, hostReaction;
        /// <summary>프론트: 기존 오프닝 설정 및 원래 주방, 증거/기사/폐점 외관. 원본 비율로 표시하며 누락 시 결과 화면으로 복구한다.</summary>
        public Stage5OpeningSettings opening;
        public Sprite homeKitchen, evidence, firstNews, closureNews, closedStore;
        /// <summary>프론트: 기존 주문 알림 클립. 마지막 독백에서 한 번만 재생하며 실제 주문은 만들지 않는다.</summary>
        public AudioClip orderSound;
        /// <summary>프론트: 대사 프레임(1부터), 전체 표시 후 유지 시간(초). 마지막 문장은 기획상 고정한다.</summary>
        public Line[] lines = {
            new Line("드디어 결과가 나왔습니다!",1,3),
            new Line("오늘 대결의 승자는……",5,3),
            new Line("바로, 도전자입니다!",7,3),
            new Line("약속은 지켜주세요.",4,3),
            new Line("이제 우리 가게는 더 이상 건드리지 않는 거예요.",4,4.5f),
            new Line("흥! 한 번 이겼다고 뭐라도 된 줄 아나?",4,4),
            new Line("네 가게 하나쯤 없애는 건 일도 아니야.",5,4),
            new Line("저도 이렇게까지는 안 하려고 했는데…",6,4),
            new Line("직접 자초하신 겁니다.",7,3),
            new Line("너… 그걸 어떻게…!",7,3),
            new Line("……이제 정말 끝났구나.",2,3),
            new Line("힘들게 시작한 가게인데…",5,3),
            new Line("지켜낼 수 있어서 다행이야.",6,3)
        };
        /// <summary>프론트: 모두 unscaled 초. 대사는 즉시 완성 표시하며 글자 수/charactersPerSecond보다 짧게 넘기지 않는다.</summary>
        public float fadeSeconds=.7f, suspenseSeconds=.9f, joySeconds=1, silenceSeconds=.6f,
            evidenceSeconds=2, newsSeconds=4.5f, daysLaterSeconds=1.3f, exteriorSeconds=2.5f,
            poseSeconds=.4f, sendSeconds=.8f, quietSeconds=.8f, finalHoldSeconds=2, finalFadeSeconds=1.8f,
            charactersPerSecond=12;
        /// <summary>프론트: 원래 주방 배경 내 발 위치(0~1)와 배경 높이 대비 캐릭터 키. 프레임별 스케일 변경은 하지 않는다.</summary>
        public Vector2 homePosition=new Vector2(.5f,.15f);
        public float homeHeight=.36f;
        [Serializable]
        public sealed class Line
        {
            [TextArea] public string text;
            [Range(1,8)] public int frame;
            [Min(0)] public float seconds;
            public Line(string text,int frame,float seconds){this.text=text;this.frame=frame;this.seconds=seconds;}
        }
    }
}
