using System.Collections;
using System.Linq;
using CookAndRun.Audio;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Flow=CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Delivery
{
    /// <summary>학교 프론트/B 연결. C 즉시 은신, F 교실 응대와 순찰 모델을 연결하고 실패 요청은 A에 위임한다.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class SchoolDeliveryController : MonoBehaviour
    {
        public Stage1DeliveryController delivery;
        public SpriteRenderer teacher,rangeGraphic,playerSprite;
        public Sprite[] walkFrames;
        public GameObject choicePanel,hidePanel,briefingPanel;
        public Button deliverButton,hideButton,cancelButton,exitButton;
        public Text choiceTitle,hint,hiddenStatus,warning,hiddenMarker;
        Text revenueLabel;
        public Button briefingButton;
        public LineRenderer rangeBorder;
        [Header("학교 조정값 · 월드 단위/초")]
        public float patrolLeft=-11f,patrolRight=11f,patrolStart=8f,speed=1.4f,detectionRange=2.5f;
        [Tooltip("초 단위 초기 조정값. 순찰 중 이 간격마다 좌/우를 추첨하며 같은 방향이면 계속 걷는다.")]
        public float directionMinSeconds=5f,directionMaxSeconds=8f;
        public SchoolPatrol Patrol {get;private set;}
        /// <summary>HUD/입력 담당 읽기: 교실 안 은신 여부. 타이머는 멈추지 않고 선생님의 감지만 제외한다.</summary>
        public bool IsHidden {get;private set;}
        public bool Choosing => choicePanel!=null && choicePanel.activeSelf;
        public bool BriefingOpen => briefingPanel!=null && briefingPanel.activeSelf;
        public bool BlocksNavigation => IsHidden || Choosing || BriefingOpen;
        Stage1Run run;
        bool briefingHeld;
        SchoolTeacherDialogue teacherDialogue;
        int previousApproachLevel;
        int briefingToken;
        float previousPlayerX,walkTime;
        int doorIndex;
        /// <summary>학교 표시/검증 담당 읽기. 1인칭 응대 경고등이며 판정 상태를 변경하지 않는다.</summary>
        public SchoolApproachLight ApproachLight {get;private set;}
        void OnEnable()
        {
            if(delivery!=null && delivery.firstPerson!=null)delivery.firstPerson.OpenChanged+=OnDeliveryViewChanged;
        }
        IEnumerator Start()
        {
            while(Stage1Run.Instance==null || Stage1Run.Instance.Batch==null)yield return null;
            run=Stage1Run.Instance;
            if(!run.IsSchool){enabled=false;yield break;}
            delivery.acceptDoorKey=false;
            Patrol=run.SchoolPatrol??(run.SchoolPatrol=new SchoolPatrol(patrolLeft,patrolRight,patrolStart,-1,speed,detectionRange,directionMinSeconds,directionMaxSeconds));
            previousPlayerX=delivery.player.position.x;
            previousApproachLevel=SchoolApproachLight.LevelAt(Patrol.SecondsToReach(previousPlayerX));
            deliverButton.onClick.AddListener(BeginDelivery);hideButton.onClick.AddListener(HideInClassroom);
            cancelButton.onClick.AddListener(CloseChoice);exitButton.onClick.AddListener(ExitClassroom);
            briefingButton.onClick.AddListener(ConfirmBriefing);
            choicePanel.SetActive(false);hidePanel.SetActive(false);briefingPanel.SetActive(false);
            ConfigurePresentation();
            teacher.sortingLayerID=playerSprite.sortingLayerID;teacher.sortingOrder=playerSprite.sortingOrder+1;
            UpdateTeacher();
            while(!CanAct && !run.Ended)yield return null;
            if(!run.Ended && !run.SchoolBriefingSeen) {
                briefingPanel.SetActive(true);delivery.SchoolInputBlocked=true;
                briefingToken=GameplayLoadingBridge.Begin();briefingHeld=true;
            }
        }
        bool CanAct => run!=null && !run.Ended && Flow.Instance!=null && Flow.Instance.CanAcceptActions;
        bool InCorridorWarningRange => Mathf.Abs(delivery.player.position.x-Patrol.X)<Patrol.Range+2;
        void Update()
        {
            if(Patrol==null)return;
            if(run.Ended || Flow.Instance.IsEndingPending){Cleanup();hint.gameObject.SetActive(false);return;}
            float playerX=delivery.player.position.x;
            bool stopped=!CanAct;
            // 1인칭 응대·등장·수령 연출 중에도 판정한다. C 은신만 감지에서 제외한다.
            bool sheltered=IsHidden;
            // 숨기 버튼을 누르기 전에 이미 시야에 들어왔다면 발각이다. F로 경계 진입을 취소할 수 없다.
            if(CanAct && !sheltered && !stopped && Patrol.Sees(playerX)) {Caught();return;}
            if(Patrol.Tick(Time.deltaTime,previousPlayerX,playerX,sheltered,stopped)){Caught();return;}
            previousPlayerX=playerX;
            if(!stopped)walkTime+=Time.deltaTime;
            UpdateTeacher();
            hint.gameObject.SetActive(CanAct && !sheltered && !Choosing && !delivery.IsModalOpen);
            if(hint.gameObject.activeSelf)hint.text=$"학교 · 성공 {Flow.Instance.Session.AccurateOrders} / 3건 · 처리 {Flow.Instance.Session.CompletedOrders}";
            if(revenueLabel!=null)revenueLabel.text=hint.text;
            if(IsHidden)hiddenStatus.text=SchoolOrderWording.Destination((101+doorIndex).ToString())+" · 숨어 있어요\n선생님이 지나가면 C로 나오세요";
            if(!CanAct)return;
            var k=Keyboard.current;if(k==null)return;
            if(IsHidden) {
                if(k.cKey.wasPressedThisFrame)ExitClassroom();
                return;
            }
            if(Choosing) {
                if(k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame)BeginDelivery();
                else if(k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame)HideInClassroom();
                else if(k.escapeKey.wasPressedThisFrame){Flow.Instance.ConsumePauseShortcut();CloseChoice();}
            } else if(!delivery.IsModalOpen) {
                if(k.cKey.wasPressedThisFrame)HideInClassroom();
                else if(k.fKey.wasPressedThisFrame)BeginDelivery();
            }
        }
        void UpdateTeacher()
        {
            var position=teacher.transform.position;position.x=Patrol.X;teacher.transform.position=position;
            teacher.flipX=Patrol.Direction<0;
            if(walkFrames!=null && walkFrames.Length>0)teacher.sprite=walkFrames[(int)(walkTime*6)%walkFrames.Length];
            float edge=Patrol.X+Patrol.Direction*Patrol.Range;
            rangeGraphic.transform.position=new Vector3((Patrol.X+edge)*.5f,-2.08f,0);
            rangeGraphic.size=new Vector2(Patrol.Range,.16f);
            bool near=!IsHidden && !BriefingOpen && InCorridorWarningRange;
            rangeGraphic.color=new Color(1,.18f,.06f,near?.75f:.5f);
            float arrowBase=edge-Patrol.Direction*.27f;
            rangeBorder.SetPositions(new[]{new Vector3(Patrol.X,-2.08f,0),new Vector3(edge,-2.08f,0),new Vector3(arrowBase,-1.91f,0),new Vector3(edge,-2.08f,0),new Vector3(arrowBase,-2.25f,0)});
            rangeBorder.startColor=rangeBorder.endColor=near?new Color(1,.22f,.05f):new Color(1,.48f,.08f);
            warning.gameObject.SetActive(near && CanAct && !delivery.IsSchoolFirstPersonOpen);
            hiddenMarker.gameObject.SetActive(IsHidden);
            if(IsHidden) {
                var root=(RectTransform)hiddenMarker.canvas.transform;
                var point=Camera.main.WorldToViewportPoint(delivery.doors[doorIndex].position+Vector3.up*1.4f);
                hiddenMarker.rectTransform.anchoredPosition=new Vector2(root.rect.xMin+point.x*root.rect.width,root.rect.yMin+point.y*root.rect.height);
            }
        }
        void Caught()
        {
            if(Flow.Instance.ReportSchoolDetection(run.AttemptToken))Cleanup();
        }
        /// <summary>프론트 도착 안내 확인: 이번 회차에만 기억하고 소유한 로딩 토큰을 해제한다.</summary>
        public void ConfirmBriefing() {
            if(!BriefingOpen)return;
            run.SchoolBriefingSeen=true;briefingPanel.SetActive(false);ReleaseBriefing();delivery.SchoolInputBlocked=false;
        }
        void ReleaseBriefing(){if(briefingHeld)GameplayLoadingBridge.End(briefingToken);briefingHeld=false;}
        /// <summary>구버전 선택창 연결 호환: F와 같이 배달 가방을 연다.</summary>
        public void OpenChoice()
        {
            BeginDelivery();
        }
        /// <summary>프론트 F: 가까운 교실의 배달 가방을 연다. 선택 중에도 순찰과 영업 시간은 흐른다.</summary>
        public void BeginDelivery()
        {
            if(!CanAct || IsHidden || !delivery.CanStartInteraction)return;
            if(Patrol.Sees(delivery.player.position.x)){Caught();return;}
            choicePanel.SetActive(false);delivery.SchoolInputBlocked=false;Flow.Instance.SetBusinessClockSuspended(this,false);
            delivery.OpenInteraction();
        }
        public void CloseChoice()
        {
            if(!Choosing)return;
            choicePanel.SetActive(false);delivery.SchoolInputBlocked=false;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
            GameAudio.Play(SoundCue.Cancel);
        }
        /// <summary>프론트 C: 가까운 문 앞·경계 밖에서 즉시 플레이어만 감춘다. 문짝/좌표는 바꾸지 않는다.
        /// 은신 중 순찰/영업 시간은 계속 진행하며 주문·음식·재화는 변경하지 않는다.</summary>
        public void HideInClassroom()
        {
            if(!CanAct || IsHidden || !delivery.CanStartInteraction)return;
            if(Patrol.Sees(delivery.player.position.x)){Caught();return;}
            doorIndex=Enumerable.Range(0,delivery.doors.Length).OrderBy(i=>Mathf.Abs(delivery.player.position.x-delivery.doors[i].position.x)).First();
            choicePanel.SetActive(false);delivery.SchoolInputBlocked=true;
            IsHidden=true;playerSprite.enabled=false;hidePanel.SetActive(true);
            Flow.Instance.SetBusinessClockSuspended(this,false);
        }
        /// <summary>프론트 C/나가기 버튼: 같은 문 앞으로 복귀한다. 경계가 지나가지 않았다면 즉시 발각된다.
        /// 은신 중 시간 종료/일시정지/전환 중은 무시한다.</summary>
        public void ExitClassroom()
        {
            if(!CanAct || !IsHidden)return;
            IsHidden=false;hidePanel.SetActive(false);playerSprite.enabled=true;
            delivery.SchoolInputBlocked=false;previousPlayerX=delivery.player.position.x;
            if(Patrol.Sees(previousPlayerX))Caught();
        }
        void LateUpdate()
        {
            if(run==null || run.Ended || Flow.Instance==null || Flow.Instance.IsEndingPending)
            {
                if(ApproachLight!=null)ApproachLight.Refresh(false,float.PositiveInfinity);
                if(teacherDialogue!=null)teacherDialogue.Hide();
                return;
            }
            bool atDoor=delivery.IsSchoolFirstPersonOpen && delivery.firstPerson.Phase!=DeliveryPresentationPhase.Finished;
            bool canWarn=!BriefingOpen && !IsHidden;
            float seconds=Patrol!=null?Patrol.SecondsToReach(delivery.player.position.x):float.PositiveInfinity;
            if(ApproachLight!=null)ApproachLight.Refresh(atDoor && canWarn,seconds);
            if(CanAct && Patrol!=null) UpdateApproachWarning(seconds,atDoor && canWarn);
            if((!atDoor || !CanAct || !canWarn) && teacherDialogue!=null)teacherDialogue.Hide();
            if(BriefingOpen)SchoolIllustratedGuide.Fit((RectTransform)briefingPanel.transform);
            if(BlocksNavigation) {
                delivery.SchoolInputBlocked=true;delivery.view.SetPrompt(false);
                if(run.hud.navigation!=null)run.hud.navigation.SetActive(false);
                run.hud.orders.gameObject.SetActive(false);
            }
        }
        void OnDeliveryViewChanged(bool open)
        {
            if(!open)
            {
                StopApproachWarning();
                return;
            }
            if(Patrol==null)return;
            // 화면을 연 순간의 단계부터 비교해 진입 전에 지난 전환은 출력하지 않는다.
            previousApproachLevel=SchoolApproachLight.LevelAt(Patrol.SecondsToReach(delivery.player.position.x));
        }
        void UpdateApproachWarning(float seconds, bool inDeliveryView)
        {
            int lastLevel=previousApproachLevel;
            previousApproachLevel=SchoolApproachLight.LevelAt(seconds);
            if(!inDeliveryView)return;

            if(lastLevel==SchoolApproachLight.ClearLevel && previousApproachLevel==SchoolApproachLight.NoticeLevel)
                PlayApproachWarning(SoundCue.TeacherApproach7,"거기, 교실로 들어가!");
            else if(lastLevel==SchoolApproachLight.NoticeLevel && previousApproachLevel==SchoolApproachLight.UrgentLevel)
                PlayApproachWarning(SoundCue.TeacherApproach5,"너 누구야?");
        }
        void PlayApproachWarning(SoundCue cue,string words)
        {
            GameAudio.Play(cue);
            // 음소거 여부와 관계없이 같은 접근 이벤트에서 대사를 읽을 수 있어야 한다.
            if(teacherDialogue!=null)teacherDialogue.Show(words);
        }
        void StopApproachWarning()
        {
            if(teacherDialogue!=null)teacherDialogue.Hide();
            GameAudio.StopSchoolApproachWarning();
        }
        void Cleanup()
        {
            StopAllCoroutines();IsHidden=false;
            StopApproachWarning();
            if(choicePanel!=null)choicePanel.SetActive(false);
            if(hidePanel!=null)hidePanel.SetActive(false);
            if(briefingPanel!=null)briefingPanel.SetActive(false);
            if(warning!=null)warning.gameObject.SetActive(false);
            if(hiddenMarker!=null)hiddenMarker.gameObject.SetActive(false);
            if(hint!=null)hint.gameObject.SetActive(false);
            if(ApproachLight!=null)ApproachLight.Refresh(false,float.PositiveInfinity);
            ReleaseBriefing();
            if(playerSprite!=null)playerSprite.enabled=true;
            if(delivery!=null)delivery.SchoolInputBlocked=false;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
        }
        void OnDisable()
        {
            if(delivery!=null && delivery.firstPerson!=null)delivery.firstPerson.OpenChanged-=OnDeliveryViewChanged;
            Cleanup();
        }
        void ConfigurePresentation()
        {
            var light=new GameObject("SchoolApproachLight",typeof(RectTransform),typeof(SchoolApproachLight));
            light.transform.SetParent(delivery.view.transform,false);ApproachLight=light.GetComponent<SchoolApproachLight>();ApproachLight.Initialize();
            var dialogue=new GameObject("SchoolTeacherDialogue",typeof(RectTransform),typeof(Image),typeof(CanvasGroup),typeof(SchoolTeacherDialogue));
            dialogue.transform.SetParent(warning.transform.parent,false);
            teacherDialogue=dialogue.GetComponent<SchoolTeacherDialogue>();
            teacherDialogue.Initialize(this);
            rangeBorder.positionCount=5;rangeBorder.loop=false;rangeBorder.widthMultiplier=.045f;
            hint.rectTransform.sizeDelta=new Vector2(420,44);
            hint.rectTransform.anchoredPosition=new Vector2(0,-282);
            var hintBoard=new GameObject("SchoolRevenuePanel",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            hintBoard.SetParent(hint.transform,false);DeliverySharedArtwork.Place(hintBoard,Vector2.zero,new Vector2(456,54));DeliverySharedArtwork.Panel(hintBoard.gameObject);
            revenueLabel=DeliverySharedArtwork.Label(hintBoard,"Revenue","",Vector2.zero,new Vector2(420,44),21);revenueLabel.alignment=TextAnchor.MiddleCenter;
            // 기존 Text는 상태/표시값을 유지하고 그림 위의 라벨이 이를 읽는다.
            hint.color=Color.clear;
            // 행동 선택과 은신 중에도 선생님이 지나는 바닥을 가리지 않는다.
            ((RectTransform)choicePanel.transform).anchoredPosition=new Vector2(0,118);
            ((RectTransform)hidePanel.transform).anchoredPosition=new Vector2(0,180);
            ((RectTransform)hidePanel.transform).sizeDelta=new Vector2(620,118);
            hiddenStatus.rectTransform.sizeDelta=new Vector2(590,56);hiddenStatus.rectTransform.anchoredPosition=new Vector2(0,25);hiddenStatus.fontSize=18;
            ((RectTransform)exitButton.transform).anchoredPosition=new Vector2(0,-31);
            ((RectTransform)exitButton.transform).sizeDelta=new Vector2(290,42);
            DeliverySharedArtwork.Panel(hidePanel);DeliverySharedArtwork.Action(exitButton,"복도로 나오기",null,SchoolGuideArt.Load().KeyC);
            hiddenMarker.text="문 뒤에 숨어 있어요";hiddenMarker.fontSize=18;
            SchoolIllustratedGuide.Build((RectTransform)briefingPanel.transform,false,briefingButton);
        }
    }
}
