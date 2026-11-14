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
        public NpcVoice CurrentCustomerVoice => Resident!=null?Resident.voice:
            run != null && run.Batch != null && CustomerIndex >= 0 && customerVoices != null && CustomerIndex < customerVoices.Length ? customerVoices[CustomerIndex] : NpcVoice.None;
        public TutorialDeliveryView view;
        /// <summary>프론트: 실제 현관의 NPC/문 표시. 호출과 결과 수락 후에만 재생하며 주문·정산을 변경하지 않는다.</summary>
        public DeliveryFirstPersonPresentation firstPerson;
        public Button[] receiptEntries;
        public Text[] receiptLabels;
        public Text selectedReceiptLabel;
        public Sprite plainButton;
        /// <summary>학교 문 메뉴가 F 입력을 중재할 때 false. 기존 씬은 true이며 배달 행동/정산은 같은 경로를 사용한다.</summary>
        public bool acceptDoorKey=true;
        /// <summary>학교 숨기 담당의 이동/입력 잠금. 표시 상태만 차단하며 시간/주문을 변경하지 않는다.</summary>
        public bool SchoolInputBlocked { get; set; }
        /// <summary>공용 View 읽기: 학교는 놓기 두 방식과 노크 후 학생 직접 전달을 사용한다. 벨은 없다.</summary>
        public bool IsSchoolDelivery => run!=null && run.IsSchool;
        [Min(.1f)] public float interactionRadius=1.15f;
        [Tooltip("문 기준 F 안내/메뉴 진입 반경(월드 단위). NPC 직접 전달의 interactionRadius와 별도이며 안내와 F가 같은 값을 사용한다.")]
        [Min(.1f)] public float doorInteractionRadius=.75f;
        Stage1Run run;
        TutorialDeliveryData presentation;
        DeliveryResult lastResult;
        int targetRoom=101,stage,selectedRevision,lastBatch=-1,menuFrame=-1;
        string selectedBag;
        DeliveryAction method;
        DeliveryAction schoolPlan;
        SchoolPaymentView paymentView;
        bool paymentChosen,cashChosen;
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
        bool InRange {get {var point=run!=null && OrderCustomerIndex>=0 && (firstPerson==null || !firstPerson.IsOpen) && run.Batch.Outside[targetRoom-101]?Customer:TargetDoor;
            return Mathf.Abs(player.position.x-point.position.x)<=interactionRadius && Mathf.Abs(player.position.y-point.position.y)<1.5f;}}
        /// <summary>HUD가 읽는 모달 표시 상태. 버튼 겹침을 막는 표시 정보이며 판정에는 사용하지 않는다.</summary>
        public bool IsModalOpen => view.IsReceiptOpen || view.window.activeSelf || stage==5 || (paymentView!=null && paymentView.IsOpen) || (IsSchoolDelivery && stage==1) || emerging || (firstPerson!=null && firstPerson.IsOpen);
        /// <summary>학교 순찰 담당 읽기: 학생을 만나는 1인칭 화면과 조작 불가능한 등장/전달 연출만 발각에서 보호한다.
        /// 복도의 방법·봉투 선택 및 연출이 끝난 결과 확인은 보호하지 않는다. 순찰·영업 시계를 멈추는 값이 아니다.</summary>
        public bool ProtectsFromSchoolDetection => IsSchoolDelivery && isActiveAndEnabled &&
            (emerging || (firstPerson!=null && firstPerson.IsOpen) || (stage==5 && !finishedReaction));
        bool CanAct => !SchoolInputBlocked && isActiveAndEnabled && run!=null && !run.Ended && Flow.Instance.CanAcceptActions && !(GetComponent<Stage3TugView>()?.IsShowing ?? false);
        /// <summary>프론트/B 읽기: 가까운 문에서 F 안내와 메뉴 진입이 공유하는 조건. NPC가 안에 있어도 동작하며
        /// 다른 창·일시정지·로딩·등장·결과 중은 false다. 반경은 Inspector의 doorInteractionRadius(월드 단위)다.</summary>
        public bool CanStartInteraction => stage==0 && CanAct && !view.IsReceiptOpen && !view.window.activeSelf && !emerging &&
            Vector2.Distance(player.position,TargetDoor.position)<=doorInteractionRadius;
        bool CanDeliver => CanAct && !run.Batch.Delivery.IsCompleted(Order.orderId) && InRange && !emerging && (method==DeliveryAction.Door?
            CustomerState==DeliveryCustomerState.Inside:method==DeliveryAction.Hand && CustomerState==DeliveryCustomerState.Available);
        public TutorialDeliveryData PresentationData => presentation;
        public Transform Player => player;
        public Transform Doorstep => TargetDoor;
        /// <summary>프론트 읽기 전용: Deliver의 F 진입 반경과 동일한 현관 기준점이다. 직접 전달 가능 여부는 기존 NPC 거리 판정을 유지한다.</summary>
        public Transform InteractionTarget => TargetDoor;
        /// <summary>결과 UI 담당: 이미 확정된 A 정산을 읽어 원 단위로 표시한다. 미확정이면 안내만 반환하며 재화·소비를 변경하지 않는다.</summary>
        public string SettlementSummary {
            get {
                var settlement=Flow.Instance?.Session.SettledOrders.FirstOrDefault(s=>s.Outcome.OrderId==lastResult?.OrderId);
                if(settlement==null)return "정산 내역을 확인 중입니다.";
                string loss=settlement.Outcome.ChangeLoss>0?$"\n거스름돈 손실 -{settlement.Outcome.ChangeLoss:N0}원":"";
                return $"받은 금액 {settlement.NetReward:N0}원\n기본 보상 {settlement.Outcome.BaseReward:N0}원\n감액 {settlement.AppliedPenaltyPercent}% (-{settlement.DiscountAmount:N0}원){loss}";
            }
        }
        public Transform Customer => run.stageData!=null?customers[CustomerIndex].transform:OrderCustomerIndex>=0?customers[OrderCustomerIndex].transform:TargetDoor;
        public DeliveryCustomerState CustomerState => emerging?DeliveryCustomerState.Emerging:
            run.Batch.Outside[targetRoom-101]?DeliveryCustomerState.Available:DeliveryCustomerState.Inside;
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
        void Start()
        {
            run=Stage1Run.Instance;run.EnsureStarted();
            presentation=Instantiate(run.recipeSource);presentation.usePracticeBags=false;
            UpdateSelected();view.Bind(this);view.Hide();
            foreach(var entry in receiptEntries) {entry.onClick.RemoveAllListeners();entry.gameObject.SetActive(false);}
            if(run.ReturnPositionX.HasValue)player.position=new Vector3(run.ReturnPositionX.Value,player.position.y,player.position.z);
            // 월드 복귀 뒤에도 문/벽 장식보다 앞에서 바닥 봉투를 유지한다. 크기와 에셋은 보존한다.
            var map=Camera.main!=null?Camera.main.GetComponent<Stage1CameraFollow>()?.map:null;
            foreach(var bag in doorBags) {
                if(map!=null)bag.sortingLayerID=map.sortingLayerID;
                bag.sortingOrder=Mathf.Max(30,map!=null?map.sortingOrder+1:30);
                bag.maskInteraction=SpriteMaskInteraction.None;
                bag.transform.position+=Vector3.down*.12f;
            }
            RefreshWorld();
            if(run.StageNumber==3)gameObject.AddComponent<Stage3TugView>();
        }
        void UpdateSelected()
        {
            presentation.order=Order;presentation.destinationDisplayName=run.DestinationLabel(Order.destinationId);
            presentation.customerDisplayName=Resident!=null?Resident.displayName:run.stageData!=null?run.stageData.residents[CustomerIndex]:run.IsSchool?"학생":new[]{"할머니","회사원","주민"}[run.SelectedOrder];

        }
        /// <summary>구버전 연결 호환용. 영수증 선택은 폐지되었으며 현관 진입 시 해당 주문을 자동 선택한다.</summary>
        public void SelectReceipt(int index) { }
        /// <summary>구버전 버튼 연결 호환용. 영수증 창은 표시하지 않는다.</summary>
        public void OpenTravelReceipt() { view.CloseReceipts(); }
        /// <summary>HUD 읽기: 상호작용 중인 실제 배달지 ID. 이동/결과 중은 null이며 주문·정산 상태를 바꾸지 않는다.</summary>
        public string ActiveDestinationId => stage==1 || stage==2 || stage==3 || stage==4 || (firstPerson!=null && firstPerson.IsOpen) ? TargetAddress : null;
        void RefreshWorld()
        {
            if(run.stageData!=null) {
                foreach(var resident in customers)resident.enabled=false;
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
            if(run==null)return;
            if(run.Ended || Flow.Instance.IsEndingPending && !finishingSchoolDelivery) {AbortForEnd();return;}
            RefreshWorld();
            if(stage==0) {
                targetRoom=101+Enumerable.Range(0,5).OrderBy(i=>Mathf.Abs(player.position.x-doors[i].position.x)).First();
                view.SetPrompt(CanStartInteraction);
            } else view.SetPrompt(false);
            if(stage==1 && !InRange)Close();
            var k=Keyboard.current;if(k==null)return;
            if(k.escapeKey.wasPressedThisFrame && !CookAndRun.Progression.GameplayLoadingBridge.PauseShortcutConsumedThisFrame) {
                if(view.IsReceiptOpen) {Flow.Instance.ConsumePauseShortcut();GameAudio.Play(SoundCue.Cancel);view.CloseReceipts();}
                else if(stage!=0) {Flow.Instance.ConsumePauseShortcut();Close();}
                return;
            }
            if(IsSchoolDelivery && stage==3 && CanAct) {
                if(k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame)ChooseSchoolPayment(false);
                else if(k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame)ChooseSchoolPayment(true);
            }
            if(acceptDoorKey && stage==0 && !view.IsReceiptOpen && k.fKey.wasPressedThisFrame) {OpenInteraction();return;}
            if((stage==1 || IsSchoolDelivery && stage==2) && !view.IsReceiptOpen && CanAct) {
                view.SetMenuKeyboardState(k.digit1Key.isPressed||k.numpad1Key.isPressed?1:k.digit2Key.isPressed||k.numpad2Key.isPressed?2:k.digit3Key.isPressed||k.numpad3Key.isPressed?3:0);
                if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame)ActivateInteractionSlot(1);
                else if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame)ActivateInteractionSlot(2);
                else if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame)ActivateInteractionSlot(3);
            }
        }
        /// <summary>현관 F/화면 버튼 진입. 범위 내 오른쪽 집도 항상 메뉴를 열고 실제 집 주문을 자동 선택한다.
        /// 좌우 순서는 자유이며 완료 상태만 기존 말풍선에 표시한다. 배달 없는 집은 별도 안내를 띄우지 않는다. 호출 이력·봉투·정산은 변경하지 않는다.</summary>
        public void OpenInteraction()
        {
            if(stage==0)targetRoom=101+Enumerable.Range(0,5).OrderBy(i=>Mathf.Abs(player.position.x-doors[i].position.x)).First();
            if(!CanStartInteraction)return;
            int matching=System.Array.FindIndex(run.Batch.OrderIds,id=>run.Batch.Delivery.ReadOrder(id).destinationId==TargetAddress);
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
                schoolPlan=DeliveryAction.None;selectedBag=null;method=DeliveryAction.Door;stage=2;menuFrame=Time.frameCount;
                paymentChosen=cashChosen=false;changeGiven=0;
                view.ShowBags(run.Batch.Delivery,Order,schoolPlan);
                view.message.text=Order.destinationId==targetRoom.ToString()?"주문을 읽고 배달 방법을 고르세요.":
                    $"주문 1-{int.Parse(Order.destinationId)%100} / 현재 1-{targetRoom%100} · 100% 감액";
            } else view.ShowInteractionMenu(DeliveryCustomerState.Inside);
            if(firstPerson!=null && !IsSchoolDelivery){firstPerson.SelectStage1Customer(ResidentIndex);firstPerson.SelectStage3House(targetRoom-101);firstPerson.Open(false);}
            string hint=matching>=0 && run.Batch.Delivery.IsCompleted(Order.orderId)?"이 집의 배달은 이미 완료했어요.":"";
            view.SetMessage(hint);if(firstPerson!=null)firstPerson.ShowStage3InteractionHint(hint);
            GameAudio.Play(SoundCue.MenuOpen);

        }
        /// <summary>마우스/숫자키 공통. 고객 등장 후 2/3과 같은 프레임 중복 요청은 거부한다.</summary>
        public bool ActivateInteractionSlot(int slot)
        {
            if(IsSchoolDelivery && stage==2)return SelectSchoolMethod(slot);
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
                    stage=0;view.Hide();
                    run.Batch.Outside[targetRoom-101]=true;
                    if(OrderCustomerIndex>=0) {emerging=true;emergenceRoutine=StartCoroutine(Emerge(OrderCustomerIndex));}
                }
            } else return false;
            menuFrame=Time.frameCount;return true;
        }
        /// <summary>학교 방법 버튼/1~3 입력 담당. 1/2는 놓기 계획만 선택한다. 3은 실제 노크 후 학생을 부른다.
        /// 닫힘/정지/직접 전달 중/잘못된 입력이면 false. 실제 노크 이력은 취소해도 남고 봉투는 최종 확정에만 소비한다.</summary>
        public bool SelectSchoolMethod(int slot) {
            if(!IsSchoolDelivery || SchoolHandDelivery || stage!=2 || !CanDeliver || menuFrame==Time.frameCount || slot<1 || slot>3)return false;
            if(slot==3) {
                if(firstPerson==null || !run.Batch.Call(run.SelectedOrder,targetRoom,DeliveryAction.Knock))return false;
                method=DeliveryAction.Hand;schoolPlan=DeliveryAction.Knock|DeliveryAction.Hand;selectedBag=null;
                firstPerson.SelectStage1Customer(CustomerIndex);firstPerson.Open(false);
                emerging=true;view.Hide();menuFrame=Time.frameCount;
                emergenceRoutine=StartCoroutine(EmergeFirstPerson(DeliveryAction.Knock));return true;
            }
            schoolPlan=DeliveryAction.Door|(slot==1?DeliveryAction.Knock:DeliveryAction.None);
            view.ShowActions(schoolPlan);menuFrame=Time.frameCount;return true;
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
            if(IsSchoolDelivery) {
                stage=3;EnsurePaymentView();paymentView.ShowChoice();
            } else view.ShowInteractionMenu(CustomerState);
        }
        void EnsurePaymentView() {
            if(paymentView!=null)return;
            var go=new GameObject("SchoolPayment",typeof(RectTransform),typeof(SchoolPaymentView));
            go.transform.SetParent(view.transform,false);paymentView=go.GetComponent<SchoolPaymentView>();paymentView.Bind(this);
        }
        /// <summary>학생 응대 1/2 버튼: 선결제/현금 방식을 주문과 대조한다. 잘못 선택하면 안내만 하고 봉투/돈은 바꾸지 않는다.</summary>
        public bool ChooseSchoolPayment(bool cash) {
            if(!IsSchoolDelivery || stage!=3 || !CanDeliver || emerging)return false;
            if((Order.payment==DeliveryPayment.Cash)!=cash) {
                paymentView.ShowMessage(cash?"이미 결제한 주문이에요. 바로 건네주세요.":"현금 주문이에요. 현금 결제를 선택해 주세요.");return false;
            }
            paymentChosen=true;cashChosen=cash;changeGiven=0;paymentView.Hide();stage=1;OpenBag();return true;
        }
        /// <summary>현금 버튼 담당: 천원/오천원/만원 또는 0(초기화)만 수락. 합계는 0~50,000원이며 정산 전까지 표시만 바꾼다.</summary>
        public bool AddSchoolChange(int amount) {
            if(!CanEditSchoolCash || (amount!=0 && amount!=1000 && amount!=5000 && amount!=10000) || changeGiven+amount>50000)return false;
            changeGiven=amount==0?0:changeGiven+amount;paymentView.UpdateCash(changeGiven);return true;
        }
        /// <summary>문 앞은 집 안 상태, 직접 전달은 나온 고객 상태에서만 선택. 거부 시 봉투/주문 변경 없음.</summary>
        public void ChooseDelivery(DeliveryAction value)
        {
            if(!CanAct || stage!=1 || view.IsReceiptOpen || !InRange || emerging ||
                (value==DeliveryAction.Door?CustomerState!=DeliveryCustomerState.Inside:value!=DeliveryAction.Hand||CustomerState!=DeliveryCustomerState.Available))return;
            method=value;OpenBag();
        }
        public void OpenBag()
        {
            if(!CanDeliver || view.IsReceiptOpen || (stage!=1&&stage!=2&&stage!=4))return;
            if(paymentView!=null)paymentView.Hide();
            if(IsSchoolDelivery)selectedBag=null;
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
            if(stage!=2 || !CanDeliver || view.IsReceiptOpen || run.Batch.Delivery.ReadBag(id)==null)return;
            selectedBag=id;selectedRevision=run.Batch.Delivery.Revision;view.Highlight(id);
        }
        public void OpenConfirmation()
        {
            if(IsSchoolDelivery){
                if(stage!=2 || !CanDeliver || selectedBag==null || schoolPlan==DeliveryAction.None)return;
                if(SchoolCashSelected) {stage=4;view.Hide();EnsurePaymentView();paymentView.ShowCash(Order,changeGiven);}
                else Confirm();return;
            }
            if(stage!=2 || !CanDeliver || view.IsReceiptOpen || selectedBag==null)return;
            var bag=run.Batch.Delivery.ReadBag(selectedBag);if(bag==null)return;
            stage=4;view.ShowConfirmation(bag,IsSchoolDelivery?run.Batch.Calls(run.SelectedOrder)|method:run.Batch.CallsAt(targetRoom)|method);
            view.confirmationDestination.text=$"주문 {run.DestinationLabel(Order.destinationId)} / 현재 {run.DestinationLabel(TargetAddress)}";
            if(Order.destinationId!=TargetAddress)view.confirmationDestination.text+="\n주소 불일치 · 100% 감액";
        }
        /// <summary>최종 전달 확정. 오배달도 감액 후 완료하고 봉투 하나만 소비. 종료/재선택/중복/이전 시도는 무소비.</summary>
        public void Confirm()
        {
            if((IsSchoolDelivery?(SchoolCashSelected?stage!=4:stage!=2) || schoolPlan==DeliveryAction.None:stage!=4) || !CanDeliver || view.IsReceiptOpen || selectedBag==null)return;
            if(SchoolHandDelivery && !paymentChosen)return;
            int token=run.AttemptToken;
            string extra=Order.destinationId!=TargetAddress?$"{Destination(Order.destinationId)} 주문을 {Destination(TargetAddress)}에 전달했습니다. 100% 감액됩니다.":null;
            var actions=IsSchoolDelivery?schoolPlan|run.Batch.Calls(run.SelectedOrder):run.Batch.CallsAt(targetRoom)|method;
            if(!run.Batch.Delivery.TryDeliverAccepted(Order.orderId,selectedBag,actions,
                selectedRevision,true,r=>run.Settle(r,targetRoom,token),extra,out var result,out var rejection,SchoolCashSelected?(int?)changeGiven:null)) {
                if(paymentView!=null && paymentView.IsOpen)paymentView.ShowMessage(rejection);else view.SetMessage(rejection);return;}
            lastResult=result;stage=5;finishedReaction=false;
            if(paymentView!=null)paymentView.Hide();
            if(SchoolHandDelivery) {
                presentationToken=token;finishingSchoolDelivery=Flow.Instance.SetStage2DeliveryPresentation(this,token,true);
            }
            if(IsSchoolDelivery && !SchoolHandDelivery && (schoolPlan&DeliveryAction.Knock)!=0)GameAudio.Play(SoundCue.Knock);
            if(method==DeliveryAction.Door && doorBags!=null)run.Batch.LeftBags[targetRoom-101]=true;
            if(firstPerson!=null && (!IsSchoolDelivery || SchoolHandDelivery))view.Hide();else view.BeginHandoff(result);
            presentationRoutine=StartCoroutine(Present(result));run.NotifyChanged();Flow.Instance.PublishStage1Settlement();
        }
        IEnumerator Present(DeliveryResult result)
        {
            string response=Resident!=null?ResidentReply(result.Success):firstPerson!=null && firstPerson.stage3Art!=null?"":GameAudio.ReactionLine(result.Success);
            bool npcPresentation=firstPerson!=null && (!IsSchoolDelivery || (result.Actions&DeliveryAction.Hand)!=0);
            if(npcPresentation) {
                yield return firstPerson.Deliver(result,response,CurrentCustomerVoice);
                if(run.Ended)yield break;
                firstPerson.Close();
                run.Batch.Outside[targetRoom-101]=false;
                ReleaseSchoolPresentation();
                if(Flow.Instance.IsEndingPending) {finishedReaction=true;presentationRoutine=null;yield break;}
            } else {
                if(IsSchoolDelivery && (result.Actions&DeliveryAction.Knock)!=0)yield return new WaitForSeconds(.4f);
                yield return view.AnimateHandoff(TargetDoor);
            }
            if(run.Ended)yield break;
            float audioSeconds=npcPresentation?0:GameAudio.PlayDelivery(result,result.Success,IsSchoolDelivery?NpcVoice.None:CurrentCustomerVoice,this);
            view.customerPortrait.sprite=CustomerIndex>=0?customers[CustomerIndex].sprite:null;
            view.ShowReaction(result,response,CustomerState!=DeliveryCustomerState.Available);
            view.ShowCustomerResponse(Resident!=null?"":response);
            if(IsSchoolDelivery)view.speech.gameObject.SetActive(false);
            if(firstPerson==null)yield return new WaitForSeconds(Mathf.Max(1.2f,audioSeconds));
            if(run.Ended)yield break;
            finishedReaction=true;view.AllowResultAcknowledge();
            view.primary.onClick.RemoveAllListeners();view.primary.onClick.AddListener(AcknowledgeResult);
            view.primaryLabel.gameObject.SetActive(true);view.primaryLabel.text="확인 · 다음 배달";
            // 다른 동작이 인쇄된 버튼 대신 기존 빈 배경을 사용한다.
            view.primary.transition=Selectable.Transition.ColorTint;view.primary.image.sprite=plainButton;
            view.primary.image.overrideSprite=null;
            presentationRoutine=null;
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
            stage=0;lastResult=null;selectedBag=null;method=DeliveryAction.None;view.Hide();
            for(int i=0;i<run.Batch.OrderIds.Length;i++)if(run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[i]))run.Batch.Outside[run.Batch.Rooms[i]-101]=false;
            if(run.Batch.AllCompleted) {
                run.NextBatch();lastBatch=-1;
                foreach(var bag in doorBags)bag.enabled=false;
            }
            int next=System.Array.FindIndex(run.Batch.OrderIds,id=>!run.Batch.Delivery.IsCompleted(id));
            run.SelectedOrder=Mathf.Max(0,next);UpdateSelected();RefreshWorld();
        }
        public void ReturnToShop() {if(CanAct)run.Travel("Kitchen");}
        string Destination(string id) => IsSchoolDelivery?SchoolOrderWording.Destination(id):id+"호";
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
        }
        void LateUpdate()
        {
            if(run==null)return;
            if(run.Ended || Flow.Instance.IsEndingPending && !finishingSchoolDelivery) {AbortForEnd();return;}
            LayoutOrderContext();
            bool modal=!run.Ended && (SchoolInputBlocked || IsModalOpen);
            if(modal && run.hud.navigation!=null)run.hud.navigation.SetActive(false);
            // 자동 요청사항은 조회 표시다. NPC 전달·반응·결과 확인 중에는 영업 시간 진행.
            // 학교는 방법/봉투 선택·전달 확인 중에도 시계와 순찰이 흐른다. 플레이어 입력 잠금과 분리한다.
            // 기존 Stage1의 봉투 선택/전달 확인 시계 정지는 유지한다.
            bool holdClock=!IsSchoolDelivery && stage!=5 && view.window.activeSelf;
            Flow.Instance.SetBusinessClockSuspended(this,holdClock);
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
