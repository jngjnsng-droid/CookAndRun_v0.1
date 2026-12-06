using System;
namespace CookAndRun.Progression
{
    /// <summary>B 표현 읽기: 벤치 대기 → 탈취 → 놀람 → 직접 추격 → 줄다리기 순서.</summary>
    public enum ThiefEncounterPhase { Waiting, Snatching, Surprised, Chasing, Tugging, Won, Lost }
    /// <summary>B가 실제 지도 지형에 등록하는 회피 지점 종류. 전봇대는 매달림, 담벽은 꼭대기 착지.</summary>
    public enum ThiefClimbKind { Pole, Wall }
    /// <summary>B 지형 연결: X는 접촉점 월드 좌표, Height는 보도 발 기준 높이(월드 단위). 실제 원화/지형에 맞춰 등록한다.</summary>
    public sealed class ThiefClimbSpot
    {
        /// <summary>B 지도 담당 읽기: 전봇대 손 접점 또는 담벽 발 중앙의 월드 X.</summary>
        public double X {get;}
        /// <summary>B 표시 담당 읽기: 보도 발 기준 월드 높이. 0 이하/4 초과 값은 관리자 등록에서 거부한다.</summary>
        public double Height {get;}
        /// <summary>B 포즈 담당 읽기: Pole은 매달리기, Wall은 상단 서기다.</summary>
        public ThiefClimbKind Kind {get;}
        /// <summary>B가 씬 시작에 실제 지도 좌표로 생성한다. x/height는 월드 단위, kind는 지형 종류.
        /// 생성한 값은 ConfigureStage3Climbs로 전달하며 유효하지 않은 좌표는 그 등록 요청에서 false로 거부한다.</summary>
        public ThiefClimbSpot(double x,double height,ThiefClimbKind kind){X=x;Height=height;Kind=kind;}
    }
    /// <summary>B 표시 읽기: 오르기→2초 머무르기→내려오기. Wall의 Descending은 좌우 무작위 도약이다.</summary>
    public enum ThiefClimbPhase { None, Ascending, Holding, Descending }
    /// <summary>A 회차 소유 줄다리기. B는 읽기만 하고 변경은 GameFlowController로 요청한다.</summary>
    public sealed class NeighborhoodTugState
    {
        /// <summary>B 반응 재생 담당 읽기: 탈취 후 넘어짐·회복에 쓰는 게임 초. 정지/로딩은 제외하며 B는 같은 길이로 포즈를 재생한다.</summary>
        public const double SurpriseSeconds=1.8;
        /// <summary>B 표시 읽기: 최초 조우 소비 여부. 새 회차에만 false.</summary>
        public bool Encountered {get;private set;}
        /// <summary>B 입력/표현 읽기: 줄다리기 진행 여부.</summary>
        public bool Active {get;private set;}
        /// <summary>B 마무리 표현 읽기: 100 도달 승리.</summary>
        public bool Won {get;private set;}
        /// <summary>B 스토리 표시 읽기: 승리 후 경쟁사 모자가 드러난 회차 여부. 씬 왕복에서 유지하고 재도전 때 초기화한다.</summary>
        public bool IdentityRevealed {get;private set;}
        /// <summary>B 표현 읽기: 현재 연출 단계. 변경 요청은 GameFlowController를 통한다.</summary>
        public ThiefEncounterPhase Phase {get;private set;}
        /// <summary>B 입력/타이머 읽기: 탈취부터 줄다리기 종료까지 true. 추격에서는 이동만 허용한다.</summary>
        public bool InProgress => Encountered && Phase!=ThiefEncounterPhase.Won && Phase!=ThiefEncounterPhase.Lost;
        /// <summary>B 월드 표시 읽기: 도둑 발의 X좌표(월드 단위). 씬 왕복에도 보존한다.</summary>
        public double ThiefX {get;private set;}
        /// <summary>B 좌우 반전 읽기: 도망 방향, 오른쪽 +1/왼쪽 -1.</summary>
        public int EscapeDirection {get;private set;}=1;
        /// <summary>B 탈취 연출 읽기: 현재 단계 경과 게임 초. 정지/로딩은 증가하지 않는다.</summary>
        public double PhaseSeconds => phaseSeconds;
        /// <summary>B 점프 표시 읽기: 월드 높이. 공중에는 잡기 판정을 하지 않는다.</summary>
        public double JumpHeight {get;private set;}
        /// <summary>B 점프 포즈 읽기: 머리 위 회피 중 여부. 정지 때 진행하지 않는다.</summary>
        public bool IsJumping {get;private set;}
        /// <summary>B 표시 읽기: 지형 회피 단계. None이면 일반 추격/점프다.</summary>
        public ThiefClimbPhase ClimbPhase {get;private set;}
        /// <summary>B 표시 읽기: 현재 등록된 전봇대/담벽 종류.</summary>
        public ThiefClimbKind ClimbKind => climbSpot==null?ThiefClimbKind.Pole:climbSpot.Kind;
        /// <summary>B 표시 읽기: 현재 지형 접촉 X(월드). 오르기/머무르기의 손·발만 이 지점에 등록한다. 담벽 도약 중에는 ThiefX를 읽는다.</summary>
        public double ClimbX => climbSpot==null?ThiefX:climbSpot.X;
        /// <summary>B 표시 읽기: 현재 오르기/머무르기/내려오기 단계의 경과 초. 정지 때 보존한다.</summary>
        public double ClimbSeconds {get;private set;}
        /// <summary>B 퇴장 표시 읽기: 승리 후 가까운 맵 끝으로 도주 중 여부. 일반 배달 조작은 허용한다.</summary>
        public bool IsExiting {get;private set;}
        /// <summary>B 퇴장 표시 읽기: 가장 가까운 끝으로 나가는 방향(+1 우/-1 좌).</summary>
        public int ExitDirection {get;private set;}
        readonly Random random=new Random(Guid.NewGuid().GetHashCode());
        ThiefClimbSpot[] climbSpots=new ThiefClimbSpot[0];
        ThiefClimbSpot climbSpot,routeGoal;
        double routeSeconds,routeSpeed=7.2,climbCooldown,dropSpeed;
        double previousPlayerX,fatigueIn=3.5,fatigueSeconds;
        int jumps;
        double phaseSeconds,seatX,snatchX,mapLeft,mapRight,jumpSeconds,jumpCooldown,recoverySeconds;
        /// <summary>B 게이지/가방 위치 읽기: 0~100점. 시작 50, 새 F +5, 초당 -20의 조정값. 순증가에는 초당 4회 초과 입력이 필요하다.</summary>
        public double Gauge {get;private set;}=50;
        bool armed,wasHeld,exitStarted;
        internal bool RevealIdentity()
        {
            if(!Won || IdentityRevealed)return false;
            IdentityRevealed=true;return true;
        }
        internal bool ConfigureClimbs(ThiefClimbSpot[] spots)
        {
            if(Encountered || spots==null)return false;
            foreach(var s in spots)if(s==null || double.IsNaN(s.X) || double.IsInfinity(s.X) || double.IsNaN(s.Height) || double.IsInfinity(s.Height) || s.Height<=0 || s.Height>4)return false;
            climbSpots=(ThiefClimbSpot[])spots.Clone();return true;
        }
        internal bool BeginExit(double x)
        {
            if(!Won || exitStarted || mapRight<=mapLeft)return false;
            exitStarted=true;ThiefX=x;ExitDirection=x-mapLeft<=mapRight-x?-1:1;IsExiting=true;return true;
        }
        internal void AdvanceExit(double seconds,bool paused)
        {
            if(!IsExiting || paused)return;
            ThiefX+=ExitDirection*8.8*seconds;
            if(ThiefX<=mapLeft-1 || ThiefX>=mapRight+1)IsExiting=false;
        }
        internal bool Begin(bool held)
        {
            if(Encountered)return false;
            Encountered=Active=true;Phase=ThiefEncounterPhase.Tugging;Gauge=50;armed=false;wasHeld=held;return true;
        }
        internal bool Encounter(double benchX,double playerX,double leftEdge,double rightEdge)
        {
            if(Encountered)return false;
            Encountered=true;Phase=ThiefEncounterPhase.Snatching;seatX=ThiefX=benchX;
            snatchX=previousPlayerX=playerX;EscapeDirection=playerX<=benchX?1:-1;
            mapLeft=leftEdge;mapRight=rightEdge;phaseSeconds=0;return true;
        }
        internal bool BeginDeliveryChase(double x, double playerX, double leftEdge, double rightEdge)
        {
            if (Encountered || leftEdge >= rightEdge || x < leftEdge || x > rightEdge) return false;
            Encountered = true;
            Phase = ThiefEncounterPhase.Chasing;
            ThiefX = x;
            previousPlayerX = playerX;
            mapLeft = leftEdge;
            mapRight = rightEdge;
            EscapeDirection = playerX <= x ? 1 : -1;
            return true;
        }

