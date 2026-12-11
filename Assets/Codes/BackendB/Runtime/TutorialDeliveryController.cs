using System;
using CookAndRun.Audio;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Flow = CookAndRun.Progression.GameFlowController;
namespace CookAndRun.Delivery
{
    public enum DeliveryCustomerState { Inside, Emerging, Available, Completed }
    /// <summary>기존 튜토리얼 판정/연출. 실제 0번에서는 보존된 조리 봉투 세션을 사용하고 진행 요청을 A에 전달한다.
    /// 씬 단독 연습의 봉투/결과는 별도로 유지하며 본편 재화/정산에 섞지 않는다.</summary>
    public sealed class TutorialDeliveryController : MonoBehaviour, IDeliveryViewContext
    {
        public TutorialDeliveryData data;
        /// <summary>프론트 음성 연결. 현재 튜토리얼 원화는 여성 NPC이며, 원화를 교체하면 이 값도 함께 지정한다.</summary>
        public NpcVoice customerVoice = NpcVoice.Female;
        TutorialDeliveryData IDeliveryViewContext.PresentationData => data;
        Transform IDeliveryViewContext.Player => player;
        Transform IDeliveryViewContext.Customer => customer;
        Transform IDeliveryViewContext.Doorstep => doorstep;
        /// <summary>프론트 읽기 전용: Deliver의 F 진입은 고객 등장 뒤에도 현관 기준이다. 안내 위치만 읽으며 거리·주문 상태를 바꾸지 않는다.</summary>
        public Transform InteractionTarget => doorstep;
        /// <summary>결과 표시 담당 읽기 전용: 튜토리얼에는 재화 정산이 없다. 소비·정산을 추가 호출하지 않는다.</summary>
        public string SettlementSummary => "튜토리얼 · 재화 정산 없음";
        int IDeliveryViewContext.PendingOrderCount => LastResult==null?1:0;
        public Transform player, customer;
        public Behaviour playerMovement;
        public Rigidbody2D playerBody;
        public Animator playerAnimator;
        [Min(.1f)] public float interactionRadius = 2f;
        public TutorialDeliveryView view;
        public DeliveryFirstPersonPresentation firstPerson;
        [Tooltip("제공 문/걷기 에셋을 연결한 선택적 표시 컴포넌트. 없으면 기존 페이드 등장 사용.")]
        public TutorialEntrancePresentation entrance;
        public SpriteRenderer npcRenderer;
        public Animator npcAnimator;
        [Header("편집 시점에 배치한 현관/등장/전달 기준점")]
        public Transform doorstep, customerArrival, interactionAnchor;
        [Tooltip("문 기준 F 안내/메뉴 진입 반경(월드 단위). 플레이어 몸통 폭 약 1 기준 가까운 문 앞에서만 허용한다.")]
        [Min(.1f)] public float doorRadius = .75f;
        [Tooltip("목적지 안내 전용: 기존 맵의 현관에서 지붕 바로 위까지의 월드 오프셋. 거리/판정에는 사용하지 않습니다.")]
        public Vector3 destinationGuideRoofOffset=new Vector3(0,2.1f,0);
        [Min(0)] public float emergenceDelay = .6f;
        [Min(.05f)] public float fadeSeconds = .35f;
        public Sprite[] happyFrames, angryFrames;
        [Min(.1f)] public float reactionSeconds = 2f;
        DeliverySession session;
        Stage1Run run;
        bool ownsData;
        readonly Dictionary<string, DeliveryAction> performed = new Dictionary<string, DeliveryAction>(StringComparer.Ordinal);
        bool initialized, locked, previousMovement, returning, worldReaction, npcReactionActive, resumeReaction;
        int selectedRevision, stage; // 0 닫힘, 1 캐릭터 옆 메뉴, 2 가방, 4 최종 확인, 5 결과, 6 복귀
        string selectedBag;
        string selectedOrderId;
        RigidbodyConstraints2D previousConstraints;
        DeliveryAction method;
        int lastMenuActionFrame = -1;
        int openedFrame=-1;
        DeliveryAction activeCall;
        int sessionAttemptToken;
        int deliveryGeneration;
        bool requestsRead;
        bool guidedDoorDialogueRead;
        /// <summary>배달 안내가 주문창과 목적지 대사를 확인한 뒤 true를 전달한다. 기존 현관 F 입력과 표시를 열며 배달 판정은 바꾸지 않는다.</summary>
        public bool GuidedTravelReady { private get; set; }
        /// <summary>셰프 대사 표시 담당이 매 프레임 읽는다. 첫 현관 F 입력으로 주문 조건 대사를 기다리는 동안 true다.</summary>
        public bool GuidedDoorDialoguePending { get; private set; }
        /// <summary>주문 조건 대사의 다음 입력을 받은 프론트가 호출한다. 대기 중이며 현관·입력이 유효하면 기존 배달 메뉴를 연다. 정지 중이나 중복 요청은 무시한다.</summary>
        public void ConfirmGuidedDoorDialogue()
        {
            if (!GuidedDoorDialoguePending || !CanAct) return;
            GuidedDoorDialoguePending = false;
            if (!CanStartInteraction) return;
            guidedDoorDialogueRead = true;
            OpenOrder();
        }
        /// <summary>실제 튜토리얼 배달 표현 담당이 읽는다. 준비된 회차의 배달 화면에서만 true이며 독립 연습 화면은 기존 표현을 유지한다.</summary>
        internal bool UseGuidedDeliveryArt => run != null;
        /// <summary>셰프 대사 표시 담당이 매 프레임 읽는다. 봉투를 내리고 성공 알림이 보이는 동안 true이며 결과를 확인하거나 소비하지 않는다.</summary>
        public bool IsShowingDoorstepCompletion => stage == 5 && LastResult is {Success:true} result &&
            (result.Actions & DeliveryAction.Door) != 0 && firstPerson != null && firstPerson.IsOpen && firstPerson.noticeBubble.gameObject.activeInHierarchy;
        /// <summary>안내 표시 담당 읽기: 연출/로딩/정지 중에는 false. 현재 상태를 읽기만 하며 일반 스테이지에는 연결하지 않는다.</summary>
        public bool CanShowGuide => CanAct && !returning && customerState!=DeliveryCustomerState.Emerging && stage!=5 && reaction==null;
        /// <summary>안내 표시 담당이 매 프레임 읽는 현재 선택 단계(0 이동, 1 행동, 2 봉투, 4 확인, 6 결과). 상태 변경 없음.</summary>
        public int InteractionStage => stage;
        /// <summary>안내 담당 읽기: 유효한 선택 봉투 ID. null이면 선택 없음. 소비/수정은 Confirm 경로에서만 수행한다.</summary>
        public string SelectedBagId => selectedBag;
        /// <summary>안내 담당 읽기: 실제 요청 상세를 표시한 이력. 취소·배달 재시도에도 유지하며 새 튜토리얼에서 초기화한다.</summary>
        public bool RequestsRead => run!=null?run.TutorialRequestsRead:requestsRead;
        /// <summary>구버전 안내 연결 호환용. 영수증 닫기 안내는 폐지되어 항상 false다.</summary>
        public bool NeedsReceiptCloseGuide => false;
        /// <summary>안내 담당 읽기: 음식 판정 및 체크포인트가 허용하는 배달 전용 재시도 여부.</summary>
        public bool CanRetryDeliveryOnly => run!=null && run.CanRetryDeliveryOnly;
        /// <summary>튜토리얼 메뉴 표시 담당 읽기: 호출 후에도 주문이 문 앞 전달을 요구하면 기존 문 앞 버튼을 허용한다. 본편에는 적용하지 않는다.</summary>
        public bool AllowsDoorAfterCall => data!=null && (data.order.required&DeliveryAction.Door)!=0;
        /// <summary>결과 표시 담당 읽기: 실제 판정 이유와 재시도 경로. 문자열은 분기에 사용하지 않는다.</summary>
        public string TutorialResultMessage => LastResult==null?"":LastResult.Success?"주문과 전달 요청을 모두 지켰어요.":
            string.Join("\n",LastResult.Reasons)+(CanRetryDeliveryOnly?"\n음식은 잘 준비했어요. 전달 요청을 확인하고 다시 배달해 봐요.":"\n주방에서 주문에 맞게 음식을 다시 준비해 주세요.");
        DeliveryCustomerState customerState = DeliveryCustomerState.Inside;
        Coroutine emergence, reaction;
        Collider2D[] npcColliders;
        bool[] originalColliderEnabled;
        Color originalNpcColor;
        bool oldNpcEnabled;
        Sprite oldNpcSprite;
        /// <summary>프론트 읽기 전용: 시작 Inside, 호출 후 Emerging/Available, 유효 전달 후 Completed. 화면은 Update 또는 상태 변경 후 읽는다.</summary>
        public DeliveryCustomerState CustomerState => customerState;
        /// <summary>표시 담당 읽기 전용: 주문이 있으면 시작부터 요청 원문을 읽을 수 있다.
        /// 거리·호출·고객 등장·일시정지와 무관하며, 이 값을 읽어도 행동/판정은 변경되지 않는다.</summary>
        public bool CanReadRequests => data != null && data.order != null;
        /// <summary>프론트/관리자: OnEnable 구독/OnDisable 해제. 늦은 구독자는 LastResult를 읽는다.
        /// 유효 전달 확정 후 성공/실패와 무관하게 한 번 발생. 재화/시간/봉투를 추가 차감하지 않는다.</summary>
        public event Action<DeliveryResult> DeliveryCompleted;
        public DeliveryResult LastResult => session == null || data == null ? null : session.GetResult(data.order.orderId);
        public int RemainingBags => session?.BagCount ?? 0;
        public bool ReactionFinished => reaction == null;
        public DeliveryAction SelectedPlan => PerformedActions(data == null ? null : data.order.orderId) | method;
        public bool ReceiptOpen => view != null && view.receiptPanel.activeSelf;
        /// <summary>프론트/B 읽기: 주문 ID별 실제 실행된 벨/노크 비트. 없는 ID는 None. 취소로 지워지지 않는다.</summary>
        public DeliveryAction PerformedActions(string orderId) => orderId != null && performed.TryGetValue(orderId, out var value) ? value : DeliveryAction.None;
        bool InRange(Transform target, float radius) => player != null && target != null && player.gameObject.activeInHierarchy && target.gameObject.activeInHierarchy && Vector2.Distance(player.position,target.position) <= radius;
        bool InDoorRange => InRange(doorstep, doorRadius);
        bool InCustomerRange => firstPerson!=null ? InDoorRange : InRange(customer, interactionRadius);
        bool CanOpenMenu => InDoorRange && (customerState == DeliveryCustomerState.Inside || customerState == DeliveryCustomerState.Available);
        /// <summary>프론트/B가 매 프레임 읽는 F 안내/메뉴 진입 가능 여부. NPC 표시와 무관하게 문 반경을 검사하며
        /// 영수증·가방·일시정지·로딩·등장·완료 중은 false다. 시간/판정 상태를 변경하지 않는다.</summary>
        public bool CanStartInteraction => view!=null && stage==0 && !ReceiptOpen && !view.window.activeSelf &&
            CanOpenMenu && CanAct && LastResult==null;
        bool CanDeliver => CanAct && LastResult == null && (method == DeliveryAction.Door ? InDoorRange && (customerState == DeliveryCustomerState.Inside || (AllowsDoorAfterCall && customerState==DeliveryCustomerState.Available)) : method == DeliveryAction.Hand && customerState == DeliveryCustomerState.Available && InCustomerRange);
        bool CanAct { get { var flow=Flow.Instance; return isActiveAndEnabled && !returning && Time.timeScale>0 && (run==null || (run.AttemptToken==sessionAttemptToken && run.TutorialDeliveryGeneration==deliveryGeneration && run.Batch.Delivery==session)) && (flow==null || !flow.HasRun || flow.CanAcceptActions); } }
        void Awake() { Initialize(); }
        void Initialize()
        {
            if(initialized) return; initialized=true;
            run=Stage1Run.Instance;
            if(run!=null && run.IsTutorial && data!=null) {
                run.EnsureStarted();session=run.Batch.Delivery;sessionAttemptToken=run.AttemptToken;
                deliveryGeneration=run.TutorialDeliveryGeneration;
                data=Instantiate(data);ownsData=true;data.usePracticeBags=false;
                data.order=session.ReadOrder(run.Batch.OrderIds[0]);
                performed[data.order.orderId]=run.TutorialCalls;
            } else {run=null;session=new DeliverySession();}
            if(data==null || (run==null && !session.AddOrder(data.order)) || doorstep==null || customerArrival==null || interactionAnchor==null) { Debug.LogError("배달 주문/현관/고객 등장/전달 기준점 연결을 확인하세요.",this); enabled=false; return; }
            if(data.usePracticeBags) foreach(var bag in data.practiceBags) if(!session.AddBag(bag)) Debug.LogError("잘못된/중복 연습용 봉투: "+bag?.id,this);
            npcColliders=customer.GetComponentsInChildren<Collider2D>(true); originalColliderEnabled=new bool[npcColliders.Length];
            for(int i=0;i<npcColliders.Length;i++) { originalColliderEnabled[i]=npcColliders[i].enabled; npcColliders[i].enabled=false; }
            if(npcRenderer!=null) { originalNpcColor=npcRenderer.color; npcRenderer.enabled=false; }
        }
        void Start()
        {
            if(!enabled) return; view.Bind(this); view.Hide();
            if(firstPerson!=null)firstPerson.RestoreCompletedWorldVisual(LastResult);
            if(firstPerson!=null)firstPerson.returnButton.onClick.AddListener(ReturnToShop);
            if(run==null)return;
            if(LastResult!=null) {
                if(run.TutorialResultAcknowledged) {customerState=DeliveryCustomerState.Completed;stage=6;if(firstPerson!=null){HideCompletedWorldNpc();ShowTutorialReturn();}else {LockPlayer();view.ShowTutorialContinue(LastResult.Success);ShowRetryReason();}return;}
                customerState=DeliveryCustomerState.Completed;stage=5;LockPlayer();
                view.BeginHandoff(LastResult);reaction=StartCoroutine(PresentDelivery(LastResult));
            } else if(run.TutorialCalls!=DeliveryAction.None) {
                customerState=DeliveryCustomerState.Available;customer.position=customerArrival.position;
                if(npcRenderer!=null)npcRenderer.enabled=firstPerson==null;
                for(int i=0;i<npcColliders.Length;i++)npcColliders[i].enabled=firstPerson==null && originalColliderEnabled[i];
            }
        }
        void Update()
        {
            if(view==null || session==null || data==null) return;
            if(CanAct && run!=null && run.IsTutorial && stage>=1 && stage<=4 && run.hud!=null && run.hud.ordersPanel.activeInHierarchy) {
                requestsRead=true;run.MarkTutorialRequestsRead();
            }
            view.SetReceiptButton(false);
            view.SetPrompt(CanStartInteraction && (run == null || GuidedTravelReady && !GuidedDoorDialoguePending));
            if(firstPerson!=null && firstPerson.IsOpen && !CanAct) {
                if(Time.timeScale>0) { if(emergence!=null){StopCoroutine(emergence);emergence=null;} if(reaction!=null){StopCoroutine(reaction);reaction=null;resumeReaction=true;} firstPerson.Close();view.Hide();UnlockPlayer(); }
                return;
            }
            if(firstPerson!=null && stage==5 && resumeReaction && CanAct) {resumeReaction=false;LockPlayer();reaction=StartCoroutine(PresentDelivery(LastResult));}
            if(firstPerson!=null && stage==6 && run!=null && !run.TutorialResultAcknowledged && CanAct)run.AcknowledgeTutorialResult();
            if(firstPerson!=null && customerState==DeliveryCustomerState.Emerging && emergence==null && CanAct)emergence=StartCoroutine(Emerge());
            if((stage==1 && !CanOpenMenu) || ((stage==2 || stage==4) && !CanDeliver)) Close();
            if(Keyboard.current==null) return;
            if(Keyboard.current.escapeKey.wasPressedThisFrame && !CookAndRun.Progression.GameplayLoadingBridge.PauseShortcutConsumedThisFrame) { if(ReceiptOpen || stage!=0)Flow.Instance?.ConsumePauseShortcut();if(ReceiptOpen) {GameAudio.Play(SoundCue.Cancel);view.CloseReceipts();} else Close(); return; }
            if (CanAct && (stage == 2 || stage == 4 || stage == 6) && view.ReadKeyboardActions()) return;
            if(stage==0 && Keyboard.current.fKey.wasPressedThisFrame && (run == null || GuidedTravelReady) && CanStartInteraction)
            {
                if (run != null && !guidedDoorDialogueRead) GuidedDoorDialoguePending = true;
                else OpenOrder();
                return;
            }
            if(stage==1 && !ReceiptOpen && view.actionArea.activeInHierarchy && CanAct) {
                var keys=Keyboard.current;
                view.SetMenuKeyboardState(keys.digit1Key.isPressed || keys.numpad1Key.isPressed ? 1 : keys.digit2Key.isPressed || keys.numpad2Key.isPressed ? 2 : keys.digit3Key.isPressed || keys.numpad3Key.isPressed ? 3 : 0);
                if(keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) ActivateInteractionSlot(1);
                else if(keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) ActivateInteractionSlot(2);
                else if(keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) ActivateInteractionSlot(3);
            }
        }
        /// <summary>프론트: 표시된 메뉴의 1~3번 버튼과 키보드가 공유하는 실행 경로.
        /// 집 안은 1 노크/2 벨/3 문앞, 나온 뒤는 1 직접 전달만 허용한다. 나온 뒤 2/3은 무효다.
        /// 같은 프레임 중복, 숨은 메뉴, 다른 창/일시정지/입력 차단/범위 밖은 false이며 소비·호출 기록을 바꾸지 않는다.</summary>
        public bool ActivateInteractionSlot(int slot)
        {
            if(slot<1 || slot>3 || stage!=1 || ReceiptOpen || !CanAct || !CanOpenMenu || LastResult!=null || (firstPerson!=null && (Time.frameCount<=openedFrame || (Keyboard.current!=null && Keyboard.current.fKey.isPressed))) ||
                !view.actionArea.activeInHierarchy || lastMenuActionFrame==Time.frameCount) return false;
            bool accepted=false;
            if(customerState==DeliveryCustomerState.Inside) {
                if(slot<3) accepted=ExecuteCall(slot==1?DeliveryAction.Knock:DeliveryAction.Bell);
                else { ChooseDelivery(DeliveryAction.Door); accepted=stage==2; }
            } else if(customerState==DeliveryCustomerState.Available) {
                if(slot!=1 && !(slot==2 && AllowsDoorAfterCall)) return false;
                ChooseDelivery(slot==1?DeliveryAction.Hand:DeliveryAction.Door); accepted=stage==2;
            }
            if(accepted) lastMenuActionFrame=Time.frameCount;
            return accepted;
        }
        // F 입력과 테스트가 공유하는 단일 진입. 영수증/가방을 자동으로 열지 않는다.
        void OpenOrder()
        {
            if(!CanStartInteraction) return;
            stage=1; openedFrame=Time.frameCount; view.CloseReceipts();
            GameAudio.Play(SoundCue.MenuOpen);
            if(firstPerson!=null) {LockPlayer();firstPerson.Open(customerState==DeliveryCustomerState.Available);}
            view.ShowInteractionMenu(customerState);
        }
        /// <summary>프론트: 캐릭터 옆 메뉴의 벨/노크. 범위/미완료/Inside 검사 통과 시 즉시 기록하고 등장 시작.
        /// 거부 시 false이며 기록/고객 상태/봉투가 바뀌지 않는다. 이미 실행한 행동은 취소로 지우지 않는다.</summary>
        public bool ExecuteCall(DeliveryAction action)
        {
            if(stage!=1 || ReceiptOpen || customerState!=DeliveryCustomerState.Inside || !InDoorRange || !CanAct || LastResult!=null || (action!=DeliveryAction.Bell && action!=DeliveryAction.Knock)) return false;
            performed[data.order.orderId]=PerformedActions(data.order.orderId)|action;
            if(run!=null)run.RecordTutorialCall(action);
            if(firstPerson==null)GameAudio.Play(action==DeliveryAction.Bell?SoundCue.Bell:SoundCue.Knock);
            activeCall=action;customerState=DeliveryCustomerState.Emerging; stage=0; view.Hide();
            emergence=StartCoroutine(Emerge()); return true;
        }
        IEnumerator Emerge()
        {
            if(firstPerson!=null) {
                firstPerson.Open(false);LockPlayer();yield return firstPerson.Call(activeCall);
                customer.position=customerArrival.position;customerState=DeliveryCustomerState.Available;
                if(npcRenderer!=null)npcRenderer.enabled=false;
                for(int i=0;i<npcColliders.Length;i++)npcColliders[i].enabled=false;
                emergence=null;stage=1;openedFrame=Time.frameCount;view.ShowInteractionMenu(customerState);yield break;
            }
            if(entrance!=null) {
                yield return entrance.PlayExit(this);
                npcRenderer.color=originalNpcColor;
                for(int i=0;i<npcColliders.Length;i++) npcColliders[i].enabled=originalColliderEnabled[i];
                customerState=DeliveryCustomerState.Available; emergence=null; yield break;
            }
            float elapsed=0;
            while(elapsed<emergenceDelay) { elapsed+=Time.deltaTime; yield return null; }
            customer.position=customerArrival.position;
            if(npcRenderer!=null) { npcRenderer.enabled=true; npcRenderer.color=new Color(originalNpcColor.r,originalNpcColor.g,originalNpcColor.b,0); }
            elapsed=0;
            while(elapsed<fadeSeconds) { if(npcRenderer!=null) npcRenderer.color=new Color(originalNpcColor.r,originalNpcColor.g,originalNpcColor.b,originalNpcColor.a*Mathf.Clamp01(elapsed/fadeSeconds)); elapsed+=Time.deltaTime; yield return null; }
            if(npcRenderer!=null) npcRenderer.color=originalNpcColor;
            for(int i=0;i<npcColliders.Length;i++) if(npcColliders[i]!=null) npcColliders[i].enabled=originalColliderEnabled[i];
            customerState=DeliveryCustomerState.Available; emergence=null;
        }
        /// <summary>프론트 전달 방식 버튼: Door 또는 Hand. 고객/현관 범위를 검사한 후 가방을 연다.
        /// 문 앞 두기는 고객이 집 안에 있을 때만 허용한다. 나온 고객에게는 직접 전달만 가능하다.
        /// 실패 시 아무것도 소비하지 않는다. 벨/노크는 ExecuteCall을 사용한다.</summary>
        public void ChooseDelivery(DeliveryAction value)
        {
            if(stage!=1 || ReceiptOpen || !CanAct || LastResult!=null || (value!=DeliveryAction.Door && value!=DeliveryAction.Hand)) return;
            if(value==DeliveryAction.Door ? !InDoorRange || (customerState!=DeliveryCustomerState.Inside && !(AllowsDoorAfterCall && customerState==DeliveryCustomerState.Available)) : customerState!=DeliveryCustomerState.Available || !InCustomerRange) return;
            method=value; OpenBag();
        }
        public void OpenTravelReceipt() { view.CloseReceipts(); }
        void LockPlayer()
        {
            if(locked) return; locked=true;
            if(playerMovement!=null) { previousMovement=playerMovement.enabled; playerMovement.enabled=false; }
            if(playerBody!=null) playerBody.linearVelocity=new Vector2(0,playerBody.linearVelocity.y);
            if(firstPerson!=null && playerBody!=null) {previousConstraints=playerBody.constraints;playerBody.constraints=RigidbodyConstraints2D.FreezeAll;}
            if(playerAnimator!=null) { playerAnimator.SetBool("isWalking",false); playerAnimator.SetFloat("SpeedY",0); }
        }
        void UnlockPlayer() { if(locked && playerMovement!=null) playerMovement.enabled=previousMovement;if(locked && firstPerson!=null && playerBody!=null)playerBody.constraints=previousConstraints; locked=false; }
        /// <summary>프론트 닫기/ESC: 메뉴·봉투 선택만 취소. 호출 기록/고객 등장 진행/주문/봉투는 보존. 결과 단계에서는 무시한다.</summary>
        public void Close()
        {
            if(stage==5 || stage==6 || returning || (firstPerson!=null && customerState==DeliveryCustomerState.Emerging)) return;
            GuidedDoorDialoguePending = false;
            if(stage!=0) GameAudio.Play(SoundCue.Cancel);
            selectedBag=null; method=DeliveryAction.None; stage=0; view.Hide(); UnlockPlayer();
            if(firstPerson!=null)firstPerson.Close();
        }
        /// <summary>프론트 확인 취소/다시 선택: 유효한 전달 방식과 거리일 때만 가방 표시. 소비/재판정 없음.</summary>
        public void OpenBag()
        {
            if(ReceiptOpen || !CanDeliver || (stage!=1 && stage!=2 && stage!=4)) return;
            stage=2; LockPlayer(); view.ShowBags(session,data.order,SelectedPlan);
            if(selectedBag!=null && session.ReadBag(selectedBag)!=null) view.Highlight(selectedBag);
        }
        public void SelectBag(string id)
        {
            if(stage!=2 || ReceiptOpen || !CanDeliver || session.ReadBag(id)==null) return;
            selectedBag=id; selectedOrderId=data.order.orderId; selectedRevision=session.Revision; view.Highlight(id);
        }
        /// <summary>프론트 최종 확인: 선택 봉투/실제 행동 기록/전달 방식만 표시. 아직 소비하지 않는다.</summary>
        public void OpenConfirmation()
        {
            if(stage!=2 || ReceiptOpen || selectedBag==null || !CanDeliver) return;
            var bag=session.ReadBag(selectedBag); if(bag==null) { selectedBag=null; OpenBag(); return; }
            stage=4; view.ShowConfirmation(bag,SelectedPlan);
        }
        /// <summary>프론트 확정: 최신 거리·고객 상태·봉투 버전·완료 여부 재검사. 유효 전달만 봉투 하나 소비.
        /// 거부 시 메시지와 기존 주문/봉투를 유지한다. 연타/오래된 콜백은 단계 검사로 무시한다.</summary>
        public void Confirm()
        {
            if(stage!=4 || ReceiptOpen) return;
            if(selectedOrderId!=data.order.orderId) {view.SetMessage("방문 주문이 변경되었습니다. 봉투를 다시 선택하세요.");return;}
            if(!session.TryDeliverAccepted(data.order.orderId,selectedBag,SelectedPlan,selectedRevision,CanDeliver,
                run==null?(Func<DeliveryResult,bool>)null:r=>run.AcceptTutorialDelivery(r,deliveryGeneration),
                null,out var result,out var rejection)) { view.SetMessage(rejection); return; }
            worldReaction=customerState==DeliveryCustomerState.Available;
            customerState=DeliveryCustomerState.Completed; stage=5;
            view.BeginHandoff(result); reaction=StartCoroutine(PresentDelivery(result)); DeliveryCompleted?.Invoke(result);
        }
        /// <summary>조리/B 봉투 수신 요청. 실제 0번은 현재 회차의 기존 Run 검증을 통하며 독립 연습은 기존 세션에 추가한다.
        /// 성공 true일 때만 원본 포장 기록을 소비한다. 잘못된/중복/종료 봉투는 false다.</summary>
        public bool TryReceiveCookedBag(Bag bag) { Initialize(); return run!=null?run.TryReceiveCookedBag(bag,run.AttemptToken):session.AddBag(bag); }
        public bool TryRemoveBag(string id) { Initialize(); return session.RemoveBag(id); }
        IEnumerator PresentDelivery(DeliveryResult result)
        {
            if(firstPerson!=null) {
                view.Hide();yield return firstPerson.Deliver(result,GameAudio.ReactionLine(result.Success),customerVoice);
                // 화면 복귀는 실제 닫힘 완료 뒤다. A 응답 대기 때문에 이동 잠금을 영원히 붙잡지 않는다.
                if(!firstPerson.DoorIsClosed)yield return firstPerson.CloseDoor();
                HideCompletedWorldNpc();
                if(run!=null && !run.TutorialResultAcknowledged && CanAct)run.AcknowledgeTutorialResult();
                if(!CanAct)yield break;
                firstPerson.Close();view.Hide();reaction=null;stage=6;UnlockPlayer();ShowTutorialReturn();yield break;
            }
            yield return view.AnimateHandoff((result.Actions & DeliveryAction.Door)!=0 ? doorstep : interactionAnchor);
            string response=GameAudio.ReactionLine(result.Success);
            float audioSeconds=GameAudio.PlayDelivery(result,result.Success,customerVoice,this);
            view.ShowReaction(result,response,!worldReaction);
            view.ShowCustomerResponse(response);
            yield return React(result.Success,audioSeconds);
            reaction=null; view.AllowResultAcknowledge();
        }
        IEnumerator React(bool success,float audioSeconds)
        {
            var frames=success?happyFrames:angryFrames;
            bool available=frames!=null && frames.Length>0 && Array.TrueForAll(frames,s=>s!=null);
            oldNpcEnabled=npcAnimator!=null && npcAnimator.enabled; oldNpcSprite=npcRenderer!=null?npcRenderer.sprite:null;
            npcReactionActive=worldReaction;
            if(worldReaction && available && npcAnimator!=null) npcAnimator.enabled=false;
            float elapsed=0;
            while(elapsed<Mathf.Max(Mathf.Max(.1f,reactionSeconds),audioSeconds)) {
                if(available) { var frame=frames[Mathf.Min(frames.Length-1,(int)(elapsed*6)%frames.Length)]; if(worldReaction && npcRenderer!=null) npcRenderer.sprite=frame; view.SetPortraitFrame(frame); }
                elapsed+=Time.unscaledDeltaTime; yield return null;
            }
            RestoreNpc();
        }
        void RestoreNpc() { if(!npcReactionActive) return; if(npcRenderer!=null && oldNpcSprite!=null) npcRenderer.sprite=oldNpcSprite; if(npcAnimator!=null) npcAnimator.enabled=oldNpcEnabled; npcReactionActive=false; }
        void HideCompletedWorldNpc()
        {
            if(firstPerson==null || LastResult==null)return;
            if(npcRenderer!=null)npcRenderer.enabled=false;
            if(npcColliders!=null)foreach(var collider in npcColliders)if(collider!=null)collider.enabled=false;
            if(customer!=null)customer.GetComponent<DeliveryCharacterPresentation>()?.RefreshPresentation();
        }
        public void AcknowledgeResult()
        {
            if(!isActiveAndEnabled || stage!=5 || reaction!=null || resumeReaction) return;
            if(run!=null && !run.AcknowledgeTutorialResult())return;
            stage=6; view.ShowTutorialContinue(LastResult != null && LastResult.Success);
            ShowRetryReason();
        }
        /// <summary>프론트 결과 계속/재시도 버튼 연결. 인자/반환값 없음. 실제 0번 성공은 A 검증 후 선택 화면,
        /// 실패는 실제 음식 일치/체크포인트 검증 후 배달 재시작 또는 주방 재준비로 분기한다. 독립 연습 실패는 연습 씬 재시작. 중복 요청은 무시한다.</summary>
        public void ReturnToShop()
        {
            if(!isActiveAndEnabled || stage!=6 || returning || LastResult==null) return;
            if(run!=null) {
                returning=true;
                bool accepted=LastResult.Success?run.CompleteTutorial():run.RetryTutorialDelivery();
                if(!accepted)returning=false;
                else {StopAllCoroutines();emergence=reaction=null;resumeReaction=false;GameAudio.StopVoice(this);if(firstPerson!=null){firstPerson.Close();firstPerson.returnButton.gameObject.SetActive(false);}view.Hide();UnlockPlayer();}
                return;
            }
            // 실패는 연습 씬 전체를 재시작해 호출 기록/연습 봉투를 복원한다.
            if(LastResult.Success)
            {
                if(Flow.EnsureExists().ReturnToStageSelection())returning=true;
                else view.SetMessage("스테이지 선택 씬과 전환 상태를 확인하세요.");
                return;
            }
            string nextScene="Tutorial_delivery";
            if(string.IsNullOrWhiteSpace(nextScene) || !Application.CanStreamedLevelBeLoaded(nextScene)) { view.SetMessage("가게 씬을 빌드 목록에 등록하세요: "+nextScene); return; }
            returning=true;
            try {
                var flow=Flow.Instance;
                if(flow!=null && flow.HasRun) { if(!flow.LoadGameplayScene(nextScene)) { returning=false; view.SetMessage("현재 A 상태에서 씬 전환이 거절되었습니다. 재시도하세요."); } }
                else { StartCoroutine(CookAndRun.Progression.GameplayLoadingBridge.LoadScene(nextScene)); }
            } catch(Exception e) { returning=false; view.SetMessage("복귀 실패: "+e.Message); }
        }
        void ShowRetryReason()
        {
            if(run==null || LastResult==null || LastResult.Success)return;
            view.primaryLabel.text=CanRetryDeliveryOnly?"배달 다시 하기":"주방에서 다시 준비하기";
            view.ShowDeliveryOutcome(LastResult,CanRetryDeliveryOnly?"음식은 잘 준비했어요. 전달 요청을 확인하고 다시 배달해 봐요.":"주문에 맞게 음식을 다시 준비해 주세요.");
        }
        void ShowTutorialReturn()
        {
            view.ShowTutorialContinue(LastResult.Success);ShowRetryReason();
            firstPerson.returnButton.gameObject.SetActive(false);
        }
        void OnDisable()
        {
            GameAudio.StopVoice(this);
            UnlockPlayer();
            if(firstPerson!=null)firstPerson.Close();
            HideCompletedWorldNpc();
            if(reaction!=null) { StopCoroutine(reaction); RestoreNpc(); reaction=null; resumeReaction=true; }
            if(view!=null && stage<5) Close();
            // 일시 비활성화로 호출 기록/상태를 초기화하지 않는다. 진행 중 등장은 재활성화 시 재개한다.
            if(emergence!=null) { StopCoroutine(emergence); emergence=null; }
        }
        void OnEnable()
        {
            if(!initialized) return;
            if(stage==5 || (stage==6 && firstPerson==null)) LockPlayer();
            if(customerState==DeliveryCustomerState.Emerging && emergence==null) emergence=StartCoroutine(Emerge());
            // 전달은 이미 완료됐다. 표현만 재시작하며 소비/완료 이벤트를 다시 호출하지 않는다.
            if(resumeReaction && stage==5 && LastResult!=null) { resumeReaction=false; LockPlayer(); view.BeginHandoff(LastResult); reaction=StartCoroutine(PresentDelivery(LastResult)); }
        }
        void OnDestroy() {if(ownsData && data!=null)Destroy(data);}
        void OnDrawGizmosSelected() { if(doorstep!=null) { Gizmos.color=Color.yellow; Gizmos.DrawWireSphere(doorstep.position,doorRadius); } }
    }
}
