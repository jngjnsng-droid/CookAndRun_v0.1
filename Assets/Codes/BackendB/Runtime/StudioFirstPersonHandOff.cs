using System.Linq;
using CookAndRun.Audio;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>스튜디오 대기실에서 선택한 실제 봉투와 거스름돈을 B의 공용 배달 판정에 전달한다.</summary>
    public sealed class StudioFirstPersonHandOff : MonoBehaviour
    {
        Stage1Run run;
        int room, token, selectedRevision;
        string selectedBag;
        int change;
        DeliveryPayment chosenPayment;
        bool NeedsChange => chosenPayment == DeliveryPayment.Cash && order.payment == DeliveryPayment.Cash;
        DeliveryOrder order;
        RectTransform layout, bags;
        Image portrait;
        SpriteRenderer[] playerSprites;
        Text details, instruction;
        ScrollRect bagContents;
        SchoolPaymentView payment;
        StudioCast cast;
        bool reacting;
        float reactionRemaining;
        int paymentFrame;

        /// <summary>복도 담당이 이동 입력 전에 읽는다. 봉투 선택부터 반응 종료까지 true다.</summary>
        public bool IsOpen => isActiveAndEnabled;

        /// <summary>복도 F 입력 담당이 현재 문(1~3)과 화면 Canvas 루트를 전달한다. 해당 방의 방해를
        /// 끝냈을 때만 응대를 열며 중복·잘못된 방·종료된 회차는 null이다. 시계는 계속 진행한다.</summary>
        public static StudioFirstPersonHandOff Open(RectTransform canvasRoot, Stage1Run run, int roomNumber)
        {
            var flow = GameFlowController.Instance;
            var race = flow?.Session.StudioRace;
            if (canvasRoot == null || run == null || !run.IsStudio || run.Batch == null ||
                flow == null || !flow.CanAcceptActions || race == null || race.RoomNumber != roomNumber ||
                race.Phase != Stage5RacePhase.AwaitingDelivery ||
                canvasRoot.GetComponentInChildren<StudioFirstPersonHandOff>() != null)
                return null;
            int index = System.Array.IndexOf(run.Batch.Rooms, 100 + roomNumber);
            if (index < 0 || run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[index])) return null;

            var overlay = new GameObject("StudioGuest", typeof(RectTransform), typeof(Image),
                typeof(StudioFirstPersonHandOff)).GetComponent<StudioFirstPersonHandOff>();
            var bounds = (RectTransform)overlay.transform;
            bounds.SetParent(canvasRoot, false);
            bounds.anchorMin = Vector2.zero; bounds.anchorMax = Vector2.one;
            bounds.offsetMin = bounds.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(0.09f, 0.055f, 0.035f, .59f);
            overlay.run = run; overlay.token = run.AttemptToken; overlay.room = roomNumber;
            overlay.order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[index]);
            overlay.Build();
            var player = FindFirstObjectByType<Stage1DeliveryController>()?.player;
            if (player != null)
            {
                overlay.playerSprites = player.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sprite => !sprite.forceRenderingOff).ToArray();
                foreach (var sprite in overlay.playerSprites) sprite.forceRenderingOff = true;
            }
            GameAudio.Play(SoundCue.DoorOpen);
            return overlay;
        }

        void Build()
        {
            layout = Rect(transform, "Desk", Vector2.zero, new Vector2(1280, 720));
            cast = StudioCast.Load();
            // 세 원화가 같은 384px 캔버스를 쓴다. 더 크게 그려 둔 최홍만의 체격 차이와 발 위치를 그대로 보존한다.
            portrait = DeliverySharedArtwork.Picture(layout, "Guest", cast?.Guest(room, StudioGuestPose.Reach),
                Vector2.zero, new Vector2(720,720));
            Fit();
            bags = Rect(layout, "DeliveryBags", new Vector2(270,0), new Vector2(525,562));
            DeliverySharedArtwork.Panel(bags.gameObject);
            var title = DeliverySharedArtwork.Label(bags, "Destination", run.DestinationLabel(order.destinationId), new Vector2(0,242),new Vector2(470,46),28);
            title.alignment = TextAnchor.MiddleCenter;
            DeliverySharedArtwork.Label(bags,"Order",order.requestText,new Vector2(0,153),new Vector2(460,128),19);
            var ids = run.Batch.Delivery.PackedBagIds;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                Button(bags, "Bag" + (i + 1), "봉투 " + (i + 1), new Vector2((i - (ids.Length - 1) * .5f) * 89,57),
                    new Vector2(86,45), () => Select(id));
            }
            var viewport = Rect(bags,"BagDetails",new Vector2(0,-36),new Vector2(466,136));
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            bagContents = viewport.gameObject.AddComponent<ScrollRect>();
            bagContents.viewport = viewport; bagContents.horizontal = false;
            bagContents.movementType = ScrollRect.MovementType.Clamped;
            bagContents.scrollSensitivity = 28;
            details = DeliverySharedArtwork.Label(viewport,"Contents","",Vector2.zero,new Vector2(460,136),18);
            details.alignment = TextAnchor.UpperLeft;
            var detailsRect = details.rectTransform;
            detailsRect.anchorMin = detailsRect.anchorMax = detailsRect.pivot = new Vector2(.5f,1);
            bagContents.content = detailsRect;
            instruction = DeliverySharedArtwork.Label(bags,"Instruction","",new Vector2(0,-123),new Vector2(460,42),18);
            instruction.alignment = TextAnchor.MiddleCenter;
            Button(bags,"Prepaid","선결제 전달",new Vector2(-114,-176),new Vector2(216,48),()=>Choose(DeliveryPayment.Prepaid));
            Button(bags,"Cash","현금 받고 전달",new Vector2(114,-176),new Vector2(216,48),()=>Choose(DeliveryPayment.Cash));
            Button(bags,"Close","복도로",new Vector2(0,-234),new Vector2(178,42),Close);
            payment = Rect(layout, "Payment",Vector2.zero,Vector2.zero).gameObject.AddComponent<SchoolPaymentView>();
            payment.Bind(Confirm, ShowBags, Close, Adjust, true);
            ShowBags();
        }

        bool CanEdit => IsOpen && !reacting && run != null && !run.Ended && token == run.AttemptToken &&
            GameFlowController.Instance != null && GameFlowController.Instance.CanAcceptActions;

        void ShowBags()
        {
            if (!CanEdit) return;
            payment.Hide(); bags.gameObject.SetActive(true);
            selectedBag = null; change = 0; details.text = "";
            instruction.text = run.Batch.Delivery.BagCount == 0 ? "배달할 봉투가 없어요." : "전달할 봉투를 골라 주세요.";
        }

        void Select(string id)
        {
            if (!CanEdit || !bags.gameObject.activeSelf) return;
            var session = run.Batch.Delivery;
            var bag = session.ReadBag(id);
            if (bag == null) return;
            int number = System.Array.IndexOf(session.PackedBagIds, id) + 1;
            selectedBag = id; selectedRevision = session.Revision;
            string foods = string.Join(" · ", bag.contents.foods.Select(item => $"{item.label} ×{item.count}"));
            string burgers = string.Join("\n", bag.contents.burgers.Select((burger,index) =>
                $"버거 {index + 1}  " + string.Join(", ",burger.ingredients.Select(item => $"{item.label} ×{item.count}"))));
            details.text = $"봉투 {number}  ·  {foods}\n{burgers}";
            details.rectTransform.sizeDelta = new Vector2(460,Mathf.Max(136,details.preferredHeight + 4));
            bagContents.StopMovement(); bagContents.verticalNormalizedPosition = 1;
            instruction.text = "주문에 적힌 결제 방식을 선택하세요.";
            GameAudio.Play(SoundCue.BagOpen);
        }

        void Choose(DeliveryPayment choice)
        {
            if (!CanEdit || !bags.gameObject.activeSelf) return;
            if (selectedBag == null)
            {
                instruction.text = "먼저 봉투를 골라 주세요.";
                GameAudio.Play(SoundCue.Rejected);
                return;
            }
            chosenPayment = choice;
            change = 0; paymentFrame = Time.frameCount; bags.gameObject.SetActive(false);
            if (NeedsChange) payment.ShowCash(order, change);
            else if (choice == DeliveryPayment.Cash) payment.ShowUnpaidCashChoice();
            else payment.ShowChoice();
        }

        void Adjust(int amount)
        {
            if (!CanEdit || !payment.IsOpen || !NeedsChange || change + amount > 50000) return;
            change = amount == 0 ? 0 : change + amount;
            payment.UpdateCash(change);
        }

        void Confirm()
        {
            if (!CanEdit || !payment.IsOpen || selectedBag == null) return;
            var session = run.Batch.Delivery;
            int? tender = NeedsChange ? (int?)change : null;
            if (!session.TryDeliverAccepted(order.orderId, selectedBag, DeliveryAction.Hand, selectedRevision, true,
                judged => run.Settle(judged, 100 + room, token), null, out var result, out var rejection, tender, chosenPayment))
            {
                payment.ShowMessage(rejection);
                return;
            }
            reacting = true; payment.Hide();
            portrait.sprite = cast?.Guest(room,result.Success?StudioGuestPose.Happy:StudioGuestPose.Displeased);
            GameAudio.Play(SoundCue.Handoff);
            reactionRemaining = Mathf.Max(.75f, GameAudio.PlayDelivery(result,result.Success,NpcVoice.Male,this));
            run.NotifyChanged();
            GameFlowController.Instance.PublishStage1Settlement();
            if (run.Ended) Close();
        }

        void Update()
        {
            if (run == null || run.Ended || run.AttemptToken != token) { Close(); return; }
            if (reacting)
            {
                if (GameFlowController.Instance.CanAcceptActions) reactionRemaining -= Time.unscaledDeltaTime;
                if (reactionRemaining <= 0) Close();
                return;
            }
            if (!CanEdit) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                GameFlowController.Instance.ConsumePauseShortcut();
                Close();
            }
            else if (payment.IsOpen && !NeedsChange && Time.frameCount != paymentFrame &&
                     keyboard.fKey.wasPressedThisFrame) Confirm();
        }

        void LateUpdate() => Fit();
        void Fit()
        {
            var area = ((RectTransform)transform).rect;
            float scale = Mathf.Min(area.width / 1280f, area.height / 720f);
            if (scale <= 0) return;
            layout.localScale = Vector3.one * scale;
            // 공통 384px 원화의 아래쪽 투명 여백(4px)을 화면 밖으로 보낸다. 4:3에서도 상반신의 단면이 뜨지 않는다.
            float portraitHeight = portrait.rectTransform.sizeDelta.y;
            portrait.rectTransform.anchoredPosition = new Vector2(-306,
                portraitHeight * (.5f - 4f / 384f) - area.height * .5f / scale);
        }
        void Close() { gameObject.SetActive(false); Destroy(gameObject); }
        void OnDisable()
        {
            GameAudio.StopVoice(this);
            if (playerSprites == null) return;
            foreach (var sprite in playerSprites)
                if (sprite != null) sprite.forceRenderingOff = false;
            playerSprites = null;
        }

        static RectTransform Rect(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false); DeliverySharedArtwork.Place(rect,position,size); return rect;
        }
        static void Button(Transform parent,string name,string caption,Vector2 position,Vector2 size,System.Action action)
        {
            var button = DeliveryReadableStyle.CreateButton(parent,name,caption);
            DeliverySharedArtwork.Place((RectTransform)button.transform,position,size);
            DeliverySharedArtwork.Button(button);
            button.onClick.AddListener(()=>action());
        }
    }
}