        internal void AdvanceEncounter(double seconds,double playerX,bool held,bool paused,
            Func<double,double,double,double> clipToTerrain = null, bool canBeginTug = true)
        {
            if(!InProgress || Active)return;
            if(paused){armed=false;wasHeld=held;previousPlayerX=playerX;return;}
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            double playerStep=playerX-previousPlayerX;
            double beforeX=ThiefX;
            bool approaching=playerStep*(beforeX-previousPlayerX)>0 && Math.Abs(playerStep)>.00001;
            previousPlayerX=playerX;
            phaseSeconds+=seconds;
            if(Phase==ThiefEncounterPhase.Snatching) {
                // 일어나 접근(.32초) → 가방 접촉(.18초) → 잡아당김(.22초).
                ThiefX=seatX+(snatchX+EscapeDirection*.15-seatX)*Smooth(Math.Min(1,phaseSeconds/.32));
                if(phaseSeconds>=.72){Phase=ThiefEncounterPhase.Surprised;phaseSeconds=0;}
            } else if(Phase==ThiefEncounterPhase.Surprised) {
                MoveAway(seconds,4.3);
                if(phaseSeconds>=SurpriseSeconds){Phase=ThiefEncounterPhase.Chasing;phaseSeconds=0;}
            } else if(Phase==ThiefEncounterPhase.Chasing) {
                if(ClimbPhase!=ThiefClimbPhase.None){AdvanceClimb(seconds);return;}
                jumpCooldown=Math.Max(0,jumpCooldown-seconds);
                recoverySeconds=Math.Max(0,recoverySeconds-seconds);
                climbCooldown=Math.Max(0,climbCooldown-seconds);
                fatigueSeconds=Math.Max(0,fatigueSeconds-seconds);
                fatigueIn-=seconds;
                if(fatigueIn<=0){fatigueSeconds=.9+random.NextDouble()*.5;fatigueIn=3+random.NextDouble()*2;}
                routeSeconds-=seconds;
                if(routeSeconds<=0 && !IsJumping && recoverySeconds<=0)ChooseRoute(playerX);
                double distance=Math.Abs(playerX-ThiefX);
                bool playerInMap=playerX>=mapLeft && playerX<=mapRight;
                if(!IsJumping && playerInMap) {
                    // 지상에서는 항상 플레이어에게서 멀어지는 방향. 목표 지형도 같은 편만 사용한다.
                    EscapeDirection=playerX<=ThiefX?1:-1;
                    if(routeGoal!=null && (routeGoal.X-ThiefX)*EscapeDirection<0)routeGoal=null;
                }
                bool edge=playerInMap && (EscapeDirection>0?mapRight-ThiefX:ThiefX-mapLeft)<.8;
                // 공원의 실제 충돌체는 맵 끝과 같은 거리에서 방향 전환을 준비한다.
                if (!IsJumping && clipToTerrain != null)
                {
                    double probe = ThiefX + EscapeDirection * .8;
                    edge |= Math.Abs(clipToTerrain(ThiefX, probe, JumpHeight) - probe) > .001;
                }
                if(!IsJumping && ((jumpCooldown<=0 && fatigueSeconds<=0 && distance<=1.65) || edge)) {
                    IsJumping=true;jumpSeconds=0;jumpCooldown=3+random.NextDouble()*2.5;jumps++;
                    // 머리 위로 되넘기와 진행 방향으로 멀리 뛰기를 섞어 같은 회피 동선을 반복하지 않는다.
                    if(edge || random.NextDouble()<.7)EscapeDirection=playerX<=ThiefX?-1:1;
                }
                if(IsJumping) {
                    jumpSeconds+=seconds;
                    JumpHeight=2.25*Math.Sin(Math.PI*Math.Min(1,jumpSeconds/.7));
                    MoveAway(seconds,7.6,clipToTerrain);
                    if(jumpSeconds>=.7){IsJumping=false;JumpHeight=0;recoverySeconds=.7;}
                    return;
                }
                if(jumps>0 && climbCooldown<=0 && recoverySeconds<=0) {
                    foreach(var spot in climbSpots)if(spot.X>=mapLeft && spot.X<=mapRight && Math.Abs(ThiefX-spot.X)<.45 && (routeGoal==spot || random.NextDouble()<.65)) {
                        climbSpot=spot;ThiefX=spot.X;ClimbPhase=ThiefClimbPhase.Ascending;ClimbSeconds=0;routeGoal=null;return;
                    }
                }
                if(routeGoal!=null)EscapeDirection=routeGoal.X>=ThiefX?1:-1;
                MoveAway(seconds,recoverySeconds>0 || fatigueSeconds>0?3.8:routeSpeed,clipToTerrain);
                bool fleeing=(ThiefX-beforeX)*(beforeX-previousPlayerX)>=0;
                if(canBeginTug && phaseSeconds>=.15 && approaching && fleeing && Math.Abs(playerX-ThiefX)<=.7) {
                    Phase=ThiefEncounterPhase.Tugging;Active=true;Gauge=50;armed=false;wasHeld=held;
                }
            }
        }
        void ChooseRoute(double playerX)
        {
            routeSeconds=.7+random.NextDouble()*1.6;routeSpeed=6.8+random.NextDouble()*1.8;
            EscapeDirection=playerX<=ThiefX?1:-1;
            if(playerX<mapLeft || playerX>mapRight)EscapeDirection=random.Next(2)==0?-1:1;
            routeGoal=null;
            if(jumps>0 && climbSpots.Length>0 && climbCooldown<=0 && random.NextDouble()<.6) {
                int start=random.Next(climbSpots.Length);
                for(int i=0;i<climbSpots.Length;i++) {
                    var spot=climbSpots[(start+i)%climbSpots.Length];
                    if((spot.X-ThiefX)*EscapeDirection>=0){routeGoal=spot;break;}
                }
            }
        }
        void AdvanceClimb(double seconds)
        {
            ClimbSeconds+=seconds;
            bool wallDrop=climbSpot.Kind==ThiefClimbKind.Wall && ClimbPhase==ThiefClimbPhase.Descending;
            if(!wallDrop)ThiefX=climbSpot.X;
            if(ClimbPhase==ThiefClimbPhase.Ascending) {
                JumpHeight=climbSpot.Height*Smooth(Math.Min(1,ClimbSeconds/.65));
                if(ClimbSeconds>=.65){ClimbPhase=ThiefClimbPhase.Holding;ClimbSeconds=0;JumpHeight=climbSpot.Height;}
            } else if(ClimbPhase==ThiefClimbPhase.Holding) {
                if(ClimbSeconds>=2){
                    ClimbPhase=ThiefClimbPhase.Descending;ClimbSeconds=0;
                    if(climbSpot.Kind==ThiefClimbKind.Wall) {
                        EscapeDirection=random.Next(2)==0?-1:1;
                        if(ThiefX-mapLeft<1)EscapeDirection=1;else if(mapRight-ThiefX<1)EscapeDirection=-1;
                        dropSpeed=6.5+random.NextDouble()*2;IsJumping=true;
                    }
                }
            } else {
                double duration=wallDrop ? .8 : .55,t=Math.Min(1,ClimbSeconds/duration);
                if(wallDrop){MoveAway(seconds,dropSpeed);JumpHeight=climbSpot.Height*(1-t)+1.05*Math.Sin(Math.PI*t);}
                else JumpHeight=climbSpot.Height*(1-Smooth(t));
                if(ClimbSeconds>=duration){
                    ClimbPhase=ThiefClimbPhase.None;JumpHeight=0;IsJumping=false;climbCooldown=5+random.NextDouble()*3;
                    recoverySeconds=wallDrop ? 0 : .8;jumpCooldown=wallDrop ? .8 : 2;routeSeconds=wallDrop ? 1 : 0;routeGoal=null;
                    if(wallDrop)routeSpeed=8+random.NextDouble();
                }
            }
        }
        static double Smooth(double t) => t*t*(3-2*t);
        void MoveAway(double seconds,double speed,Func<double,double,double,double> clipToTerrain=null)
        {
            // 맵 끝에서 정지하지 않고 즉시 안쪽으로 선회한다. 큰 delta에도 경계 밖으로 나가지 않는다.
            double next=ThiefX+EscapeDirection*speed*seconds;
            if(next>=mapRight){next=mapRight-(next-mapRight);EscapeDirection=-1;}
            else if(next<=mapLeft){next=mapLeft+(mapLeft-next);EscapeDirection=1;}
            next=Math.Max(mapLeft,Math.Min(mapRight,next));
            if (clipToTerrain != null)
            {
                double reachable = clipToTerrain(ThiefX, next, JumpHeight);
                if (Math.Abs(next - reachable) > .001)
                {
                    EscapeDirection = next > ThiefX ? -1 : 1;
                    double turned = Math.Max(mapLeft, Math.Min(mapRight, reachable + EscapeDirection * Math.Abs(next - reachable)));
                    reachable = clipToTerrain(reachable, turned, JumpHeight);
                }
                next = reachable;
            }
            ThiefX=next;
        }
        internal void Tick(double seconds,bool held,bool paused)
        {
            if(!Active)return;
            if(paused){armed=false;wasHeld=held;return;}
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            Gauge=Math.Max(0,Gauge-seconds*20);
            if(Gauge>0 && armed && held && !wasHeld)Gauge=Math.Min(100,Gauge+5);
            if(!held)armed=true;
            wasHeld=held;
            if(Gauge<=0 || Gauge>=100){Active=false;Won=Gauge>=100;Phase=Won?ThiefEncounterPhase.Won:ThiefEncounterPhase.Lost;}
        }
    }
}
