using System.Collections;
using CookAndRun.Audio;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Flow=CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Delivery
{
    /// <summary>아파트 씬의 입력/고객 표시 연결. 주문·봉투는 Stage1Run 하나를 공유하고 튜토리얼 UI 계약을 재사용한다.</summary>
    public sealed class Stage1DeliveryController : MonoBehaviour,IDeliveryViewContext
    {
        public Transform player;
        public Behaviour playerMovement;
        public Rigidbody2D playerBody;
        public Animator playerAnimator;
        public Transform[] doors;
        public SpriteRenderer[] customers,doorBags;
        /// <summary>프론트 음성 연결: customers와 같은 순서. 기존 씬은 할머니/남성 회사원/여성 주민이다. 성별은 판정과 무관하다.</summary>
        public NpcVoice[] customerVoices = { NpcVoice.Female, NpcVoice.Male, NpcVoice.Female };
        /// <summary>실제 현관의 NPC 음성(읽기 전용). 주문 없는 집도 기존 주민 외형/음색을 재사용한다.
        /// 현관 자동 주문 선택과 무관하며 연결이 누락되면 None이다.</summary>
        public NpcVoice CurrentCustomerVoice => IsSchoolDelivery && PresentationCustomerIndex==3?NpcVoice.Male:Resident!=null?Resident.voice:
            run != null && run.Batch != null && CustomerIndex >= 0 && customerVoices != null && CustomerIndex < customerVoices.Length ? customerVoices[CustomerIndex] : NpcVoice.None;
        public TutorialDeliveryView view;
        /// <summary>프론트: 실제 현관의 NPC/문 표시. 호출과 결과 수락 후에만 재생하며 주문·정산을 변경하지 않는다.</summary>
        public DeliveryFirstPersonPresentation firstPerson;
        [SerializeField] DeliveryFirstPersonPresentation parkViewPrefab;
        [SerializeField] Stage3DeliveryArt parkViewArt;
        public Button[] receiptEntries;
        public Text[] receiptLabels;
        public Text selectedReceiptLabel;
        public Sprite plainButton;
        /// <summary>학교 문 메뉴가 F 입력을 중재할 때 false. 기존 씬은 true이며 배달 행동/정산은 같은 경로를 사용한다.</summary>
        public bool acceptDoorKey=true;
        /// <summary>학교 숨기 담당의 이동/입력 잠금. 표시 상태만 차단하며 시간/주문을 변경하지 않는다.</summary>
        public bool SchoolInputBlocked { get; set; }
        /// <summary>공용 View 읽기: 학교는 놓기/선결제 전달/현금 전달 뒤 노크 O/X를 선택한다. 벨은 없다.</summary>
        public bool IsSchoolDelivery => run!=null && run.IsSchool;
        [Min(.1f)] public float interactionRadius=1.15f;
        [Tooltip("문 기준 F 안내/메뉴 진입 반경(월드 단위). NPC 직접 전달의 interactionRadius와 별도이며 안내와 F가 같은 값을 사용한다.")]
        [Min(.1f)] public float doorInteractionRadius=.75f;
        Stage1Run run;
        StudioDeliveryHall studioHall;
        TutorialDeliveryData presentation;
        DeliveryResult lastResult;
        int targetRoom=101,stage,selectedRevision,lastBatch=-1,menuFrame=-1;
        string selectedBag;
        DeliveryAction method;
        DeliveryAction schoolPlan;
        SchoolPaymentView paymentView;
        internal RectTransform SchoolPaymentPanel => paymentView!=null?(RectTransform)paymentView.transform:null;
        bool paymentChosen,cashChosen,schoolKnockChosen,schoolChoosingKnock;
        /// <summary>학교 가방 표시 담당 읽기: 방식 선택 뒤 노크 O/X 단계인지 여부. 정산/호출 이력은 변경하지 않는다.</summary>
        public bool SchoolChoosingKnock => IsSchoolDelivery && stage==2 && schoolChoosingKnock;
        /// <summary>학교 가방 표시/입력 담당 읽기. 방식과 노크 선택을 모두 마친 뒤에만 true다. 선택 단계에서는 봉투 콜백을 거부한다.</summary>
        public bool SchoolChoosingBag => IsSchoolDelivery && stage==2 && schoolKnockChosen && !schoolChoosingKnock;
        /// <summary>학교 노크 버튼 표시 담당 읽기. null=미선택, true=O, false=X. 실제 호출 이력과 별개인 현재 계획이다.</summary>
        public bool? SchoolKnockChoice => schoolKnockChosen?(bool?)((schoolPlan&DeliveryAction.Knock)!=0):null;
        /// <summary>학교 확인 버튼 표시 담당 읽기. 봉투·방식·노크를 모두 선택한 뒤에만 true다.</summary>
        public bool CanConfirmSchoolPlan => SchoolChoosingBag && CanPlanSchool && selectedBag!=null;
        /// <summary>학교 표시/검증 담당 읽기: 실제 봉투·배달지·방식을 확인하는 단계. 아직 호출·소비·정산하지 않는다.</summary>
        public bool IsSchoolReviewOpen => IsSchoolDelivery && stage==6;
        bool CanPlanSchool => CanAct && InRange && !emerging && !run.Batch.Delivery.IsCompleted(Order.orderId);
        int changeGiven;
        /// <summary>학교 결제 표시 담당 읽기. 금액 편집은 현금 화면에서만 가능하고 일시정지/종료 때 false다.</summary>
        public bool CanEditSchoolCash => IsSchoolDelivery && stage==4 && cashChosen && CanDeliver;
        public bool SchoolHandDelivery => IsSchoolDelivery && method==DeliveryAction.Hand;
        public bool SchoolCashSelected => SchoolHandDelivery && paymentChosen && cashChosen;
        public int SchoolChangeGiven => changeGiven;
        /// <summary>학교 View 읽기: 이번 화면의 놓기/직접 전달 계획. None은 미선택이다. 놓기 계획은 확정 때, 직접 전달 노크는 학생을 부를 때 실행한다.</summary>
        public DeliveryAction SchoolPlan => schoolPlan;
        bool emerging,locked,oldMovement,finishedReaction;
        Coroutine presentationRoutine,emergenceRoutine;
        int presentationToken;
        bool finishingSchoolDelivery;
        Transform TargetDoor => doors[targetRoom-101];
        DeliveryOrder Order => run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]);
        int OrderCustomerIndex => System.Array.IndexOf(run.Batch.Rooms,targetRoom);
        int ResidentIndex => targetRoom-101;
        Stage1DeliveryArt.Customer Resident => firstPerson!=null && firstPerson.stage1Art!=null && ResidentIndex>=0 && ResidentIndex<firstPerson.stage1Art.customers.Length?firstPerson.stage1Art.customers[ResidentIndex]:null;
        /// <summary>현관 HUD 읽기: 실제 집의 주문은 봉투 선택·확인·인계 중에도 유지한다. 주문 없는 집/현관 종료는 false.
        /// 주문/정산/시간은 변경하지 않으며 HUD가 활성화된 동안 매 프레임 읽는다.</summary>
        public bool ShowCurrentOrderRequests => OrderCustomerIndex>=0 &&
            (!run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[OrderCustomerIndex]) ||
             stage==5 && firstPerson!=null && firstPerson.IsOpen && lastResult?.OrderId==run.Batch.OrderIds[OrderCustomerIndex]);
        /// <summary>지도/현관 표시 담당 읽기: 현재 문 주소. 주택가는 12-2 등 실제 주소를 반환한다.</summary>
        public string InteractionAddress => TargetAddress;
        // 주문이 없는 두 집도 기존 주민 외형을 재사용한다. 새로운 주문은 만들지 않는다.
        int CustomerIndex => run.stageData!=null?targetRoom-101:OrderCustomerIndex>=0?OrderCustomerIndex:(targetRoom-101)%customers.Length;
        string TargetAddress => run.Address(targetRoom-101);
        int PresentationCustomerIndex => IsSchoolDelivery && OrderCustomerIndex>=0 &&
            run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[OrderCustomerIndex]).awkwardKorean?3:CustomerIndex;
        bool InRange {get {var point=UsesParkInteraction?Customer:run!=null && OrderCustomerIndex>=0 && (firstPerson==null || !firstPerson.IsOpen) && run.Batch.Outside[targetRoom-101]?Customer:TargetDoor;
            return Mathf.Abs(player.position.x-point.position.x)<=interactionRadius && Mathf.Abs(player.position.y-point.position.y)<1.5f;}}
        /// <summary>HUD가 읽는 모달 표시 상태. 버튼 겹침을 막는 표시 정보이며 판정에는 사용하지 않는다.</summary>
        public bool IsModalOpen => studioHall!=null ? studioHall.IsBusy : view.IsReceiptOpen || view.window.activeSelf || stage==5 || (paymentView!=null && paymentView.IsOpen) || (IsSchoolDelivery && stage==1) || emerging || (firstPerson!=null && firstPerson.IsOpen);
        /// <summary>구버전 순찰 연결 호환용. 학교는 1인칭·자동 연출을 포함한 모든 시점에서 발각되므로 항상 false다.
        /// C 은신만 SchoolDeliveryController.IsHidden으로 별도 보호한다.</summary>
        public bool ProtectsFromSchoolDetection => false;
        /// <summary>학교 표시 담당 읽기: 문 앞 학생 등장·응대·결제·수령 연출. 닫힌 문에서의 봉투 선택과 C 은신은 포함하지 않는다.
        /// 이 값은 순찰이나 시계를 멈추지 않는다. 매 프레임 현재 값을 읽고 별도 상태 변경은 하지 않는다.</summary>
        public bool IsSchoolStudentOpen => IsSchoolFirstPersonOpen && (emerging || run.Batch.Outside[targetRoom-101]);
        /// <summary>학교 경고등 담당 읽기: F 진입부터 선택·확인·학생 응대·내려놓기까지의 1인칭 화면.
        /// 매 프레임 현재 값을 읽으며 시계·순찰·발각 판정은 변경하지 않는다.</summary>
        public bool IsSchoolFirstPersonOpen => IsSchoolDelivery && isActiveAndEnabled && firstPerson!=null && firstPerson.IsOpen;
        /// <summary>이전 화면 연결 호환용. 현재는 교실 입장이 아닌 문 앞 학생 응대 화면 여부를 반환한다.</summary>
        public bool IsSchoolClassroomOpen => IsSchoolStudentOpen;
        RivalDeliveryPursuit rival;
        internal bool CanUseRivalInteraction => CanAct && stage == 0 && !IsModalOpen;
        bool CanAct => !SchoolInputBlocked && isActiveAndEnabled && run!=null && !run.Ended && Flow.Instance.CanAcceptActions && !(GetComponent<Stage3TugView>()?.IsShowing ?? false);
        // 3번째 정산은 이미 확정한다. 학교의 마지막 봉투/학생 연출을 마친 뒤 성공 확인 또는 실패 화면을 표시한다.
        bool CompletingSchoolResult => finishingSchoolDelivery && Flow.Instance.Stage2ResultPresentationPending;
        /// <summary>프론트/B 읽기: 가까운 문에서 F 안내와 메뉴 진입이 공유하는 조건. NPC가 안에 있어도 동작하며
        /// 다른 창·일시정지·로딩·등장·결과 중은 false다. 공원 주민은 도둑 포획 전에도 응대할 수 있다.
        /// 반경은 Inspector의 doorInteractionRadius(월드 단위)다.</summary>
        public bool CanStartInteraction => stage==0 && CanAct && !Flow.Instance.Session.Stage4EarlyClearRequested &&
            !view.IsReceiptOpen && !view.window.activeSelf && !emerging &&
            Vector2.Distance(player.position,InteractionTarget.position)<=doorInteractionRadius;
        internal bool UsesParkInteraction => run?.StageNumber == 4;
        internal bool ParkDeliveryUiFocused => UsesParkInteraction && (ActiveDestinationId != null ||
            (view != null && view.handoffIcon != null && view.handoffIcon.gameObject.activeSelf));
        bool CanDeliver => CanAct && !run.Batch.Delivery.IsCompleted(Order.orderId) && InRange && !emerging && (method==DeliveryAction.Door?
            CustomerState==DeliveryCustomerState.Inside:method==DeliveryAction.Hand && CustomerState==DeliveryCustomerState.Available);
        public TutorialDeliveryData PresentationData => presentation;
        public Transform Player => player;
        public Transform Doorstep => TargetDoor;
        /// <summary>프론트 읽기 전용: Deliver의 F 진입 반경과 동일한 현관 기준점이다. 직접 전달 가능 여부는 기존 NPC 거리 판정을 유지한다.</summary>
        public Transform InteractionTarget => UsesParkInteraction ? Customer : TargetDoor;
        /// <summary>결과 UI 담당: 이미 확정된 A 정산을 읽어 원 단위로 표시한다. 미확정이면 안내만 반환하며 재화·소비를 변경하지 않는다.</summary>
        public string SettlementSummary {
            get {
                var settlement=Flow.Instance?.Session.SettledOrders.FirstOrDefault(s=>s.Outcome.OrderId==lastResult?.OrderId);
                if(settlement==null)return "정산 내역을 확인 중입니다.";
                string loss=settlement.Outcome.ChangeLoss>0?$"\n거스름돈 손실 -{settlement.Outcome.ChangeLoss:N0}원":"";
                return $"기본 보상 {settlement.Outcome.BaseReward:N0}원\n감액 {settlement.AppliedPenaltyPercent}% (-{settlement.DiscountAmount:N0}원){loss}\n<b>정산 금액 {settlement.NetReward:N0}원</b>";
            }
        }
        public Transform Customer => run.stageData!=null?customers[CustomerIndex].transform:OrderCustomerIndex>=0?customers[OrderCustomerIndex].transform:TargetDoor;
        public DeliveryCustomerState CustomerState => emerging?DeliveryCustomerState.Emerging:
            UsesParkInteraction || run.Batch.Outside[targetRoom-101]?DeliveryCustomerState.Available:DeliveryCustomerState.Inside;
        public DeliveryResult LastResult => lastResult;
        public int RemainingBags => run.Batch.Delivery.BagCount;
        public int PendingOrderCount => run.Batch.OrderIds.Count(id=>!run.Batch.Delivery.IsCompleted(id));
        public bool ReactionFinished => finishedReaction;
        void OnEnable()
        {
            if(run==null || run.Ended)return;
            if(stage==5 && lastResult!=null && !finishedReaction)
                presentationRoutine=StartCoroutine(Present(lastResult));
            else if(stage!=5){stage=0;view.Hide();}
        }
        System.Collections.IEnumerator Start()
        {
            // 연습 씬 직접 실행/재시도에서는 공통 로딩 종료 후 독립 회차와 자동 봉투가 준비될 때까지 기다린다.
            if (gameObject.scene.name == "Stage5_Delivery_Practice")
                while (Stage1Run.Instance == null || Stage1Run.Instance.Batch == null)
                {
                    Stage1Run.Instance?.EnsureStarted();
                    yield return null;
                }
            run=Stage1Run.Instance;run.EnsureStarted();
            if(run.IsStudio)
            {
                view.Hide();
                view.SetReceiptButton(false);
                foreach (var entry in receiptEntries) entry.gameObject.SetActive(false);
                selectedReceiptLabel.gameObject.SetActive(false);
                var oldReceiptBackground=view.transform.Find("선택 주문 배경");
                if(oldReceiptBackground!=null)oldReceiptBackground.gameObject.SetActive(false);
                foreach (var resident in customers) resident.enabled=false;
                foreach (var bag in doorBags) bag.enabled=false;
                studioHall=gameObject.AddComponent<StudioDeliveryHall>();
                studioHall.Initialize(this,run);
                yield break;
            }
            if(firstPerson!=null)firstPerson.UseTutorialDoorstepPlacement=run.IsSchool;
            presentation=Instantiate(run.recipeSource);presentation.usePracticeBags=false;
            var map=Camera.main!=null?Camera.main.GetComponent<Stage1CameraFollow>()?.map:null;
            if (UsesParkInteraction && parkViewPrefab != null && parkViewArt != null && map != null)
            {
                firstPerson = Instantiate(parkViewPrefab, view.transform);
                firstPerson.ConfigureParkView(map, parkViewArt);
                view.firstPerson = firstPerson;
            }
            UpdateSelected();view.Bind(this);view.Hide();
            foreach(var entry in receiptEntries) {entry.onClick.RemoveAllListeners();entry.gameObject.SetActive(false);}
            if(run.ReturnPositionX.HasValue)player.position=new Vector3(run.ReturnPositionX.Value,player.position.y,player.position.z);
            // 월드 복귀 뒤에도 문/벽 장식보다 앞에서 바닥 봉투를 유지한다. 크기와 에셋은 보존한다.
            for (int i = 0; i < doorBags.Length; i++) {
                var bag = doorBags[i];
                if(map!=null)bag.sortingLayerID=map.sortingLayerID;
                bag.sortingOrder=Mathf.Max(30,map!=null?map.sortingOrder+1:30);
                bag.maskInteraction=SpriteMaskInteraction.None;
                if (run.IsSchool) bag.transform.position += Vector3.down * .12f;
                else if (i < doors.Length) {
                    var position = bag.transform.position;
                    position.x = doors[i].position.x + Mathf.Max(.72f, Mathf.Abs(position.x - doors[i].position.x));
                    bag.transform.position = position;
                }
            }
            RefreshWorld();
            if(run.StageNumber==3)gameObject.AddComponent<Stage3TugView>();
            rival = RivalDeliveryPursuit.Connect(this, run, map);
        }
        void UpdateSelected()
        {
            presentation.order=Order;
            presentation.destinationDisplayName=UsesParkInteraction
                ? run.stageData.ResidentAppearance(Order.customerId) : run.DestinationLabel(Order.destinationId);
            presentation.customerDisplayName=Resident!=null?Resident.displayName:run.stageData!=null?run.stageData.residents[CustomerIndex]:run.IsSchool?"학생":new[]{"할머니","회사원","주민"}[run.SelectedOrder];

        }
        /// <summary>구버전 연결 호환용. 영수증 선택은 폐지되었으며 현관 진입 시 해당 주문을 자동 선택한다.</summary>
        public void SelectReceipt(int index) { }
        /// <summary>구버전 버튼 연결 호환용. 영수증 창은 표시하지 않는다.</summary>
        public void OpenTravelReceipt() { view.CloseReceipts(); }
        /// <summary>HUD 읽기: 상호작용 중인 실제 배달지 ID. 이동/결과 중은 null이며 주문·정산 상태를 바꾸지 않는다.</summary>
        public string ActiveDestinationId => stage==1 || stage==2 || stage==3 || stage==4 || stage==6 || (firstPerson!=null && firstPerson.IsOpen) ? TargetAddress : null;
        void RefreshWorld()
        {
            if(run.stageData!=null) {
                for (int i = 0; i < customers.Length; i++)
                    customers[i].enabled = UsesParkInteraction;
                for(int i=0;i<5;i++)doorBags[i].enabled=run.Batch.LeftBags[i];
                return;
            }
            if(lastBatch!=run.Batch.BatchNumber) {
                lastBatch=run.Batch.BatchNumber;
                for(int i=0;i<3;i++)customers[i].transform.position=new Vector3(doors[run.Batch.Rooms[i]-101].position.x+.9f,customers[i].transform.position.y,0);
            }
            for(int i=0;i<3;i++)customers[i].enabled=firstPerson==null && run.Batch.Outside[run.Batch.Rooms[i]-101] && !run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[i]);
            for(int i=0;i<5;i++)doorBags[i].enabled=run.Batch.LeftBags[i];
        }
        void Update()
        {
            if(run==null || studioHall!=null)return;
            if(run.Ended && !CompletingSchoolResult || Flow.Instance.IsEndingPending && !finishingSchoolDelivery) {AbortForEnd();return;}
            if(CompletingSchoolResult)return;
            RefreshWorld();
            if(stage==0)targetRoom=NearestRoom();
            view.SetPrompt(CanStartInteraction && rival?.CanCapture() != true);
            if(stage==1 && !InRange)Close();
            var k=Keyboard.current;if(k==null)return;
            if(k.escapeKey.wasPressedThisFrame && !CookAndRun.Progression.GameplayLoadingBridge.PauseShortcutConsumedThisFrame) {
                if(view.IsReceiptOpen) {Flow.Instance.ConsumePauseShortcut();GameAudio.Play(SoundCue.Cancel);view.CloseReceipts();}
                else if(stage!=0) {Flow.Instance.ConsumePauseShortcut();Close();}
                return;
            }
            if (stage == 5 && finishedReaction && CanAct && view.primary.isActiveAndEnabled &&
                view.primary.IsInteractable() && k.spaceKey.wasPressedThisFrame)
            {
                view.primary.onClick.Invoke();
                return;
            }
            if (stage == 5 && finishedReaction && CanAct && view.secondary.isActiveAndEnabled && view.ReadKeyboardActions()) return;
            if (CanAct && (stage == 2 || stage == 4 || stage == 6) && view.ReadKeyboardActions()) return;
            if (k.fKey.wasPressedThisFrame && rival != null && rival.TryCapture())
            {
                return;
            }
            if (IsSchoolDelivery && CanAct && menuFrame != Time.frameCount &&
                paymentView != null && paymentView.ReadKeyboardActions()) return;
            if(IsSchoolDelivery && stage==3 && CanAct && menuFrame!=Time.frameCount &&
                (k.fKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame))Confirm();
            if(acceptDoorKey && stage==0 && !view.IsReceiptOpen && k.fKey.wasPressedThisFrame) {OpenInteraction();return;}
            if((stage==1 || IsSchoolDelivery && stage==2) && !view.IsReceiptOpen && CanAct) {
                view.SetMenuKeyboardState(k.digit1Key.isPressed||k.numpad1Key.isPressed?1:k.digit2Key.isPressed||k.numpad2Key.isPressed?2:k.digit3Key.isPressed||k.numpad3Key.isPressed?3:0);
                if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame)ActivateInteractionSlot(1);
                else if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame)ActivateInteractionSlot(2);
                else if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame)ActivateInteractionSlot(3);
            }
        }
        int NearestRoom()
        {
            var nearest = Enumerable.Range(0, 5);
            return 101 + nearest.OrderBy(i => Mathf.Abs(player.position.x -
                (UsesParkInteraction ? customers[i].transform.position.x : doors[i].position.x))).First();
        }

        /// <summary>범위 안 상호작용을 연다. 공원은 현재 주문을 유지하고 실제 주민을 잠그며, 나머지는 기존 문 주소의 주문을 자동 선택한다.</summary>
        public void OpenInteraction()
        {
            if(studioHall!=null){studioHall.OpenDoor();return;}
            if(stage==0)targetRoom=NearestRoom();
            if(!CanStartInteraction)return;
            int matching=UsesParkInteraction ? -1 :
                System.Array.FindIndex(run.Batch.OrderIds,id=>run.Batch.Delivery.ReadOrder(id).destinationId==TargetAddress);
            if(matching>=0)run.SelectedOrder=matching;
            else if(run.Batch.Delivery.IsCompleted(Order.orderId)) {
                int next=System.Array.FindIndex(run.Batch.OrderIds,id=>!run.Batch.Delivery.IsCompleted(id));
                if(next>=0)run.SelectedOrder=next;
            }
            UpdateSelected();
            // 현관에 새로 진입하면 항상 노크/벨/문 앞의 세 행동부터 시작한다. 실제 호출 이력은 보존한다.
            run.Batch.Outside[targetRoom-101]=false;
            stage=1;
            if(IsSchoolDelivery) {
                schoolPlan=DeliveryAction.None;selectedBag=null;method=DeliveryAction.None;stage=2;menuFrame=Time.frameCount;
                paymentChosen=cashChosen=schoolKnockChosen=schoolChoosingKnock=false;changeGiven=0;
                view.ShowSchoolChoices();
                if(Order.destinationId!=targetRoom.ToString())view.SetMessage($"현재 1-{targetRoom%100}반 · 배달지가 달라요!");
            } else view.ShowInteractionMenu(CustomerState);
            if (firstPerson != null)
            {
                if (UsesParkInteraction && firstPerson.IsParkView)
                {
                    firstPerson.SelectParkResident(Customer.GetComponent<Stage4ParkResident>());
                    firstPerson.Open(true);
                    SetMovementLocked(true);
                }
                else
                {
                    firstPerson.SelectStage1Customer(IsSchoolDelivery?PresentationCustomerIndex:ResidentIndex);
                    firstPerson.SelectStage3House(ResidentIndex);
                    firstPerson.Open(false);
                }
            }
            if(!IsSchoolDelivery) {
                string hint=matching>=0 && run.Batch.Delivery.IsCompleted(Order.orderId)?"이 집의 배달은 이미 완료했어요.":"";
                view.SetMessage(hint);if(firstPerson!=null)firstPerson.ShowStage3InteractionHint(hint);
            }
            GameAudio.Play(SoundCue.MenuOpen);

        }
        /// <summary>마우스/숫자키 공통. 고객 등장 후 2/3과 같은 프레임 중복 요청은 거부한다.</summary>
        public bool ActivateInteractionSlot(int slot)
        {
            if(IsSchoolDelivery && stage==2) {
                if(menuFrame==Time.frameCount || SchoolChoosingBag)return false;
                bool accepted=schoolChoosingKnock?(slot==1||slot==2)&&ChooseSchoolKnock(slot==1):SelectSchoolMethod(slot);
                if(accepted)menuFrame=Time.frameCount;return accepted;
            }
            if(!CanAct || stage!=1 || view.IsReceiptOpen || !InRange || emerging || menuFrame==Time.frameCount || !view.actionArea.activeInHierarchy)return false;
            if(IsSchoolDelivery)return false;
            if(CustomerState==DeliveryCustomerState.Available) {if(slot!=1)return false;ChooseDelivery(DeliveryAction.Hand);}
            else if(slot==3)ChooseDelivery(DeliveryAction.Door);
            else if(slot==1||slot==2) {
                if(!run.Batch.Call(run.SelectedOrder,targetRoom,slot==1?DeliveryAction.Knock:DeliveryAction.Bell))return false;
                if(firstPerson!=null) {
                    emerging=true;view.Hide();
                    emergenceRoutine=StartCoroutine(EmergeFirstPerson(slot==1?DeliveryAction.Knock:DeliveryAction.Bell));
                } else {
                    GameAudio.Play(slot==1?SoundCue.Knock:SoundCue.Bell);
                    stage = 0;
                    view.Hide();
                    run.Batch.Outside[targetRoom-101] = true;
                    if (OrderCustomerIndex >= 0)
                    {
                        emerging = true;
                        emergenceRoutine = StartCoroutine(Emerge(OrderCustomerIndex));
                    }
                }
            } else return false;
            menuFrame=Time.frameCount;return true;
        }
        /// <summary>학교 문 앞의 방식 버튼 담당: 1=문 앞 놓기, 2=선결제 전달, 3=현금 받고 전달.
        /// 결제 불일치/종료/범위 밖은 false이며 안내만 표시한다. 수락 뒤 노크 O/X를 선택하며 봉투는 아직 소비하지 않는다.</summary>
        public bool SelectSchoolMethod(int slot) {
            if(!IsSchoolDelivery || stage!=2 || !CanPlanSchool || slot<1 || slot>3 || IsSchoolClassroomOpen || SchoolChoosingBag)return false;
            if(slot!=1 && (Order.payment==DeliveryPayment.Cash)!=(slot==3)) {
                view.SetMessage(slot==3?"선결제 주문이에요. 선결제 전달을 골라 주세요.":"현금 주문이에요. 현금 받고 전달을 골라 주세요.");return false;
            }
            method=slot==1?DeliveryAction.Door:DeliveryAction.Hand;schoolPlan=method;
            paymentChosen=slot!=1;cashChosen=slot==3;changeGiven=0;
            schoolKnockChosen=false;schoolChoosingKnock=true;view.UpdateActions(schoolPlan);view.SetMessage("");return true;
        }
        /// <summary>학교 노크 O/X 버튼 담당. true=노크, false=생략. 계획만 저장하며 실제 노크는 전달 확정/학생 부르기 때 한 번 실행한다.</summary>
        public bool ChooseSchoolKnock(bool knock) {
            if(!IsSchoolDelivery || stage!=2 || !CanPlanSchool || !schoolChoosingKnock || method==DeliveryAction.None)return false;
            schoolPlan=method|(knock?DeliveryAction.Knock:DeliveryAction.None);schoolKnockChosen=true;schoolChoosingKnock=false;
            selectedBag=null;view.ShowBags(run.Batch.Delivery,Order,schoolPlan);return true;
        }
        /// <summary>학교 방식 다시 선택 버튼. 가방을 닫고 미확정 봉투 선택·노크·방식 계획을 지운다. 실제 봉투는 소비하지 않는다.</summary>
        public void ResetSchoolMethod() {
            if(!IsSchoolDelivery || stage!=2 || !CanPlanSchool || IsSchoolClassroomOpen)return;
            selectedBag=null;method=schoolPlan=DeliveryAction.None;paymentChosen=cashChosen=schoolKnockChosen=schoolChoosingKnock=false;
            view.ShowSchoolChoices();
        }
        IEnumerator Emerge(int index)
        {
            var npc=customers[index];var destination=npc.transform.position;
            float t=0;
            while(t<.4f && !run.Ended) {
                t+=Time.deltaTime;npc.enabled=true;npc.transform.position=destination+Vector3.up*(1-Mathf.Clamp01(t/.4f))*.2f;yield return null;
            }
            npc.transform.position=destination;emerging=false;emergenceRoutine=null;
        }
        IEnumerator EmergeFirstPerson(DeliveryAction action)
        {
            yield return firstPerson.Call(action);
            if(run.Ended)yield break;
            run.Batch.Outside[targetRoom-101]=true;
            emerging=false;emergenceRoutine=null;stage=1;
            view.ShowInteractionMenu(CustomerState);
        }
        void EnsurePaymentView() {
            if(paymentView!=null)return;
            var go=new GameObject("SchoolPayment",typeof(RectTransform),typeof(SchoolPaymentView));
            go.transform.SetParent(view.transform,false);paymentView=go.GetComponent<SchoolPaymentView>();paymentView.Bind(this);
        }
        /// <summary>구버전 결제 선택 연결 호환. 가방의 방식 선택으로 위임하며 학생 앞에서 결제를 다시 고르지 않는다.</summary>
        public bool ChooseSchoolPayment(bool cash) {
            return SelectSchoolMethod(cash?3:2);
        }
        /// <summary>현금 버튼 담당: 천원/오천원/만원 또는 0(초기화)만 수락. 합계는 0~50,000원이며 정산 전까지 표시만 바꾼다.</summary>
        public bool AddSchoolChange(int amount) {
            if(!CanEditSchoolCash || (amount!=0 && amount!=1000 && amount!=5000 && amount!=10000) || changeGiven+amount>50000)return false;
            changeGiven=amount==0?0:changeGiven+amount;paymentView.UpdateCash(changeGiven);return true;
        }
        /// <summary>문 앞은 집 안 상태, 직접 전달은 나온 고객 상태에서만 선택. 거부 시 봉투/주문 변경 없음.</summary>
        public void ChooseDelivery(DeliveryAction value)
        {
            if(!CanAct || stage!=1 || view.IsReceiptOpen || !InRange || emerging || (IsSchoolDelivery && value!=DeliveryAction.Hand) ||
                (value==DeliveryAction.Door?CustomerState!=DeliveryCustomerState.Inside:value!=DeliveryAction.Hand||CustomerState!=DeliveryCustomerState.Available))return;
            method=value;OpenBag();
        }
        public void OpenBag()
        {
            if(IsSchoolDelivery) {
                if(!CanPlanSchool || (stage!=2&&stage!=3&&stage!=4&&stage!=6))return;
                if(paymentView!=null)paymentView.Hide();
                if(firstPerson!=null){firstPerson.SelectStage1Customer(PresentationCustomerIndex);firstPerson.Open(false);}
                run.Batch.Outside[targetRoom-101]=false;stage=2;selectedBag=null;
                if(SchoolChoosingBag)view.ShowBags(run.Batch.Delivery,Order,schoolPlan);else view.ShowSchoolChoices();return;
            }
            if(!CanDeliver || view.IsReceiptOpen || (stage!=1&&stage!=2&&stage!=4))return;
            if(paymentView!=null)paymentView.Hide();
            stage=2;view.ShowBags(run.Batch.Delivery,Order,IsSchoolDelivery?schoolPlan:run.Batch.CallsAt(targetRoom)|method);

        }
        // 기존 씬의 영수증 선택 안내와 배경은 표시하지 않는다. 요청사항은 HUD 한 곳에서 표시한다.
        internal void LayoutOrderContext()
        {
            if(selectedReceiptLabel!=null)selectedReceiptLabel.gameObject.SetActive(false);
            var background=view.transform.Find("선택 주문 배경");
            if(background!=null)background.gameObject.SetActive(false);
        }
        /// <summary>가방 선택 콜백. 버전을 보관해 오래된 확인 요청을 거부한다.</summary>
        public void SelectBag(string id)
        {
            if(stage!=2 || (IsSchoolDelivery?!SchoolChoosingBag || !CanPlanSchool:!CanDeliver) || view.IsReceiptOpen || run.Batch.Delivery.ReadBag(id)==null)return;
            selectedBag=id;selectedRevision=run.Batch.Delivery.Revision;view.Highlight(id);
        }
        /// <summary>가방의 전달 확인 버튼 담당. 실제 봉투·배달지·행동을 보여 주며 학교는 호출/소비/정산 없이 확인 단계로 간다.
        /// 선택 없음·버전 변경·종료 때 현재 화면을 유지한다. 다시 선택은 OpenBag, 확정은 Confirm으로 연결한다.</summary>
        public void OpenConfirmation()
        {
            if(IsSchoolDelivery){
                if(!CanConfirmSchoolPlan || run.Batch.Delivery.ReadBag(selectedBag)==null || selectedRevision!=run.Batch.Delivery.Revision)return;
                stage=6;view.ShowConfirmation(run.Batch.Delivery.ReadBag(selectedBag),schoolPlan);
                ShowConfirmationDestination();
                if(SchoolHandDelivery)view.confirmationPlan.text="노크 "+((schoolPlan&DeliveryAction.Knock)!=0?"O":"X")+" · "+(SchoolCashSelected?"현금 받고 전달":"선결제 전달");
                return;
            }
            if(stage!=2 || !CanDeliver || view.IsReceiptOpen || selectedBag==null)return;
            var bag=run.Batch.Delivery.ReadBag(selectedBag);if(bag==null)return;
            stage=4;view.ShowConfirmation(bag,IsSchoolDelivery?run.Batch.Calls(run.SelectedOrder)|method:run.Batch.CallsAt(targetRoom)|method);
            if (UsesParkInteraction)
            {
                view.confirmationDestination.text = "인상착의 · " + run.stageData.ResidentAppearance(Order.customerId);
                return;
            }
            view.ShowConfirmationAddress(run.DestinationLabel(Order.destinationId),run.DestinationLabel(TargetAddress),Order.destinationId!=TargetAddress);
        }
        void ShowConfirmationDestination()
        {
            string current=targetRoom.ToString();
            view.ShowConfirmationAddress(Destination(Order.destinationId),Destination(current),Order.destinationId!=current);
        }
        IEnumerator OpenSchoolStudent()
        {
            yield return firstPerson.Call((schoolPlan&DeliveryAction.Knock)!=0?DeliveryAction.Knock:DeliveryAction.None);
            if(run.Ended || Flow.Instance.IsEndingPending)yield break;
            run.Batch.Outside[targetRoom-101]=true;emerging=false;emergenceRoutine=null;
            stage=SchoolCashSelected?4:3;menuFrame=Time.frameCount;EnsurePaymentView();
            if(SchoolCashSelected)paymentView.ShowCash(Order,changeGiven);else paymentView.ShowChoice();
            if(Order.destinationId!=targetRoom.ToString())paymentView.ShowMessage($"현재 1-{targetRoom%100}반 · 배달지가 달라요!");
        }
        /// <summary>확인/결제 버튼 담당. 학교 직접 전달의 첫 확인은 학생만 부르고, 학생 응대/결제의 확인에서 최종 전달한다.
        /// 문 앞 놓기는 확인창에서 확정한다. 오배달도 감액 후 봉투 하나만 소비하며 종료/재선택/중복/이전 시도는 무소비.</summary>
        public void Confirm()
        {
            if(IsSchoolReviewOpen && SchoolHandDelivery) {
                if(!CanPlanSchool || firstPerson==null || selectedBag==null || !schoolKnockChosen ||
                    selectedRevision!=run.Batch.Delivery.Revision || run.Batch.Delivery.ReadBag(selectedBag)==null)return;
                if((schoolPlan&DeliveryAction.Knock)!=0 && !run.Batch.Call(run.SelectedOrder,targetRoom,DeliveryAction.Knock))return;
                view.Hide();emerging=true;
                firstPerson.SelectStage1Customer(PresentationCustomerIndex);firstPerson.Open(false);
                emergenceRoutine=StartCoroutine(OpenSchoolStudent());return;
            }
            if((IsSchoolDelivery?(SchoolCashSelected?stage!=4:SchoolHandDelivery?stage!=3:stage!=6) || !schoolKnockChosen:stage!=4) || !CanDeliver || view.IsReceiptOpen || selectedBag==null)return;
            if(SchoolHandDelivery && !paymentChosen)return;
            int token=run.AttemptToken;
            string recipientId = UsesParkInteraction ? Customer.GetComponent<Stage4ParkResident>()?.RecipientId ?? string.Empty : null;
            string extra=!UsesParkInteraction && Order.destinationId!=TargetAddress?$"{Destination(Order.destinationId)} 주문을 {Destination(TargetAddress)}에 전달했습니다. 100% 감액됩니다.":null;
            var actions=IsSchoolDelivery?schoolPlan|run.Batch.Calls(run.SelectedOrder):run.Batch.CallsAt(targetRoom)|method;
            if(!run.Batch.Delivery.TryDeliverAccepted(Order.orderId,selectedBag,actions,
                selectedRevision,true,r=>run.Settle(r,targetRoom,token),extra,out var result,out var rejection,
                SchoolCashSelected?(int?)changeGiven:null,actualRecipientId:recipientId)) {
                if(paymentView!=null && paymentView.IsOpen)paymentView.ShowMessage(rejection);else view.SetMessage(rejection);return;}
            lastResult=result;stage=5;finishedReaction=false;
            if(paymentView!=null)paymentView.Hide();
            if(IsSchoolDelivery && firstPerson!=null) {
                presentationToken=token;finishingSchoolDelivery=Flow.Instance.SetStage2DeliveryPresentation(this,token,true);
            }
            if(IsSchoolDelivery && firstPerson==null && !SchoolHandDelivery && (schoolPlan&DeliveryAction.Knock)!=0)GameAudio.Play(SoundCue.Knock);
            if(method==DeliveryAction.Door && doorBags!=null)run.Batch.LeftBags[targetRoom-101]=true;
            if(firstPerson!=null)view.Hide();else view.BeginHandoff(result);
            presentationRoutine=StartCoroutine(Present(result));run.NotifyChanged();Flow.Instance.PublishStage1Settlement();
        }
        IEnumerator Present(DeliveryResult result)
        {
            string response=Resident!=null?ResidentReply(result.Success):firstPerson!=null && firstPerson.stage3Art!=null?"":GameAudio.ReactionLine(result.Success);
            bool npcPresentation=firstPerson!=null;
            if(npcPresentation) {
                if(IsSchoolDelivery && (result.Actions&DeliveryAction.Door)!=0 && (result.Actions&DeliveryAction.Knock)!=0)
                    yield return firstPerson.KnockAtClosedDoor();
                yield return firstPerson.Deliver(result,response,CurrentCustomerVoice);
                if(run.Ended && !CompletingSchoolResult)yield break;
                firstPerson.Close();
                run.Batch.Outside[targetRoom-101]=false;
                ReleaseSchoolPresentation();
                if(run.Ended || Flow.Instance.IsEndingPending) {finishedReaction=true;presentationRoutine=null;yield break;}
            } else {
                if(IsSchoolDelivery && (result.Actions&DeliveryAction.Knock)!=0)yield return new WaitForSeconds(.4f);
                yield return view.AnimateHandoff(UsesParkInteraction && (result.Actions & DeliveryAction.Hand) != 0 ? Customer : TargetDoor);
            }
            if(run.Ended)yield break;
            float audioSeconds=npcPresentation?0:GameAudio.PlayDelivery(result,result.Success,IsSchoolDelivery?NpcVoice.None:CurrentCustomerVoice,this);
            view.customerPortrait.sprite=CustomerIndex>=0?customers[CustomerIndex].sprite:null;
            view.ShowReaction(result,response,CustomerState!=DeliveryCustomerState.Available);
            view.ShowCustomerResponse(Resident!=null || firstPerson?.IsParkView==true?"":response);
            if(IsSchoolDelivery)view.speech.gameObject.SetActive(false);
            if(firstPerson==null)yield return new WaitForSeconds(Mathf.Max(1.2f,audioSeconds));
            if(run.Ended)yield break;
            finishedReaction=true;view.AllowResultAcknowledge();
            view.primary.onClick.RemoveAllListeners();view.primary.onClick.AddListener(AcknowledgeResult);
            view.primaryLabel.gameObject.SetActive(true);view.primaryLabel.text="확인 · 다음 배달";
            if(IsSchoolDelivery)DeliverySharedArtwork.Button(view.primary);
            var session = Flow.Instance.Session;
            if (session.CanChooseEarlyClear)
                view.ShowEarlyClearChoice(FinishAfterMinimumOrders, session.ChapterNumber == 4 && !session.Stage4CourierBound);
            else
                view.ShowNextDeliveryShortcut();
            presentationRoutine=null;
        }

        void FinishAfterMinimumOrders()
        {
            if (!CanAct || stage != 5 || !finishedReaction ||
                !Flow.Instance.TryFinishAfterMinimumOrders(run.AttemptToken)) return;
            if (Flow.Instance.Session.Stage4AwaitingCourierCapture) AcknowledgeResult();
        }
        string ResidentReply(bool success)
        {
            string line=Resident!=null?(OrderCustomerIndex<0?Resident.noOrderLine:success?Resident.successLine:Resident.failureLine):null;
            return string.IsNullOrWhiteSpace(line)?(success?"배달 고마워요. 잘 먹을게요!":"요청사항을 다시 확인해 주세요."):line;
        }
        /// <summary>한 건의 결과 확인. 나머지 고객을 계속 배달하며, 세 주문 처리 후 새 묶음을 받는다.</summary>
        public void AcknowledgeResult()
        {
            if(!CanAct || stage!=5 || !finishedReaction)return;
            if(IsSchoolDelivery && firstPerson!=null)firstPerson.Close();
            stage=0;lastResult=null;selectedBag=null;method=DeliveryAction.None;view.Hide();
            for(int i=0;i<run.Batch.OrderIds.Length;i++)if(run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[i]))run.Batch.Outside[run.Batch.Rooms[i]-101]=false;
            if(run.Batch.AllCompleted) {
                run.NextBatch();lastBatch=-1;
                foreach(var bag in doorBags)bag.enabled=false;
            }
            int next=System.Array.FindIndex(run.Batch.OrderIds,id=>!run.Batch.Delivery.IsCompleted(id));
            run.SelectedOrder=Mathf.Max(0,next);
            if (UsesParkInteraction)
            {
                run.ViewedOrderIndex = run.SelectedOrder;
                SetMovementLocked(false);
            }
            UpdateSelected();RefreshWorld();
        }
        public void ReturnToShop() {if(CanAct)run.Travel("Kitchen");}
        string Destination(string id) => UsesParkInteraction ? run.DestinationLabel(id) : IsSchoolDelivery?SchoolOrderWording.Destination(id):id+"호";
        /// <summary>ESC/닫기. 결과 처리 중에는 무시하고 실제 호출 기록은 보존한다.</summary>
        public void Close()
        {
            if(stage==5 || emerging && Resident==null)return;
            if(emergenceRoutine!=null){StopCoroutine(emergenceRoutine);emergenceRoutine=null;}
            emerging=false;
            if(stage!=0)GameAudio.Play(SoundCue.Cancel);
            if(run!=null)run.Batch.Outside[targetRoom-101]=false;
            stage=0;selectedBag=null;method=DeliveryAction.None;view.Hide();
            if(paymentView!=null)paymentView.Hide();
            if(firstPerson!=null)firstPerson.Close();
            if (UsesParkInteraction) SetMovementLocked(false);
        }
        void LateUpdate()
        {
            if(run==null || studioHall!=null)return;
            if(run.Ended && !CompletingSchoolResult || Flow.Instance.IsEndingPending && !finishingSchoolDelivery) {AbortForEnd();return;}
            LayoutOrderContext();
            bool modal=CompletingSchoolResult || !run.Ended && (SchoolInputBlocked || IsModalOpen);
            if(modal && run.hud.navigation!=null)run.hud.navigation.SetActive(false);
            // 자동 요청사항은 조회 표시다. NPC 전달·반응·결과 확인 중에는 영업 시간 진행.
            // 학교는 문 앞 응대/봉투 선택/결제 중에도 시계가 흐른다. 순찰과 플레이어 입력 잠금은 분리한다.
            // 기존 Stage1의 봉투 선택/전달 확인 시계 정지는 유지한다.
            bool holdClock=!IsSchoolDelivery && stage!=5 && view.window.activeSelf;
            Flow.Instance.SetBusinessClockSuspended(this,holdClock);
            SetMovementLocked(modal);
        }
        void SetMovementLocked(bool modal)
        {
            if(modal && !locked) {
                locked=true;oldMovement=playerMovement.enabled;playerMovement.enabled=false;
                playerBody.linearVelocity=Vector2.zero;playerAnimator.SetBool("isWalking",false);
            } else if(!modal && locked) {playerMovement.enabled=oldMovement;locked=false;}
        }
        void AbortForEnd()
        {
            ReleaseSchoolPresentation();
            if(paymentView!=null)paymentView.Hide();
            if(presentationRoutine!=null) {StopCoroutine(presentationRoutine);presentationRoutine=null;}
            if(emergenceRoutine!=null){StopCoroutine(emergenceRoutine);emergenceRoutine=null;}emerging=false;
            if(firstPerson!=null)firstPerson.Close();
            stage=0;view.Hide();view.SetReceiptButton(false);
            selectedReceiptLabel.gameObject.SetActive(false);
            var background=view.transform.Find("선택 주문 배경");if(background!=null)background.gameObject.SetActive(false);
            Flow.Instance.SetBusinessClockSuspended(this,false);
            if(locked && playerMovement!=null){playerMovement.enabled=oldMovement;locked=false;}
        }
        void OnDisable()
        {
            ReleaseSchoolPresentation();
            if(paymentView!=null)paymentView.Hide();
            StopAllCoroutines();presentationRoutine=emergenceRoutine=null;emerging=false;
            if(firstPerson!=null)firstPerson.Close();
            GameAudio.StopVoice(this);
            if(locked && playerMovement!=null)playerMovement.enabled=oldMovement;locked=false;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
            if(run!=null && player!=null && !run.Ended)run.ReturnPositionX=player.position.x;
        }
        void OnDestroy() {if(presentation!=null)Destroy(presentation);}
        void ReleaseSchoolPresentation() {
            if(finishingSchoolDelivery && Flow.Instance!=null)Flow.Instance.SetStage2DeliveryPresentation(this,presentationToken,false);
            finishingSchoolDelivery=false;
        }
    }
}
