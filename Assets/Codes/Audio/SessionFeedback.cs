using CookAndRun.Audio;
using CookAndRun.Progression;
using UnityEngine;

namespace CookAndRun.Feedback
{
    /// <summary>프론트 표현 전용. A의 현재 회차/시간/정산을 읽으며 장면 왕복에도 알림을 반복하지 않는다.</summary>
    [DefaultExecutionOrder(10001)] // GameFlowController가 현재 프레임의 시간 차감을 마친 뒤 읽는다.
    public sealed class SessionFeedback : MonoBehaviour
    {
        static SessionFeedback instance;
        GameFlowController flow;
        RectTransform timer, wallet, result;
        int runId = -1, chapterNumber = -1, completed, guide;
        long revenue;
        double remaining;
        bool warned30, warned10;
        ChapterResult chapter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance == null) new GameObject("Session feedback").AddComponent<SessionFeedback>();
        }
        void Awake() { instance = this; DontDestroyOnLoad(gameObject); flow = GameFlowController.EnsureExists(); }
        void OnDestroy() { if(instance==this)instance=null; }

        /// <summary>HUD 표시 담당이 현재 화면의 타이머/재화/결과 영역을 매 갱신에 연결한다. money=null이면 떠오르는 정산 금액 표시를 생략한다.
        /// 상태 변경 없이 읽으며 null/파괴된 대상은 자동 무시한다. 실제 재화·결과는 A의 값을 그대로 사용한다.</summary>
        public static void Bind(RectTransform clock, RectTransform money, RectTransform outcome)
        {
            if(instance==null)return;
            instance.timer=clock;instance.wallet=money;instance.result=outcome;
        }
        void LateUpdate()
        {
            if(flow==null || !flow.HasRun)return;
            var s=flow.Session;
            int step=(int)flow.TutorialGuide.Step;
            if(runId!=s.RunId || chapterNumber!=s.ChapterNumber) {
                GameFeedback.ClearTransient();
                runId=s.RunId;chapterNumber=s.ChapterNumber;remaining=s.RemainingSeconds;completed=s.CompletedOrders;
                revenue=s.ChapterRevenue;guide=step;warned30=warned10=false;chapter=s.LastResult;
                return;
            }
            if(s.CurrentRules.HasTimeLimit && s.State==SessionState.Playing && !s.IsPaused &&
                s.LoadingDepth==0 && !flow.IsSwitchingScene && !flow.IsClockSuspended) {
                bool crossed30 = !warned30 && remaining > 30 && s.RemainingSeconds <= 30;
                bool crossed10 = !warned10 && remaining > 10 && s.RemainingSeconds <= 10;
                warned30 |= crossed30;
                warned10 |= crossed10;
                if(crossed30 || crossed10) {
                    GameAudio.Play(crossed30 ? SoundCue.TimeWarning30 : SoundCue.TimeWarning);
                    GameFeedback.Pulse(timer,s.RemainingSeconds<=10?new Color(1,.3f,.15f):GameFeedback.Gold);
                }
                remaining=s.RemainingSeconds;
            }
            if(flow.TutorialMode) {
                if(step>guide) GameAudio.PlayThrottled(SoundCue.TutorialStep,.2f);
                guide=step; // 재도전의 뒤로 이동은 무음, 다시 달성한 단계는 실제 전진 때만 알린다.
            }
            if(s.CompletedOrders>completed) GameFeedback.Money(wallet,s.ChapterRevenue-revenue);
            completed=s.CompletedOrders;revenue=s.ChapterRevenue;
            if(s.LastResult!=null && !ReferenceEquals(chapter,s.LastResult) && result!=null && result.gameObject.activeInHierarchy) {
                chapter=s.LastResult;
                if(chapter.Passed)GameFeedback.Stamp(result);
            }
        }
    }
}
