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
    /// <summary>학교 프론트/B 연결. 저장된 교실 메뉴/창문 화면과 순찰 모델을 연결하고 실패 요청은 A에 위임한다.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class SchoolDeliveryController : MonoBehaviour
    {
        public Stage1DeliveryController delivery;
        public SpriteRenderer teacher,rangeGraphic,playerSprite;
        public Sprite[] walkFrames;
        public GameObject choicePanel,hidePanel,briefingPanel;
        public Button deliverButton,hideButton,cancelButton,exitButton;
        public Text choiceTitle,hint,hiddenStatus,warning,hiddenMarker;
        public Button briefingButton;
        public LineRenderer rangeBorder;
        [Header("학교 조정값 · 월드 단위/초")]
        public float patrolLeft=-11f,patrolRight=11f,patrolStart=8f,speed=1.4f,detectionRange=2.5f;
        [Tooltip("초 단위 초기 조정값. 순찰 중 이 간격마다 좌/우를 추첨하며 같은 방향이면 계속 걷는다.")]
        public float directionMinSeconds=4f,directionMaxSeconds=7f;
        public SchoolPatrol Patrol {get;private set;}
        /// <summary>HUD/입력 담당 읽기: 교실 안 은신 여부. 타이머는 멈추지 않고 선생님의 감지만 제외한다.</summary>
        public bool IsHidden {get;private set;}
        public bool Choosing => choicePanel!=null && choicePanel.activeSelf;
        public bool BriefingOpen => briefingPanel!=null && briefingPanel.activeSelf;
        public bool BlocksNavigation => IsHidden || Choosing || BriefingOpen;
        Stage1Run run;
        bool briefingHeld;
        int briefingToken;
        float previousPlayerX,walkTime;
        bool transitioning;
        int doorIndex;
        SchoolHidingPresentation hidingPresentation;
        IEnumerator Start()
        {
            while(Stage1Run.Instance==null || Stage1Run.Instance.Batch==null)yield return null;
            run=Stage1Run.Instance;
            if(!run.IsSchool){enabled=false;yield break;}
            delivery.acceptDoorKey=false;
            Patrol=run.SchoolPatrol??(run.SchoolPatrol=new SchoolPatrol(patrolLeft,patrolRight,patrolStart,-1,speed,detectionRange,directionMinSeconds,directionMaxSeconds));
            previousPlayerX=delivery.player.position.x;
            deliverButton.onClick.AddListener(BeginDelivery);hideButton.onClick.AddListener(HideInClassroom);
            cancelButton.onClick.AddListener(CloseChoice);exitButton.onClick.AddListener(ExitClassroom);
            briefingButton.onClick.AddListener(ConfirmBriefing);
            choicePanel.SetActive(false);hidePanel.SetActive(false);briefingPanel.SetActive(false);
            ConfigurePresentation();
            hidingPresentation=gameObject.AddComponent<SchoolHidingPresentation>();
            UpdateTeacher();
            while(!CanAct && !run.Ended)yield return null;
            if(!run.Ended && !run.SchoolBriefingSeen) {
                briefingPanel.SetActive(true);delivery.SchoolInputBlocked=true;
                briefingToken=GameplayLoadingBridge.Begin();briefingHeld=true;
            }
        }
        bool CanAct => run!=null && !run.Ended && Flow.Instance!=null && Flow.Instance.CanAcceptActions;
        void Update()
        {
            if(Patrol==null)return;
            if(run.Ended || Flow.Instance.IsEndingPending){Cleanup();hint.gameObject.SetActive(false);return;}
            float playerX=delivery.player.position.x;
            bool stopped=!CanAct;
            // 경계 밖에서 숨기 요청을 수락한 뒤에는 문 열림 연출 중에도 보호한다.
            // 연출 입력 잠금은 선생님의 이동·방향 추첨을 멈추는 조건이 아니다.
            // 상호작용 창 자체로 순찰/발각을 막지 않는다. 학생 응대 화면과 자동 연출만 복도 밖으로 취급한다.
            bool sheltered=IsHidden || transitioning || delivery.ProtectsFromSchoolDetection;
            // 숨기 버튼을 누르기 전에 이미 시야에 들어왔다면 발각이다. F로 경계 진입을 취소할 수 없다.
            if(CanAct && !sheltered && !stopped && Patrol.Sees(playerX)) {Caught();return;}
            if(Patrol.Tick(Time.deltaTime,previousPlayerX,playerX,sheltered,stopped)){Caught();return;}
            previousPlayerX=playerX;
            if(!stopped)walkTime+=Time.deltaTime;
            UpdateTeacher();
            hint.gameObject.SetActive(CanAct && !sheltered && !Choosing && !delivery.IsModalOpen);
            if(hint.gameObject.activeSelf)hint.text=$"학교 · 수익 {Flow.Instance.Session.ChapterRevenue:N0} / 30,000원\n"+
                (delivery.CanStartInteraction?"F  교실 문 · 배달 / 숨기":"A/D 걷기 · 빨간 경계에 닿기 전에 교실에 숨으세요");
            if(IsHidden)hiddenStatus.text=SchoolOrderWording.Destination((101+doorIndex).ToString())+" 문 뒤에 숨었어요\n선생님이 지나가면 F로 나가기 · 시간은 계속 흐릅니다";
            if(!CanAct || transitioning)return;
            var k=Keyboard.current;if(k==null)return;
            if(IsHidden) {
                if(k.fKey.wasPressedThisFrame)ExitClassroom();
                return;
            }
            if(Choosing) {
                if(k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame)BeginDelivery();
                else if(k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame)HideInClassroom();
                else if(k.escapeKey.wasPressedThisFrame){Flow.Instance.ConsumePauseShortcut();CloseChoice();}
            } else if(!delivery.IsModalOpen && k.fKey.wasPressedThisFrame)OpenChoice();
        }
        void UpdateTeacher()
        {
            var position=teacher.transform.position;position.x=Patrol.X;teacher.transform.position=position;
            teacher.flipX=Patrol.Direction<0;
            if(walkFrames!=null && walkFrames.Length>0)teacher.sprite=walkFrames[(int)(walkTime*6)%walkFrames.Length];
            float edge=Patrol.X+Patrol.Direction*Patrol.Range;
            rangeGraphic.transform.position=new Vector3((Patrol.X+edge)*.5f,-2.08f,0);
            rangeGraphic.size=new Vector2(Patrol.Range,.16f);
            bool near=!IsHidden && !transitioning && !delivery.ProtectsFromSchoolDetection && !BriefingOpen && Mathf.Abs(delivery.player.position.x-Patrol.X)<Patrol.Range+2;
            rangeGraphic.color=new Color(1,.18f,.06f,near?.75f:.5f);
            float arrowBase=edge-Patrol.Direction*.27f;
            rangeBorder.SetPositions(new[]{new Vector3(Patrol.X,-2.08f,0),new Vector3(edge,-2.08f,0),new Vector3(arrowBase,-1.91f,0),new Vector3(edge,-2.08f,0),new Vector3(arrowBase,-2.25f,0)});
            rangeBorder.startColor=rangeBorder.endColor=near?new Color(1,.22f,.05f):new Color(1,.48f,.08f);
            warning.gameObject.SetActive(near && CanAct);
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
        /// <summary>프론트 F/버튼 공통: 가까운 교실에서 행동 선택. 선택 중에도 시간/순찰/발각 판정은 계속된다.</summary>
        public void OpenChoice()
        {
            if(!CanAct || IsHidden || Choosing || !delivery.CanStartInteraction)return;
            if(Patrol.Sees(delivery.player.position.x)){Caught();return;}
            doorIndex=Enumerable.Range(0,delivery.doors.Length).OrderBy(i=>Mathf.Abs(delivery.player.position.x-delivery.doors[i].position.x)).First();
            delivery.SchoolInputBlocked=true;choiceTitle.text=SchoolOrderWording.Destination((101+doorIndex).ToString());
            choicePanel.SetActive(true);
            GameAudio.Play(SoundCue.MenuOpen);
        }
        /// <summary>프론트 1/배달 버튼: 실제 교실 주문을 자동 선택하고 배달/결제 화면으로 진입한다. 순찰과 영업 시계는 계속 진행한다.</summary>
        public void BeginDelivery()
        {
            if(!CanAct || !Choosing)return;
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
        /// <summary>프론트 2/숨기 버튼: 경계 밖에서 열린 교실 선택만 수락한다. 복도 화면을 유지하며 문 뒤 은신 상태를 표시한다.
        /// 수락 즉시 감지를 피하며 문 열림 연출 중에도 순찰/영업 시계는 계속된다. 주문·음식·재화는 변경하지 않는다.</summary>
        public void HideInClassroom()
        {
            if(!CanAct || !Choosing || transitioning)return;
            if(Patrol.Sees(delivery.player.position.x)){Caught();return;}
            StartCoroutine(EnterRoutine());
        }
        IEnumerator EnterRoutine()
        {
            transitioning=true;choicePanel.SetActive(false);GameAudio.Play(SoundCue.DoorOpen);
            yield return hidingPresentation.Enter(playerSprite,delivery.doors[doorIndex]);
            if(run.Ended){Cleanup();yield break;}
            IsHidden=true;playerSprite.enabled=false;hidePanel.SetActive(true);
            Flow.Instance.SetBusinessClockSuspended(this,false);transitioning=false;
            GameAudio.Play(SoundCue.DoorClose);
        }
        /// <summary>프론트 F/나가기 버튼: 같은 문 앞으로 복귀한다. 경계가 지나가지 않았다면 즉시 발각된다.
        /// 은신 중 시간 종료/일시정지/전환 중은 무시한다.</summary>
        public void ExitClassroom()
        {
            if(!CanAct || !IsHidden || transitioning)return;
            IsHidden=false;hidePanel.SetActive(false);playerSprite.enabled=true;
            hidingPresentation.Close();
            delivery.SchoolInputBlocked=false;previousPlayerX=delivery.player.position.x;
            GameAudio.Play(SoundCue.DoorOpen);
            if(Patrol.Sees(previousPlayerX))Caught();
        }
        void LateUpdate()
        {
            if(run==null || run.Ended || Flow.Instance.IsEndingPending)return;
            if(BlocksNavigation || transitioning) {
                delivery.SchoolInputBlocked=true;delivery.view.SetPrompt(false);
                if(run.hud.navigation!=null)run.hud.navigation.SetActive(false);
                run.hud.orders.gameObject.SetActive(false);run.hud.CloseOrders();
            }
        }
        void Cleanup()
        {
            StopAllCoroutines();IsHidden=false;transitioning=false;
            if(hidingPresentation!=null)hidingPresentation.Close();
            if(choicePanel!=null)choicePanel.SetActive(false);
            if(hidePanel!=null)hidePanel.SetActive(false);
            if(briefingPanel!=null)briefingPanel.SetActive(false);
            if(warning!=null)warning.gameObject.SetActive(false);
            if(hiddenMarker!=null)hiddenMarker.gameObject.SetActive(false);
            if(hint!=null)hint.gameObject.SetActive(false);
            ReleaseBriefing();
            if(playerSprite!=null)playerSprite.enabled=true;
            if(delivery!=null)delivery.SchoolInputBlocked=false;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
        }
        void OnDisable(){Cleanup();}
        void ConfigurePresentation()
        {
            rangeBorder.positionCount=5;rangeBorder.loop=false;rangeBorder.widthMultiplier=.045f;
            var title=briefingPanel.transform.Find("Title").GetComponent<Text>();title.text="STAGE 2 · 배달 안내";
            var instructions=briefingPanel.transform.Find("Instructions").GetComponent<Text>();
            instructions.text="학교에서는 걷기만 할 수 있어요.\n복도에서 빨간 경계에 닿으면 스테이지 실패!\n행동·봉투 선택, 배달·결제 중에도 순찰과 시간은 계속돼요.\n학생을 만나는 화면과 자동 연출 중에는 들키지 않아요.\n문 뒤에 숨으면 안전해요. 지나간 뒤 F로 나가세요.\n\n주문대로 문 앞에 놓거나, 노크 후 학생에게 건네세요.\n현금 주문은 거스름돈을 계산해 주세요. 틀리면 30% 감액!";
            ((RectTransform)briefingPanel.transform).sizeDelta=new Vector2(720,440);
            title.rectTransform.anchoredPosition=new Vector2(0,170);
            instructions.rectTransform.sizeDelta=new Vector2(664,280);instructions.fontSize=21;
            ((RectTransform)briefingButton.transform).anchoredPosition=new Vector2(0,-170);
            // 행동 선택과 은신 중에도 선생님이 지나는 바닥을 가리지 않는다.
            ((RectTransform)choicePanel.transform).anchoredPosition=new Vector2(0,118);
            ((RectTransform)hidePanel.transform).anchoredPosition=new Vector2(0,180);
            ((RectTransform)hidePanel.transform).sizeDelta=new Vector2(620,118);
            hiddenStatus.rectTransform.sizeDelta=new Vector2(590,56);hiddenStatus.rectTransform.anchoredPosition=new Vector2(0,25);hiddenStatus.fontSize=18;
            ((RectTransform)exitButton.transform).anchoredPosition=new Vector2(0,-31);
            hiddenMarker.text="문 뒤에 숨어 있어요";hiddenMarker.fontSize=18;
        }
    }
}
