using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Flow = CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Delivery
{
    /// <summary>튜토리얼 전용 연결. A의 돈/시간/챕터/OrderOutcome은 변경하지 않는다.</summary>
    public sealed class TutorialDeliveryController : MonoBehaviour
    {
        public TutorialDeliveryData data;
        public Transform player;
        public Behaviour playerMovement;
        public Rigidbody2D playerBody;
        public Animator playerAnimator;
        public Transform customer;
        [Min(0.1f)] public float interactionRadius = 2f;
        public TutorialDeliveryView view;
        public SpriteRenderer npcRenderer;
        public Animator npcAnimator;
        [Tooltip("동일 PPU/발 기준 피벗으로 준비한 기쁨 4장. 누락 시 기존 NPC를 유지합니다.")]
        public Sprite[] happyFrames;
        public Sprite[] angryFrames;
        [Min(0.1f)] public float reactionSeconds = 2f;
        public string shopScene = "Kitchen";
        DeliverySession session;
        bool locked, previousMovement, returning;
        int selectedRevision;
        string selectedBag;
        DeliveryAction selectedActions;
        Coroutine reaction;
        bool oldNpcEnabled;
        Sprite oldNpcSprite;
        bool initialized;
        int stage; // 0 닫힘, 1 주문, 2 가방, 3 행동, 4 확인, 5 결과, 6 복귀
        Transform talkingCustomer;
        /// <summary>프론트 표시용: 이 고객과 범위 안에서 진행 중인 유효 대화일 때만 요청사항을 선명하게 표시한다.</summary>
        public bool CanReadRequests => stage >= 1 && stage <= 4 && customer == talkingCustomer && InRange && CanAct && LastResult == null;

        /// <summary>프론트/관리자: OnEnable 구독, OnDisable 해제. 늦게 연 화면은 LastResult를 읽는다.
        /// 유효 전달을 소비한 뒤 한 번 호출(오배달 포함). 돈/시간/감액률을 중복 계산하지 않는다.</summary>
        public event Action<DeliveryResult> DeliveryCompleted;
        /// <summary>프론트 표시용 최신 확정 결과. 미완료는 null. 수익 정산 결과가 아니다.</summary>
        public DeliveryResult LastResult => session == null || data == null ? null : session.GetResult(data.order.orderId);
        /// <summary>프론트 표시용 봉투 수. 소비/추가는 아래 API를 사용한다.</summary>
        public int RemainingBags => session?.BagCount ?? 0;
        bool InRange => player != null && customer != null && player.gameObject.activeInHierarchy && customer.gameObject.activeInHierarchy &&
            Vector2.Distance(player.position, customer.position) <= interactionRadius;
        bool CanAct
        {
            get
            {
                var flow = Flow.Instance;
                return Time.timeScale > 0 && (flow == null || !flow.HasRun || flow.CanAcceptActions);
            }
        }
        void Awake() { Initialize(); }
        void Initialize()
        {
            if (initialized) return;
            initialized = true;
            session = new DeliverySession();
            if (data == null || !session.AddOrder(data.order)) { Debug.LogError("튜토리얼 배달 주문 설정을 확인하세요.", this); enabled = false; return; }
            if (data.usePracticeBags)
                foreach (var bag in data.practiceBags)
                    if (!session.AddBag(bag)) Debug.LogError("잘못된/중복 연습용 봉투: " + bag?.id, this);
        }
        void Start() { view.Bind(this); view.Hide(); }
        void Update()
        {
            if (view == null || session == null || data == null) return;
            view.SetRequestVisibility(CanReadRequests);
            view.SetReceiptButton(stage == 0 && LastResult == null);
            view.SetPrompt((stage == 0 || stage == 7) && InRange && CanAct && LastResult == null);
            if (stage >= 1 && stage <= 4 && (!InRange || customer != talkingCustomer))
            {
                selectedBag = null; selectedActions = DeliveryAction.None; talkingCustomer = null;
                UnlockPlayer(); stage = 7; view.ShowTravelReceipt(data.order);
            }
            if ((stage == 0 || stage == 7) && InRange && CanAct && LastResult == null && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                OpenOrder();
            if ((stage > 0 && stage < 5 || stage == 7) && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }
        void OpenOrder()
        {
            if ((stage != 0 && stage != 7) || !InRange || !CanAct || LastResult != null) return;
            talkingCustomer = customer; LockPlayer(); stage = 1; view.ShowOrder(data.order);
        }
        /// <summary>프론트 영수증 보기 버튼. 이동을 제한하지 않으며 요청사항 본문만 블러 처리한다. 새 단축키는 배정하지 않는다.</summary>
        public void OpenTravelReceipt()
        {
            if (stage != 0 || !CanAct || LastResult != null) return;
            stage = 7; view.ShowTravelReceipt(data.order);
        }
        void LockPlayer()
        {
            if (locked) return;
            locked = true;
            if (playerMovement != null) { previousMovement = playerMovement.enabled; playerMovement.enabled = false; }
            if (playerBody != null) playerBody.linearVelocity = new Vector2(0, playerBody.linearVelocity.y);
            if (playerAnimator != null) { playerAnimator.SetBool("isWalking", false); playerAnimator.SetFloat("SpeedY", 0); }
        }
        void UnlockPlayer() { if (locked && playerMovement != null) playerMovement.enabled = previousMovement; locked = false; }
        /// <summary>프론트 닫기/취소 버튼. 전달 전 선택만 폐기하고 봉투/주문은 보존한다. 반환 없음.</summary>
        public void Close()
        {
            if (stage == 5 || stage == 6 || returning) return;
            selectedBag = null; selectedActions = DeliveryAction.None; talkingCustomer = null; stage = 0; view.Hide(); UnlockPlayer();
        }
        /// <summary>프론트 주문창 버튼: 보유 봉투를 연다. 미완료·범위·입력 상태가 아니면 무시한다.</summary>
        public void OpenBag()
        {
            if (!CanReadRequests) return;
            stage = 2; selectedBag = null; selectedActions = DeliveryAction.None;
            view.ShowBags(session, data.order);
        }
        /// <summary>프론트 봉투 버튼: 고유 ID를 선택. 없는 봉투/가방 외 단계는 무시. 수량 변경 없음.</summary>
        public void SelectBag(string id)
        {
            if (stage != 2 || !CanAct || session.ReadBag(id) == null) return;
            selectedBag = id; selectedRevision = session.Revision; view.Highlight(id);
        }
        /// <summary>프론트 행동 선택 버튼. 봉투가 선택된 가방 단계에서만 실행.</summary>
        public void OpenActions()
        {
            if (stage != 2 || selectedBag == null || !CanAct) return;
            stage = 3; view.ShowActions(selectedActions);
        }
        /// <summary>프론트 행동 버튼: 비트 값(벨1/노크2/문앞4/직접8). 전달 방식은 상호 배타적. 실제 전달하지 않는다.</summary>
        public void ToggleAction(DeliveryAction action)
        {
            if (stage != 3 || !CanAct) return;
            if (action == DeliveryAction.Door || action == DeliveryAction.Hand)
                selectedActions = (selectedActions & ~(DeliveryAction.Door | DeliveryAction.Hand)) | action;
            else if (action == DeliveryAction.Bell || action == DeliveryAction.Knock) selectedActions ^= action;
            view.ShowActions(selectedActions);
        }
        /// <summary>프론트 최종 확인 열기. 선택 내용 재표시만 하며 소비하지 않는다.</summary>
        public void OpenConfirmation()
        {
            if (stage != 3 || !CanAct || !DeliverySession.ValidPlan(selectedActions)) return;
            var bag = session.ReadBag(selectedBag);
            if (bag == null) { OpenBag(); return; }
            stage = 4; view.ShowConfirmation(bag, selectedActions);
        }
        /// <summary>프론트 최종 확인 버튼: 거리/정지/완료/봉투 버전을 재검사. 거부 시 소비하지 않고 오류를 표시.</summary>
        public void Confirm()
        {
            if (stage != 4) return;
            if (!session.TryDeliver(data.order.orderId, selectedBag, selectedActions, selectedRevision,
                CanReadRequests, out var result, out var rejection)) { view.SetMessage(rejection); return; }
            stage = 5; view.ShowResult(result, session.BagCount);
            reaction = StartCoroutine(React(result.Success));
            // 상태 확정 후 전달. 구독자가 재진입해도 stage/완료 상태로 중복을 막는다.
            DeliveryCompleted?.Invoke(result);
        }
        /// <summary>조리 담당: 조립·포장 완료 후 고유 ID와 실제 음식/개별 버거 재료를 인계.
        /// true면 복사해 추가됨. false는 중복 ID/잘못된 수량. 연습용 봉투와 자동 교체하지 않는다.</summary>
        public bool TryReceiveCookedBag(Bag bag) { Initialize(); return session.AddBag(bag); }
        /// <summary>조리/관리자: 폐기된 봉투 ID 제거. true일 때만 제거. 선택 중 호출 시 최종 확인은 버전 차이로 거절된다.</summary>
        public bool TryRemoveBag(string id) { Initialize(); return session.RemoveBag(id); }
        IEnumerator React(bool success)
        {
            var frames = success ? happyFrames : angryFrames;
            oldNpcEnabled = npcAnimator != null && npcAnimator.enabled;
            oldNpcSprite = npcRenderer != null ? npcRenderer.sprite : null;
            bool available = npcRenderer != null && frames != null && frames.Length > 0 && Array.TrueForAll(frames, s => s != null);
            if (available && npcAnimator != null) npcAnimator.enabled = false;
            float time = 0;
            while (time < Mathf.Max(.1f, reactionSeconds))
            {
                if (available) npcRenderer.sprite = frames[Mathf.Min(frames.Length - 1, (int)(time * 6) % frames.Length)];
                time += Time.unscaledDeltaTime; yield return null;
            }
            RestoreNpc(); reaction = null; view.AllowResultAcknowledge();
        }
        void RestoreNpc()
        {
            if (npcRenderer != null && oldNpcSprite != null) npcRenderer.sprite = oldNpcSprite;
            if (npcAnimator != null) npcAnimator.enabled = oldNpcEnabled;
        }
        /// <summary>프론트 결과 확인: 최소 반응 시간 후 복귀 버튼을 표시. 재판정/재소비하지 않는다.</summary>
        public void AcknowledgeResult() { if (stage != 5 || reaction != null) return; stage = 6; view.ShowReturn(); }
        /// <summary>프론트 복귀 버튼: 명시된 빌드 씬으로 이동. 본편 중이면 A 경유, 튜토리얼은 새 회차 없이 로드.
        /// 실패 시 버튼을 유지하여 재시도. 돈/시간/주문 결과를 A에 임의 제출하지 않는다.</summary>
        public void ReturnToShop()
        {
            if (stage != 6 || returning) return;
            if (string.IsNullOrWhiteSpace(shopScene) || !Application.CanStreamedLevelBeLoaded(shopScene)) { view.SetMessage("가게 씬을 빌드 목록에 등록하세요: " + shopScene); return; }
            returning = true;
            try
            {
                var flow = Flow.Instance;
                if (flow != null && flow.HasRun)
                {
                    if (!flow.LoadGameplayScene(shopScene)) { returning = false; view.SetMessage("현재 A 상태에서 씬 전환이 거절되었습니다. 재시도하세요."); }
                }
                else { var operation = SceneManager.LoadSceneAsync(shopScene); if (operation == null) throw new InvalidOperationException("씬 로드 요청 실패"); }
            }
            catch (Exception e) { returning = false; view.SetMessage("복귀 실패: " + e.Message); }
        }
        void OnDisable()
        {
            UnlockPlayer();
            if (reaction != null) { StopCoroutine(reaction); RestoreNpc(); reaction = null; }
        }
        void OnDrawGizmosSelected() { if (customer == null) return; Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(customer.position, interactionRadius); }
    }
}
