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
            new Beat(11,12,"……내일은 별일 없어야 할 텐데.",2.7f,2f)};
        public float[] frameSeconds={.25f,.45f,.3f,.18f,.18f,.2f,.35f,.3f,.25f,.4f,.35f,.4f};
        [Min(1)] public float charactersPerSecond=12;
        [Min(0)] public float fadeSeconds=.4f,zoomSeconds=.8f,finalFadeSeconds=1.6f;
        [Range(.5f,1)] public float zoomRatio=.82f;
        [Min(1)] public float referenceHeightPixels=277;
        [Min(.1f)] public float characterScale=.97f;
        public Vector2 actorOffset;
        public bool faceLeft=true,allowSpaceSkip=true;
    }
}
