using System;
using UnityEngine;
namespace CookAndRun.Opening
{
    /// <summary>프론트 연출 담당: Resources/Stage3EndingSettings에서 조절. 시간은 초, 프레임 번호는 1~12.
    /// 주문·재화·해금 변경은 GameFlowController만 담당한다. 누락 스프라이트는 주방 복귀 후 결과로 연결한다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage 3 Ending")]
    public sealed class Stage3EndingSettings:ScriptableObject
    {
        [Serializable]
        public sealed class Beat
        {
            [Range(1,12)] public int firstFrame,lastFrame;
            [TextArea] public string line;
            [Min(0)] public float readSeconds,afterSeconds;
            public Beat(int first,int last,string text,float read,float after=0)
            {firstFrame=first;lastFrame=last;line=text;readSeconds=read;afterSeconds=after;}
        }
        public Sprite[] characterFrames;
        [Tooltip("확정 경쟁사 이름 없음. 기획 확정 뒤 이 값만 교체한다.")]
        public string competitorName="OO햄버거";
        public Beat[] beats={
            new Beat(1,2,"휴… 어떻게든 배달은 다 끝냈네.",2.5f,.2f),
            new Beat(3,3,"내가 본 게 맞다면…",1.8f,.2f),
            new Beat(4,7,"아까 그 사람, 뉴스에서…",2f,.1f),
            new Beat(7,7,"{competitor} 대표 옆에 있던 사람 같은데…",3.2f,.3f),
            new Beat(8,10,"이게 어떻게 된 일이지?",2f,.3f),
            new Beat(11,12,"……내일은 별일 없어야 할 텐데.",2.7f,0)};
        public float[] frameSeconds={.25f,.45f,.3f,.18f,.18f,.2f,.35f,.3f,.25f,.4f,.35f,.4f};
        [Min(1)] public float charactersPerSecond=12;
        [Min(0)] public float fadeSeconds=.4f,zoomSeconds=.8f;
        [Range(.5f,1)] public float zoomRatio=.82f;
        [Min(1)] public float referenceHeightPixels=277;
        [Min(.1f)] public float characterScale=.97f;
        public Vector2 actorOffset;
        public bool faceLeft=true,allowSpaceSkip=true;

        [Header("추가 엔딩: 골목 독백 → 소등 주방 잠입 → 암전 소동")]
        public Sprite alleyBackground,nightKitchenBackground;
        public Sprite[] thiefPlanFrames,thiefLaughFrames,thiefWalkFrames,thiefLookFrames;
        public Beat[] thiefBeats={
            new Beat(1,4,"이대로 돌아가면 대표님이 분명 뭐라고 하실 텐데...",4.5f,.2f),
            new Beat(5,8,"이 가게 주인은 뭔가 상대하기 까다롭단 말이지...",4.5f,.2f),
            new Beat(9,12,"어쩔 수 없지, 그 방법을 쓰는 수밖에...",3.7f,.2f)};
        [Min(0)] public float thiefTransitionSeconds=.8f,thiefPoseSeconds=.22f;
        [Min(0)] public float alleyLaughSeconds=1.8f,kitchenLaughSeconds=1.5f,laughFrameSeconds=.18f,lookSeconds=.5f;
        [Min(0)] public float blackoutSeconds=.5f,blackSilenceSeconds=.35f,commotionSeconds=2.6f,lastSilenceSeconds=1f;
        [Tooltip("시트별 고정 몸체 기준 높이(px). 걷기는 굽힌 무릎을 펴지 않도록 웃기 시트와 같은 기준을 쓴다.")]
        public float planHeightPixels=452,laughHeightPixels=672,walkHeightPixels=672,lookHeightPixels=671;
        [Tooltip("기존 주인공 실제 키에 대한 도둑 키 비율. 모든 장면에서 같은 월드 키를 유지한다.")]
        [Min(.1f)] public float thiefHeightRatio=1.25f;
        [Range(.25f,.55f)] public float alleyActorScreenHeight=.42f;
        [Range(.1f,.3f)] public float alleyFootViewportY=.18f;
        [Range(.3f,.75f)] public float kitchenDestinationViewportX=.58f;
        [Tooltip("초당 이동하는 캐릭터 키 수 / 6프레임 한 주기에 이동하는 키 수. 이동 거리에 프레임을 동기화한다.")]
        [Min(.1f)] public float walkHeightsPerSecond=.85f,walkStrideHeights=1f;
        public Color thiefNightTint=new Color(.78f,.83f,.94f,1);
        [Header("선택 음원: 없으면 무음으로 같은 타이밍 진행")]
        public AudioClip laughSound;
        [Range(0,1)] public float laughVolume=.15f;
        [Serializable]
        public sealed class NoiseCue
        {
            public string label;
            public AudioClip clip;
            [Min(0)] public float atSeconds;
            [Range(0,1)] public float volume=.35f;
            public NoiseCue(string name,float time){label=name;atSeconds=time;}
        }
        public NoiseCue[] noises={new NoiseCue("덜컹",0),new NoiseCue("쨍그랑 (유리 음원 연결 필요)",.7f),
            new NoiseCue("우당탕 1",1.3f),new NoiseCue("우당탕 2",1.75f),new NoiseCue("우당탕 3",2.25f)};

    }
}
