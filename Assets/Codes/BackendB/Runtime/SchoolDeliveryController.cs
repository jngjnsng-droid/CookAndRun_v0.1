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
        public GameObject choicePanel,hidePanel;
        public Button deliverButton,hideButton,cancelButton,exitButton;
        public Text choiceTitle,hint,hiddenStatus;
        public Camera peekCamera;
        public RawImage windowView;
        [Header("학교 조정값 · 월드 단위/초")]
        public float patrolLeft=-11f,patrolRight=11f,patrolStart=8f,speed=1.4f,detectionRange=2.5f;
        public SchoolPatrol Patrol {get;private set;}
        /// <summary>HUD/입력 담당 읽기: 교실 안 은신 여부. 타이머는 멈추지 않고 선생님의 감지만 제외한다.</summary>
        public bool IsHidden {get;private set;}
        public bool Choosing => choicePanel!=null && choicePanel.activeSelf;
        public bool BlocksNavigation => IsHidden || Choosing;
        Stage1Run run;
        RenderTexture viewTexture;
        float previousPlayerX,walkTime;
        bool transitioning;
        int doorIndex;
        IEnumerator Start()
        {
            while(Stage1Run.Instance==null || Stage1Run.Instance.Batch==null)yield return null;
            run=Stage1Run.Instance;
            if(!run.IsSchool){enabled=false;yield break;}
            delivery.acceptDoorKey=false;
            Patrol=run.SchoolPatrol??(run.SchoolPatrol=new SchoolPatrol(patrolLeft,patrolRight,patrolStart,-1,speed,detectionRange));
            previousPlayerX=delivery.player.position.x;
            deliverButton.onClick.AddListener(BeginDelivery);hideButton.onClick.AddListener(HideInClassroom);
            cancelButton.onClick.AddListener(CloseChoice);exitButton.onClick.AddListener(ExitClassroom);
            choicePanel.SetActive(false);hidePanel.SetActive(false);peekCamera.enabled=false;
            viewTexture=new RenderTexture(1000,400,16){name="SchoolDoorWindow",filterMode=FilterMode.Point};
            viewTexture.Create();peekCamera.targetTexture=viewTexture;windowView.texture=viewTexture;
            UpdateTeacher();
        }
        bool CanAct => run!=null && !run.Ended && Flow.Instance!=null && Flow.Instance.CanAcceptActions;
        void Update()
        {
            if(Patrol==null)return;
            if(run.Ended){Cleanup();hint.gameObject.SetActive(false);return;}
            float playerX=delivery.player.position.x;
            bool stopped=!CanAct || Choosing || transitioning || delivery.IsModalOpen;
            // 숨기 버튼을 누르기 전에 이미 시야에 들어왔다면 발각이다. F로 경계 진입을 취소할 수 없다.
            if(CanAct && !IsHidden && !stopped && Patrol.Sees(playerX)) {Caught();return;}
            if(Patrol.Tick(Time.deltaTime,previousPlayerX,playerX,IsHidden,stopped)){Caught();return;}
            previousPlayerX=playerX;
            if(!stopped)walkTime+=Time.deltaTime;
            UpdateTeacher();
            hint.gameObject.SetActive(CanAct && !IsHidden && !Choosing && !delivery.IsModalOpen);
            if(hint.gameObject.activeSelf)hint.text=$"학교 · 수익 {Flow.Instance.Session.ChapterRevenue:N0} / 30,000원\n"+
                (delivery.CanStartInteraction?"F  교실 문 · 배달 / 숨기":"선생님 앞 경계에 들어가면 실패!  ·  A/D 이동 · Shift 달리기");
            if(IsHidden)hiddenStatus.text=$"{101+doorIndex}호 교실 안 · 창문으로 복도를 살펴보세요\n선생님이 지나가면 F로 나가기 · 시간은 계속 흐릅니다";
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
            rangeGraphic.transform.position=new Vector3(Patrol.X+Patrol.Direction*Patrol.Range*.5f,teacher.transform.position.y+.5f,0);
            rangeGraphic.size=new Vector2(Patrol.Range,1.35f);
            rangeGraphic.color=new Color(1,.35f,.08f,.18f);
        }
        void Caught()
        {
            if(Flow.Instance.ReportSchoolDetection(run.AttemptToken))Cleanup();
        }
        /// <summary>프론트 F/버튼 공통: 가까운 교실에서만 행동 선택. 메뉴 중 순찰 정지, 종료/다른 창/범위 밖은 무변경.</summary>
        public void OpenChoice()
        {
            if(!CanAct || IsHidden || Choosing || !delivery.CanStartInteraction)return;
            if(Patrol.Sees(delivery.player.position.x)){Caught();return;}
            doorIndex=Enumerable.Range(0,delivery.doors.Length).OrderBy(i=>Mathf.Abs(delivery.player.position.x-delivery.doors[i].position.x)).First();
            delivery.SchoolInputBlocked=true;choiceTitle.text=$"{101+doorIndex}호 교실";
            choicePanel.SetActive(true);Flow.Instance.SetBusinessClockSuspended(this,true);
            GameAudio.Play(SoundCue.MenuOpen);
        }
        /// <summary>프론트 1/배달 버튼: 기존 실제 현관 주문 자동 선택·세 행동·봉투 판정으로 진입한다.</summary>
        public void BeginDelivery()
        {
            if(!CanAct || !Choosing)return;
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
        /// <summary>프론트 2/숨기 버튼: 경계 밖에서 열린 교실 선택만 수락한다. 새 Canvas는 만들지 않으며 저장된 창문을 켠다.
        /// 은신 완료 뒤 순찰과 영업 시계는 계속된다. 주문·음식·재화는 변경하지 않는다.</summary>
        public void HideInClassroom()
        {
            if(!CanAct || !Choosing || transitioning)return;
            StartCoroutine(EnterRoutine());
        }
        IEnumerator EnterRoutine()
        {
            transitioning=true;choicePanel.SetActive(false);GameAudio.Play(SoundCue.DoorOpen);
            yield return new WaitForSeconds(.18f);
            if(!CanAct){transitioning=false;yield break;}
            IsHidden=true;playerSprite.enabled=false;hidePanel.SetActive(true);
            // 끝 교실에서도 창문 전체가 복도를 보여 주도록 지도 경계 안에 카메라를 둔다.
            var map=Camera.main.GetComponent<Stage1CameraFollow>().map.bounds;
            float half=peekCamera.orthographicSize*viewTexture.width/viewTexture.height;
            float peekX=Mathf.Clamp(delivery.doors[doorIndex].position.x,map.min.x+half,map.max.x-half);
            peekCamera.transform.position=new Vector3(peekX,0,-10);
            peekCamera.enabled=true;
            Flow.Instance.SetBusinessClockSuspended(this,false);transitioning=false;
            GameAudio.Play(SoundCue.DoorClose);
        }
        /// <summary>프론트 F/나가기 버튼: 같은 문 앞으로 복귀한다. 경계가 지나가지 않았다면 즉시 발각된다.
        /// 은신 중 시간 종료/일시정지/전환 중은 무시한다.</summary>
        public void ExitClassroom()
        {
            if(!CanAct || !IsHidden || transitioning)return;
            IsHidden=false;hidePanel.SetActive(false);peekCamera.enabled=false;playerSprite.enabled=true;
            delivery.SchoolInputBlocked=false;previousPlayerX=delivery.player.position.x;
            GameAudio.Play(SoundCue.DoorOpen);
            if(Patrol.Sees(previousPlayerX))Caught();
        }
        void LateUpdate()
        {
            if(run==null || run.Ended)return;
            if(BlocksNavigation || transitioning) {
                delivery.SchoolInputBlocked=true;delivery.view.SetPrompt(false);
                if(run.hud.navigation!=null)run.hud.navigation.SetActive(false);
                run.hud.orders.gameObject.SetActive(false);run.hud.CloseOrders();
            }
        }
        void Cleanup()
        {
            StopAllCoroutines();IsHidden=false;transitioning=false;
            if(choicePanel!=null)choicePanel.SetActive(false);
            if(hidePanel!=null)hidePanel.SetActive(false);
            if(peekCamera!=null)peekCamera.enabled=false;
            if(playerSprite!=null)playerSprite.enabled=true;
            if(delivery!=null)delivery.SchoolInputBlocked=false;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
        }
        void OnDisable(){Cleanup();}
        void OnDestroy()
        {
            if(peekCamera!=null)peekCamera.targetTexture=null;
            if(viewTexture!=null){viewTexture.Release();Destroy(viewTexture);}
        }
    }
}
