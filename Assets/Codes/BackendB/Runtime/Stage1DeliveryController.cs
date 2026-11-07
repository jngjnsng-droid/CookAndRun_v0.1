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
        /// <summary>실제 현관의 NPC 음성(읽기 전용). 선택 영수증과 무관하며 NPC가 없거나 연결이 누락되면 None이다.</summary>
        public NpcVoice CurrentCustomerVoice => run != null && run.Batch != null && CustomerIndex >= 0 && customerVoices != null && CustomerIndex < customerVoices.Length ? customerVoices[CustomerIndex] : NpcVoice.None;
        public TutorialDeliveryView view;
        public Button[] receiptEntries;
        public Text[] receiptLabels;
        // 기존 씬 참조 호환용. 목적지 안내 줄은 숨기고 호수는 영수증에서만 확인한다.
        public Text selectedReceiptLabel;
        public Sprite plainButton;
        [Min(.1f)] public float interactionRadius=1.15f;
        [Tooltip("문 기준 F 안내/메뉴 진입 반경(월드 단위). NPC 직접 전달의 interactionRadius와 별도이며 안내와 F가 같은 값을 사용한다.")]
        [Min(.1f)] public float doorInteractionRadius=.75f;
        Stage1Run run;
        TutorialDeliveryData presentation;
        DeliveryResult lastResult;
        int targetRoom=101,stage,selectedRevision,lastBatch=-1,menuFrame=-1;
        string selectedBag;
        DeliveryAction method;
        bool emerging,locked,oldMovement,finishedReaction;
        Coroutine presentationRoutine;
        Transform TargetDoor => doors[targetRoom-101];
        DeliveryOrder Order => run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]);
        int CustomerIndex => System.Array.IndexOf(run.Batch.Rooms,targetRoom);
        /// <summary>현재 현관의 고객이 나온 뒤에는 NPC를 거리 판정/안내의 기준으로 사용한다.</summary>
        public Transform InteractionTarget => run!=null && CustomerIndex>=0 && run.Batch.Outside[targetRoom-101]?Customer:TargetDoor;
        float CurrentRadius => InteractionTarget==TargetDoor?doorInteractionRadius:interactionRadius;
        bool InRange => player!=null && InteractionTarget!=null && Vector2.Distance(player.position,InteractionTarget.position)<=CurrentRadius;
        public string SettlementSummary {
            get {
                var settlement=Flow.Instance?.Session.SettledOrders.FirstOrDefault(s=>s.Outcome.OrderId==lastResult?.OrderId);
                if(settlement==null)return "정산 내역을 확인 중입니다.";
                string loss=settlement.Outcome.ChangeLoss>0?$"\n거스름돈 손실 -{settlement.Outcome.ChangeLoss:N0}원":"";
                return $"기본 보상 {settlement.Outcome.BaseReward:N0}원\n감액 {settlement.AppliedPenaltyPercent}% (-{settlement.DiscountAmount:N0}원){loss}\n정산 금액 {settlement.NetReward:+#,0;-#,0;0}원";
            }
        }
        void FindNearestTarget()
        {
            if(emerging)return;
            targetRoom=101+Enumerable.Range(0,doors.Length).OrderBy(i=> {
                int customer=System.Array.IndexOf(run.Batch.Rooms,101+i);
                Transform point=customer>=0 && run.Batch.Outside[i]?customers[customer].transform:doors[i];
                return Vector2.Distance(player.position,point.position);
            }).First();
        }
        /// <summary>HUD가 읽는 모달 표시 상태. 버튼 겹침을 막는 표시 정보이며 판정에는 사용하지 않는다.</summary>
        public bool IsModalOpen => view.IsReceiptOpen || view.window.activeSelf || stage==5;
        bool CanAct => isActiveAndEnabled && run!=null && !run.Ended && Flow.Instance.CanAcceptActions;
        /// <summary>프론트/B 읽기: 가까운 문에서 F 안내와 메뉴 진입이 공유하는 조건. NPC가 안에 있어도 동작하며
        /// 다른 창·일시정지·로딩·등장·결과 중은 false다. 반경은 Inspector의 doorInteractionRadius(월드 단위)다.</summary>
        // 완료한 고객에게는 새 전달 메뉴를 열지 않는다. 다른 미완료 현관의 선택지는 모두 유지한다.
        bool DestinationCompleted => run!=null && CustomerIndex>=0 && run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[CustomerIndex]);
        public bool CanStartInteraction => stage==0 && CanAct && !view.IsReceiptOpen && !view.window.activeSelf && !emerging &&
            !run.hud.ordersPanel.activeSelf && !DestinationCompleted && InRange;
        bool CanDeliver => CanAct && !DestinationCompleted && InRange && !emerging && (method==DeliveryAction.Door?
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
                return $"기본 보상 {settlement.Outcome.BaseReward:N0}원\n감액 {settlement.AppliedPenaltyPercent}% (-{settlement.DiscountAmount:N0}원){loss}\n정산 금액 {settlement.NetReward:+#,0;-#,0;0}원";
            }
        }
        public Transform Customer => CustomerIndex>=0?customers[CustomerIndex].transform:TargetDoor;
        public DeliveryCustomerState CustomerState => emerging?DeliveryCustomerState.Emerging:
            run.Batch.Outside[targetRoom-101]?DeliveryCustomerState.Available:DeliveryCustomerState.Inside;
        public DeliveryResult LastResult => lastResult;
        public int RemainingBags => run.Batch.Delivery.BagCount;
        public int PendingOrderCount => run.Batch.OrderIds.Count(id=>!run.Batch.Delivery.IsCompleted(id));
        public bool ReactionFinished => finishedReaction;
        void Start()
        {
            run=Stage1Run.Instance;run.EnsureStarted();
            presentation=Instantiate(run.recipeSource);presentation.usePracticeBags=false;
            UpdateSelected();view.Bind(this);view.Hide();
            for(int i=0;i<3;i++) {
                int index=i;receiptEntries[i].onClick.RemoveAllListeners();
                receiptEntries[i].onClick.AddListener(()=>SelectReceipt(index));
            }
            if(run.ReturnPositionX.HasValue)player.position=new Vector3(run.ReturnPositionX.Value,player.position.y,player.position.z);
            // 월드에 놓는 봉투만 확대한다. UI 슬롯/원본 스프라이트의 크기는 바꾸지 않는다.
            foreach(var bag in doorBags) {
                if(bag==null || bag.sprite==null)continue;
                float floor=-1.2f; // 기존 Floor 콜라이더 윗면과 고객 발 기준
                // food_bag_at_door_v1은 1246×1262 중 투명 여백을 제외한 너비가 676px,
                // 아래 여백이 259px이다. 원본/UI는 그대로 두고 보이는 봉투만 바닥에 맞춘다.
                float scale=.65f/(676f/bag.sprite.pixelsPerUnit);
                bag.transform.localScale=new Vector3(scale,scale,1);
                float visibleBottom=(259f-bag.sprite.pivot.y)/bag.sprite.pixelsPerUnit*scale;
                var position=bag.transform.position;position.y=floor-visibleBottom;bag.transform.position=position;
            }
            RefreshWorld();
        }
        void UpdateSelected()
        {
            presentation.order=Order;presentation.destinationDisplayName=Order.destinationId+"호";
            presentation.customerDisplayName=new[]{"할머니","회사원","주민"}[run.SelectedOrder];
            if(selectedReceiptLabel!=null) {
                selectedReceiptLabel.text="";selectedReceiptLabel.gameObject.SetActive(false);
            }
            var background=view.transform.Find("선택 주문 배경");
            if(background!=null)background.gameObject.SetActive(false);
        }
        /// <summary>영수증 목록에서 전달할 주문 선택. 실제로 서 있는 호수는 바꾸지 않으며 오배달도 판정한다.</summary>
        public void SelectReceipt(int index)
        {
            if(!CanAct || !view.IsReceiptOpen || index<0 || index>=3 || stage==5)return;
            stage=0;selectedBag=null;method=DeliveryAction.None;view.Hide();
            run.SelectedOrder=index;UpdateSelected();OpenTravelReceipt();
            view.ShowReceiptDetail(Order,Order.destinationId+"호 · 현재 선택 주문");
        }
        /// <summary>상단 영수증 버튼. 세 주문의 실제 상세와 완료 여부를 표시한다. 조회 중에도 영업 시간은 흐른다.</summary>
        public void OpenTravelReceipt()
        {
            if(!CanAct || stage==5)return;
            view.OpenReceiptList(Order,run.Batch.Delivery.IsCompleted(Order.orderId));
            for(int i=0;i<3;i++) {
                var o=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
                receiptEntries[i].gameObject.SetActive(true);
                receiptLabels[i].text=$"{o.destinationId}호 · {(run.Batch.Delivery.IsCompleted(o.orderId)?"완료":"선택하여 확인")}";
            }
            view.receiptCount.text=$"주문 3 · 미완료 {run.Batch.OrderIds.Count(id=>!run.Batch.Delivery.IsCompleted(id))}";
        }
        void RefreshWorld()
        {
            if(lastBatch!=run.Batch.BatchNumber) {
                lastBatch=run.Batch.BatchNumber;
                for(int i=0;i<3;i++)customers[i].transform.position=new Vector3(doors[run.Batch.Rooms[i]-101].position.x+.9f,customers[i].transform.position.y,0);
            }
            for(int i=0;i<3;i++)customers[i].enabled=run.Batch.Outside[run.Batch.Rooms[i]-101] && (!run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[i]) || stage==5 && i==CustomerIndex);
            for(int i=0;i<5;i++)doorBags[i].enabled=run.Batch.LeftBags[i];
        }
        void Update()
        {
            if(run==null)return;
            if(run.Ended) {AbortForEnd();return;}
            RefreshWorld();
            if(stage==0) {
                FindNearestTarget();
                view.SetPrompt(CanStartInteraction);
            } else view.SetPrompt(false);
            if(stage==1 && !InRange)Close();
            var k=Keyboard.current;if(k==null)return;
            if(k.escapeKey.wasPressedThisFrame && !CookAndRun.Progression.GameplayLoadingBridge.PauseShortcutConsumedThisFrame) {
                if(view.IsReceiptOpen) {Flow.Instance.ConsumePauseShortcut();GameAudio.Play(SoundCue.Cancel);view.CloseReceipts();}
                else if(stage!=0) {Flow.Instance.ConsumePauseShortcut();Close();}
                return;
            }
            if(stage==0 && !view.IsReceiptOpen && k.fKey.wasPressedThisFrame) {OpenInteraction();return;}
            if(stage==1 && !view.IsReceiptOpen && CanAct) {
                view.SetMenuKeyboardState(k.digit1Key.isPressed||k.numpad1Key.isPressed?1:k.digit2Key.isPressed||k.numpad2Key.isPressed?2:k.digit3Key.isPressed||k.numpad3Key.isPressed?3:0);
                if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame)ActivateInteractionSlot(1);
                else if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame)ActivateInteractionSlot(2);
                else if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame)ActivateInteractionSlot(3);
            }
        }
        /// <summary>현관 F/화면 버튼 진입. 현재 선택한 영수증과 실제 현관을 별도로 유지한다.</summary>
        public void OpenInteraction()
        {
            if(stage==0)FindNearestTarget();
            if(!CanStartInteraction)return;
            if(run.Batch.Delivery.IsCompleted(Order.orderId)) {
                int next=System.Array.FindIndex(run.Batch.OrderIds,id=>!run.Batch.Delivery.IsCompleted(id));
                if(next<0)return;run.SelectedOrder=next;UpdateSelected();
            }
            stage=1;view.ShowInteractionMenu(CustomerState);
        }
        /// <summary>마우스/숫자키 공통. 고객 등장 후 2/3과 같은 프레임 중복 요청은 거부한다.</summary>
        public bool ActivateInteractionSlot(int slot)
        {
            if(!CanAct || stage!=1 || view.IsReceiptOpen || !InRange || emerging || menuFrame==Time.frameCount || !view.actionArea.activeInHierarchy)return false;
            if(CustomerState==DeliveryCustomerState.Available) {if(slot!=1)return false;ChooseDelivery(DeliveryAction.Hand);}
            else if(slot==3)ChooseDelivery(DeliveryAction.Door);
            else if(slot==1||slot==2) {
                if(CustomerIndex>=0 && run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[CustomerIndex]))return false;
                if(!run.Batch.Call(run.SelectedOrder,targetRoom,slot==1?DeliveryAction.Knock:DeliveryAction.Bell))return false;
                stage=0;view.Hide();
                if(CustomerIndex>=0) {run.Batch.Outside[targetRoom-101]=true;emerging=true;StartCoroutine(Emerge(CustomerIndex));}
            } else return false;
            menuFrame=Time.frameCount;return true;
        }
        IEnumerator Emerge(int index)
        {
            var npc=customers[index];var destination=npc.transform.position;
            float t=0;
            while(t<.4f && !run.Ended) {
                t+=Time.deltaTime;npc.enabled=true;npc.transform.position=destination+Vector3.up*(1-Mathf.Clamp01(t/.4f))*.2f;yield return null;
            }
            npc.transform.position=destination;emerging=false;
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
            stage=2;view.ShowBags(run.Batch.Delivery,Order,run.Batch.Calls(run.SelectedOrder)|method);
        }
        /// <summary>가방 선택 콜백. 버전을 보관해 오래된 확인 요청을 거부한다.</summary>
        public void SelectBag(string id)
        {
            if(stage!=2 || !CanDeliver || view.IsReceiptOpen || run.Batch.Delivery.ReadBag(id)==null)return;
            selectedBag=id;selectedRevision=run.Batch.Delivery.Revision;view.Highlight(id);
        }
        public void OpenConfirmation()
        {
            if(stage!=2 || !CanDeliver || view.IsReceiptOpen || selectedBag==null)return;
            var bag=run.Batch.Delivery.ReadBag(selectedBag);if(bag==null)return;
            stage=4;view.ShowConfirmation(bag,run.Batch.Calls(run.SelectedOrder)|method);
            view.confirmationDestination.text=$"주문 {Order.destinationId}호 / 현재 {targetRoom}호";
        }
        /// <summary>최종 전달 확정. 오배달도 감액 후 완료하고 봉투 하나만 소비. 종료/재선택/중복/이전 시도는 무소비.</summary>
        public void Confirm()
        {
            if(stage!=4 || !CanDeliver || view.IsReceiptOpen)return;
            int token=run.AttemptToken;
            string extra=Order.destinationId!=targetRoom.ToString()?"배달 호수가 다릅니다. 100% 감액됩니다.":null;
            if(!run.Batch.Delivery.TryDeliverAccepted(Order.orderId,selectedBag,run.Batch.Calls(run.SelectedOrder)|method,
                selectedRevision,true,r=>run.Settle(r,targetRoom,token),extra,out var result,out var rejection)) {view.SetMessage(rejection);return;}
            lastResult=result;stage=5;finishedReaction=false;
            if(method==DeliveryAction.Door && doorBags!=null)run.Batch.LeftBags[targetRoom-101]=true;
            view.BeginHandoff(result);presentationRoutine=StartCoroutine(Present(result));run.NotifyChanged();Flow.Instance.PublishStage1Settlement();
        }
        IEnumerator Present(DeliveryResult result)
        {
            yield return view.AnimateHandoff(method==DeliveryAction.Hand?Customer:TargetDoor);
            if(run.Ended)yield break;
            string response=GameAudio.ReactionLine(result.Success);
            float audioSeconds=GameAudio.PlayDelivery(result,result.Success,CurrentCustomerVoice,this);
            view.customerPortrait.sprite=CustomerIndex>=0?customers[CustomerIndex].sprite:null;
            view.ShowReaction(result,response,CustomerState!=DeliveryCustomerState.Available);view.ShowCustomerResponse(response);
            yield return new WaitForSecondsRealtime(Mathf.Max(1.2f,audioSeconds));
            if(run.Ended)yield break;
            finishedReaction=true;view.AllowResultAcknowledge();
            view.primary.onClick.RemoveAllListeners();view.primary.onClick.AddListener(AcknowledgeResult);
            view.primaryLabel.gameObject.SetActive(true);view.primaryLabel.text="확인 · 다음 배달";
            // 다른 동작이 인쇄된 버튼 대신 기존 빈 배경을 사용한다.
            view.primary.transition=Selectable.Transition.ColorTint;view.primary.image.sprite=plainButton;
            view.primary.image.overrideSprite=null;
            presentationRoutine=null;
        }
        /// <summary>한 건의 결과 확인. 나머지 고객을 계속 배달하며, 세 주문 처리 후 새 묶음을 받는다.</summary>
        public void AcknowledgeResult()
        {
            if(!CanAct || stage!=5 || !finishedReaction)return;
            stage=0;lastResult=null;selectedBag=null;method=DeliveryAction.None;view.Hide();
            for(int i=0;i<3;i++)if(run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[i]))run.Batch.Outside[run.Batch.Rooms[i]-101]=false;
            if(run.Batch.AllCompleted) {
                run.NextBatch();lastBatch=-1;
                foreach(var bag in doorBags)bag.enabled=false;
            }
            int next=System.Array.FindIndex(run.Batch.OrderIds,id=>!run.Batch.Delivery.IsCompleted(id));
            run.SelectedOrder=Mathf.Max(0,next);UpdateSelected();RefreshWorld();
        }
        public void ReturnToShop() {if(CanAct)run.Travel("Kitchen");}
        /// <summary>ESC/닫기. 결과 처리 중에는 무시하고 실제 호출 기록은 보존한다.</summary>
        public void Close() {if(stage==5)return;if(stage!=0 || view.window.activeSelf || view.actionArea.activeSelf)GameAudio.Play(SoundCue.Cancel);stage=0;selectedBag=null;method=DeliveryAction.None;view.Hide();}
        void LateUpdate()
        {
            if(run==null)return;
            if(run.Ended) {AbortForEnd();return;}
            bool modal=!run.Ended && (view.IsReceiptOpen || view.window.activeSelf || stage==5 || run.hud.ordersPanel.activeSelf);
            if(modal && run.hud.navigation!=null)run.hud.navigation.SetActive(false);
            // 영수증/전체 주문과 NPC 전달·반응·결과 확인 중에는 영업 시간 진행.
            // stage 5의 이동 잠금은 유지하고, 가방 선택/전달 확인 창의 기존 정지만 보존한다.
            bool holdClock=stage!=5 && !view.IsReceiptOpen && !run.hud.ordersPanel.activeSelf && view.window.activeSelf;
            Flow.Instance.SetBusinessClockSuspended(this,holdClock);
            if(modal && !locked) {
                locked=true;oldMovement=playerMovement.enabled;playerMovement.enabled=false;
                playerBody.linearVelocity=Vector2.zero;playerAnimator.SetBool("isWalking",false);
            } else if(!modal && locked) {playerMovement.enabled=oldMovement;locked=false;}
        }
        void AbortForEnd()
        {
            if(presentationRoutine!=null) {StopCoroutine(presentationRoutine);presentationRoutine=null;}
            stage=0;view.Hide();view.SetReceiptButton(false);
            selectedReceiptLabel.gameObject.SetActive(false);
            var background=view.transform.Find("선택 주문 배경");if(background!=null)background.gameObject.SetActive(false);
            Flow.Instance.SetBusinessClockSuspended(this,false);
        }
        void OnDisable()
        {
            GameAudio.StopVoice(this);
            if(locked && playerMovement!=null)playerMovement.enabled=oldMovement;
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
            if(run!=null && player!=null && !run.Ended)run.ReturnPositionX=player.position.x;
        }
        void OnDestroy() {if(presentation!=null)Destroy(presentation);}
    }
}
