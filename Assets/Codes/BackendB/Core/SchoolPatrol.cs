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
        public SchoolPatrol(float left, float right, float start, int direction, float speed, float range)
        {
            if (float.IsNaN(left+right+start+speed+range) || float.IsInfinity(left+right+start+speed+range) ||
                left>=right || speed<=0 || range<=0) throw new ArgumentOutOfRangeException();
            Left=left;Right=right;X=Math.Max(left,Math.Min(right,start));Direction=direction<0?-1:1;Speed=speed;Range=range;
        }
        /// <summary>B 입력 담당: 전방 경계 안인지 확인. 숨은 상태는 이 계산 전에 제외한다.</summary>
        public bool Sees(float playerX) { float distance=(playerX-X)*Direction;return distance>=0 && distance<=Range; }
        /// <summary>B가 진행 가능한 프레임에 한 번 호출. 초/월드 좌표 단위이며 정지하면 이동·감지 모두 하지 않는다.
        /// 숨었을 때도 이동은 계속하고 감지만 제외한다. 빠른 이동으로 경계를 통과하는 경우도 검사한다.</summary>
        public bool Tick(float seconds,float previousPlayerX,float playerX,bool hidden,bool stopped)
        {
            if (stopped || seconds<=0)return false;
            if(float.IsNaN(seconds) || float.IsInfinity(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
            float remaining=seconds,elapsed=0;
            while(remaining>0) {
                float toEdge=(Direction>0?Right-X:X-Left)/Speed;
                if(toEdge<.00001f){Direction=-Direction;continue;}
                float dt=Math.Min(remaining,toEdge),next=X+Direction*Speed*dt;
                float p0=previousPlayerX+(playerX-previousPlayerX)*(elapsed/seconds);
                float p1=previousPlayerX+(playerX-previousPlayerX)*((elapsed+dt)/seconds);
                float a=(p0-X)*Direction,b=(p1-next)*Direction;
                if(!hidden && Math.Max(a,b)>=0 && Math.Min(a,b)<=Range)return true;
                X=next;elapsed+=dt;remaining-=dt;
                if(dt>=toEdge)Direction=-Direction;
            }
            return false;
        }
    }
}
