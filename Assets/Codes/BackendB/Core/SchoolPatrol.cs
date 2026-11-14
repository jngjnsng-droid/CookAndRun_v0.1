using System;

namespace CookAndRun.Delivery
{
    /// <summary>학교 복도의 순찰·시야 계산. 화면/시간/정산을 변경하지 않는 B 모델이다.</summary>
    public sealed class SchoolPatrol
    {
        public float X { get; private set; }
        public int Direction { get; private set; }
        public float Left { get; }
        public float Right { get; }
        public float Speed { get; }
        public float Range { get; }
        readonly Random random;
        readonly float decisionMinSeconds,decisionMaxSeconds;
        float untilDecision;
        /// <summary>B 생성 담당: 경계/시작/범위는 월드 단위, 속도는 단위/초, 방향 추첨 간격은 초다.
        /// seed는 재현용이며 생략하면 회차별 난수를 사용한다. 잘못된 범위/간격은 예외로 거절한다.
        /// 같은 인스턴스를 씬 왕복에 보존해 이동 방향·남은 추첨 시간을 재설정하지 않는다.</summary>
        public SchoolPatrol(float left, float right, float start, int direction, float speed, float range,
            float decisionMinSeconds=5f,float decisionMaxSeconds=8f,int? seed=null)
        {
            if (float.IsNaN(left+right+start+speed+range) || float.IsInfinity(left+right+start+speed+range) ||
                left>=right || speed<=0 || range<=0 || float.IsNaN(decisionMinSeconds+decisionMaxSeconds) ||
                float.IsInfinity(decisionMinSeconds+decisionMaxSeconds) || decisionMinSeconds<=0 || decisionMaxSeconds<decisionMinSeconds)
                throw new ArgumentOutOfRangeException();
            Left=left;Right=right;X=Math.Max(left,Math.Min(right,start));Direction=direction<0?-1:1;Speed=speed;Range=range;
            this.decisionMinSeconds=decisionMinSeconds;this.decisionMaxSeconds=decisionMaxSeconds;
            random=seed.HasValue?new Random(seed.Value):new Random();ScheduleDecision();
        }
        void ScheduleDecision() { untilDecision=decisionMinSeconds+(float)random.NextDouble()*(decisionMaxSeconds-decisionMinSeconds); }
        /// <summary>B 입력 담당: 전방 경계 안인지 확인. 숨은 상태는 이 계산 전에 제외한다.</summary>
        public bool Sees(float playerX) { float distance=(playerX-X)*Direction;return distance>=0 && distance<=Range; }
        /// <summary>경고 표시 담당이 매 프레임 읽는 직선 거리 기준 시간(초). targetX는 플레이어의 월드 X다.
        /// 현재 이동 방향/경계 범위/향후 방향 추첨과 무관하게 |targetX-X|/Speed를 반환한다.
        /// 잘못된 좌표는 PositiveInfinity, 같은 위치는 0이다. 위치·난수·시계·발각 판정은 바꾸지 않는다.</summary>
        public float SecondsToReach(float targetX)
        {
            if(float.IsNaN(targetX) || float.IsInfinity(targetX))return float.PositiveInfinity;
            return Math.Abs(targetX-X)/Speed;
        }
        /// <summary>B가 진행 가능한 프레임에 한 번 호출. 초/월드 좌표 단위이며 정지하면 이동·감지 모두 하지 않는다.
        /// 숨었을 때도 이동/방향 추첨은 계속하고 감지만 제외한다. 정지 중에는 추첨 시간도 보존한다.
        /// 벽에서는 복도 안쪽으로 돌고 중간에서도 방향을 추첨한다. 빠른 이동과 회전 직후의 시야도 검사한다.</summary>
        public bool Tick(float seconds,float previousPlayerX,float playerX,bool hidden,bool stopped)
        {
            if (stopped || seconds<=0)return false;
            if(float.IsNaN(seconds) || float.IsInfinity(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
            float remaining=seconds,elapsed=0;
            while(remaining>0) {
                float toEdge=(Direction>0?Right-X:X-Left)/Speed;
                if(toEdge<.00001f){Direction=-Direction;ScheduleDecision();continue;}
                float dt=Math.Min(remaining,Math.Min(toEdge,untilDecision)),next=X+Direction*Speed*dt;
                float p0=previousPlayerX+(playerX-previousPlayerX)*(elapsed/seconds);
                float p1=previousPlayerX+(playerX-previousPlayerX)*((elapsed+dt)/seconds);
                float a=(p0-X)*Direction,b=(p1-next)*Direction;
                if(!hidden && Math.Max(a,b)>=0 && Math.Min(a,b)<=Range)return true;
                X=Math.Max(Left,Math.Min(Right,next));elapsed+=dt;remaining-=dt;untilDecision-=dt;
                if(dt>=toEdge) {Direction=-Direction;ScheduleDecision();}
                else if(untilDecision<=.00001f) {Direction=random.Next(2)==0?-1:1;ScheduleDecision();}
                // 추첨이 프레임 끝에 발생해도 새 방향의 경계를 즉시 반영한다.
                if(!hidden && Sees(p1))return true;
            }
            return false;
        }
    }
}
