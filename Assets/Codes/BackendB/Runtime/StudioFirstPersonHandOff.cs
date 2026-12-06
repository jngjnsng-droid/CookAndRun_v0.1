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
        RectTransform receipt, contents, bagRows;
        StudioGuestDoorway doorway;
        DeliveryArtAssets art;
        DeliveryAssetPack pack;
        float openingAge, handoffAge;
        bool doorReady, positive, showedReaction, doorClosing;
        static StudioFirstPersonHandOff delivering;
        static Color32 Charcoal => StudioBriefing.Charcoal;
        internal static Color32 Ivory => StudioBriefing.Ivory;
        internal static Color32 Gold => StudioBriefing.Gold;
        /// <summary>결과 화면 담당이 매 프레임 읽는다. 결승 봉투가 수락된 뒤 문이 닫힐 때까지 true다.</summary>
        public static bool ShowingHandoff => delivering != null && delivering.isActiveAndEnabled;
        Renderer[] playerRenderers;
        GameObject courierCostume;
        Text instruction, contentsTitle, contentsScrollHint;
        const int BagContentsHeight=296;
        ScrollRect bagContents;
        StudioPaymentView payment;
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
            overlay.GetComponent<Image>().color = new Color(.09f,.075f,.08f,1);
            overlay.run = run; overlay.token = run.AttemptToken; overlay.room = roomNumber;
            overlay.order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[index]);
            var scene = FindFirstObjectByType<Stage1DeliveryController>();
            overlay.Build(scene);
            var player = scene.player;
            if (player != null)
            {
                var costume = player.Find("Stage5 Costume");
                if (costume != null && costume.gameObject.activeSelf)
                {
                    overlay.courierCostume = costume.gameObject;
                    overlay.courierCostume.SetActive(false);
                }
                overlay.playerRenderers = player.GetComponentsInChildren<Renderer>()
                    .Where(sprite => !sprite.forceRenderingOff).ToArray();
                foreach (var renderer in overlay.playerRenderers) renderer.forceRenderingOff = true;
            }
            GameAudio.Play(SoundCue.DoorOpen);
            return overlay;
        }

        void Build(Stage1DeliveryController scene)
        {
            layout = Rect(transform, "Desk", Vector2.zero, new Vector2(1280,720));
            layout.gameObject.AddComponent<RectMask2D>();
            art = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            pack = scene.view.assetPack;
            doorway = new StudioGuestDoorway(layout,room,scene);
            receipt = Rect(layout,"Receipt",new Vector2(-416,232),new Vector2(424,228));
            DarkPanel(receipt);
            var title = Caption(receipt,"Destination","주문 요청사항 · " + run.DestinationLabel(order.destinationId),
                new Vector2(0,83),new Vector2(390,36),24);
            title.color=Gold; title.alignment=TextAnchor.MiddleLeft;
            var request = Caption(receipt,"Order",order.requestText,new Vector2(0,-18),new Vector2(388,148),20);
            request.alignment=TextAnchor.MiddleLeft;
            if (!order.awkwardKorean)
            {
                var foods=order.expected.foods;
                for(int i=0;i<foods.Count;i++)
                {
                    float x=-190+(i+.5f)*380/foods.Count;
                    DeliverySharedArtwork.Picture(receipt,"Food"+i,art.Food(foods[i].id),
                        new Vector2(x-13,45),new Vector2(39,36));
                    Caption(receipt,"Quantity"+i,"×"+foods[i].count,new Vector2(x+19,45),new Vector2(42,35),18);
                }
                request.rectTransform.anchoredPosition=new Vector2(0,-37);
                request.rectTransform.sizeDelta=new Vector2(388,124);
                request.fontSize=19;
            }

            bags = Rect(layout,"DeliveryBags",new Vector2(-448,-141),new Vector2(340,396));
            DarkPanel(bags);
            Caption(bags,"Heading","배달 가방",new Vector2(0,163),new Vector2(270,42),26).color=Gold;
            DeliverySharedArtwork.Picture(bags,"BagArt",pack.bag,new Vector2(0,12),new Vector2(300,245));
            var ids = run.Batch.Delivery.PackedBagIds;
            for (int i=0;i<ids.Length;i++)
            {
                var id=ids[i];
                float x=i<3?(i-1)*66:(i-3.5f)*102;
                var slot=Button(bags,"Bag"+(i+1),"",new Vector2(x,i<3?13:-45),new Vector2(63,57),()=>Select(id));
                slot.GetComponent<Image>().color=Color.clear;
                slot.transition=Selectable.Transition.None;
                DeliverySharedArtwork.Picture(slot.transform,"Envelope",pack.envelope,Vector2.zero,new Vector2(57,49));
                var number=Caption(slot.transform,"Number",(i+1).ToString(),new Vector2(15,-10),new Vector2(22,22),17);
                number.color=Color.white;
                number.gameObject.AddComponent<Outline>().effectColor=Color.black;
            }
            instruction=Caption(bags,"Instruction","",new Vector2(0,-115),new Vector2(320,38),18);
            Button(bags,"Close",DeliverySharedArtwork.BackToCorridor,new Vector2(0,-156),new Vector2(245,43),Close);

            contents=Rect(layout,"Contents",new Vector2(368,-51),new Vector2(342,538));
            DarkPanel(contents);
            contentsTitle=Caption(contents,"Title","봉투 내용",new Vector2(0,233),new Vector2(318,42),25);
            contentsTitle.color=Gold;
            var viewport=Rect(contents,"Scroll",new Vector2(0,55),new Vector2(308,BagContentsHeight));
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            bagContents=viewport.gameObject.AddComponent<ScrollRect>();
            bagContents.viewport=viewport;bagContents.horizontal=false;
            bagContents.movementType=ScrollRect.MovementType.Clamped;bagContents.scrollSensitivity=31;
            bagRows=Rect(viewport,"Items",Vector2.zero,new Vector2(303,BagContentsHeight));
            bagRows.anchorMin=bagRows.anchorMax=bagRows.pivot=new Vector2(.5f,1);
            bagContents.content=bagRows;
            contentsScrollHint=Caption(contents,"ScrollHint","↓  스크롤로 나머지 재료 보기",new Vector2(0,-112),new Vector2(304,28),15);
            contentsScrollHint.color=Gold;
            Button(contents,"Prepaid","선결제 전달",new Vector2(0,-161),new Vector2(300,48),()=>Choose(DeliveryPayment.Prepaid));
            Button(contents,"Cash","현금 받고 전달",new Vector2(0,-218),new Vector2(300,48),()=>Choose(DeliveryPayment.Cash));
            payment=Rect(layout,"Payment",Vector2.zero,Vector2.zero).gameObject.AddComponent<StudioPaymentView>();
            payment.Bind(Confirm,ShowBags,Close,Adjust,true,doorway.Opening,receipt);
            bags.gameObject.SetActive(false);contents.gameObject.SetActive(false);
            Fit();
        }

        bool CanEdit => IsOpen && !reacting && run != null && !run.Ended && token == run.AttemptToken &&
            GameFlowController.Instance != null && GameFlowController.Instance.CanAcceptActions;

        void ShowBags()
        {
            if (!CanEdit) return;
            payment.Hide(); bags.gameObject.SetActive(true); contents.gameObject.SetActive(false);
            selectedBag = null; change = 0;
            instruction.text = run.Batch.Delivery.BagCount == 0 ? "배달할 봉투가 없어요." : "전달할 봉투를 골라 주세요.";
        }

        void Select(string id)
        {
            if (!CanEdit || !bags.gameObject.activeSelf) return;
            var session = run.Batch.Delivery;
            var bag = session.ReadBag(id);
            if (bag == null) return;
            int number = System.Array.IndexOf(session.PackedBagIds, id) + 1;
            doorway.HideSpeech();
            selectedBag = id; selectedRevision = session.Revision;
            contents.gameObject.SetActive(true);
            string note = run.ReadBagNote(id);
            contentsTitle.text=DeliverySharedArtwork.BagHeading(number,note);
            foreach(Transform row in bagRows) { row.gameObject.SetActive(false); Destroy(row.gameObject); }
            float y=0;
            AddGroup("음식",bag.contents.foods,ref y,1);
            for(int i=0;i<bag.contents.burgers.Count;i++)
                AddGroup($"햄버거 {i+1} · 구성 재료",bag.contents.burgers[i].ingredients,ref y,2);
            bool scrollable=-y>BagContentsHeight;
            bagRows.sizeDelta=new Vector2(303,Mathf.Max(-y,BagContentsHeight));
            bagContents.vertical=scrollable;
            contentsScrollHint.gameObject.SetActive(scrollable);
            bagContents.StopMovement();bagContents.verticalNormalizedPosition=1;
            instruction.text = $"봉투 {number} 선택";
            GameAudio.Play(SoundCue.BagOpen);
        }

        void AddGroup(string heading,System.Collections.Generic.List<Amount> items,ref float y,int columns)
        {
            var header=Caption(bagRows,"Group",heading,Vector2.zero,new Vector2(294,32),19);
            RowPosition(header.rectTransform,0,y-16);header.alignment=TextAnchor.MiddleLeft;header.color=Gold;y-=38;
            for(int i=0;i<items.Count;i++)
            {
                float width=296f/columns;
                float x=(i%columns+.5f)*width-148;
                var entry=items[i];
                var item=Rect(bagRows,"Item",Vector2.zero,new Vector2(width,37));
                RowPosition(item,x,y-21);
                DeliverySharedArtwork.Picture(item,"Icon",art.Food(entry.id),new Vector2(18-width*.5f,0),new Vector2(31,31));
                var text=Caption(item,"Count",DeliveryItemList.DisplayName(entry.id,entry.label)+" ×"+entry.count,new Vector2(19,0),new Vector2(width-38,35),18);
                text.alignment=TextAnchor.MiddleLeft;
                if(i%columns==columns-1 || i==items.Count-1)y-=37;
            }
            y-=9;
        }
        static void RowPosition(RectTransform r,float x,float y)
        {
            r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(x,y);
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
            change = 0; paymentFrame = Time.frameCount; bags.gameObject.SetActive(false); contents.gameObject.SetActive(false);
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
            reacting = true; delivering = this; positive = result.Success; payment.Hide();
            doorway.Handoff(0);
            GameAudio.Play(SoundCue.Handoff);
            accepted = result;
            run.NotifyChanged();
            GameFlowController.Instance.PublishStage1Settlement();
        }

        DeliveryResult accepted;
        RectTransform summary;
        void ShowSummary()
        {
            receipt.gameObject.SetActive(false);
            summary=Rect(layout,"DeliveryResult",new Vector2(0,-20),new Vector2(364,286));
            DarkPanel(summary);
            Caption(summary,"Title","배달 결과",new Vector2(0,100),new Vector2(320,45),28).color=Gold;
            Caption(summary,"Room",run.DestinationLabel(order.destinationId),new Vector2(0,54),new Vector2(320,35),21);
            Caption(summary,"Result","음식 · 배달 조건 일치",new Vector2(0,10),new Vector2(320,40),22);
            Caption(summary,"Count",$"정확한 배달   {room} / 3",new Vector2(0,-36),new Vector2(320,36),20);
            Button(summary,"Next","확인 · 다음 배달",new Vector2(0,-94),new Vector2(288,46),Close);
        }
        void Update()
        {
            if (run == null || run.AttemptToken != token) { Close(); return; }
            var flow=GameFlowController.Instance;
            if (flow==null || flow.IsSwitchingScene) { Close(); return; }
            if (summary != null)
            {
                if(run.Ended || flow.Session.State==SessionState.Result) Close();
                else if(flow.CanAcceptActions && Keyboard.current?.fKey.wasPressedThisFrame==true) Close();
                return;
            }
            if (flow.IsSystemMenuOpen || flow.Session.IsPaused) return;
            float dt=Time.unscaledDeltaTime;
            if (reacting)
            {
                handoffAge+=dt;
                float handoffDuration = room == 2 ? 2.15f : 1.5f;
                if(handoffAge<handoffDuration){ doorway.Handoff(handoffAge/handoffDuration); return; }
                if(!showedReaction)
                {
                    showedReaction=true; doorway.React(accepted);
                    reactionRemaining=Mathf.Max(2.25f,GameAudio.PlayDelivery(accepted,positive,NpcVoice.Male,this));
                }
                reactionRemaining-=dt;
                if(reactionRemaining<=0)
                {
                    if(!doorClosing){doorClosing=true;GameAudio.Play(SoundCue.DoorClose);}
                    doorway.Shut(Mathf.Clamp01(-reactionRemaining/.48f));
                    if(reactionRemaining<=-.48f)
                    {
                        if(run.Ended || flow.Session.State==SessionState.Result) Close();
                        else ShowSummary();
                    }
                }
                return;
            }
            if(run.Ended){ Close(); return; }
            if(!doorReady)
            {
                if(!CanEdit)return;
                openingAge+=dt;
                doorway.Swing(Mathf.Clamp01((openingAge-.18f)/.60f));
                if(openingAge>=.78f){doorReady=true;ShowBags();doorway.Greet();GameAudio.Play(SoundCue.BagOpen);}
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
        }
        void Close() { gameObject.SetActive(false); Destroy(gameObject); }
        void OnDisable()
        {
            if(delivering==this) delivering=null;
            GameAudio.StopVoice(this);
            if (courierCostume != null) courierCostume.SetActive(true);
            if (playerRenderers == null) return;
            foreach (var renderer in playerRenderers)
                if (renderer != null) renderer.forceRenderingOff = false;
            playerRenderers = null;
        }

        void OnDestroy() => doorway?.Dispose();

        internal static RectTransform Rect(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false); DeliverySharedArtwork.Place(rect,position,size); return rect;
        }
        internal static Text Caption(Transform parent,string name,string value,Vector2 position,Vector2 size,int font)
        {
            var label=DeliverySharedArtwork.Label(parent,name,value,position,size,font);
            label.color=Ivory;label.alignment=TextAnchor.MiddleCenter;
            return label;
        }
        internal static void DarkPanel(RectTransform panel)
        {
            var image=panel.GetComponent<Image>();
            if(image!=null) image.enabled=false;
            var frame=Rect(panel,"StudioFrame",Vector2.zero,panel.sizeDelta);
            frame.SetAsFirstSibling();
            frame.gameObject.AddComponent<DeliveryPixelButton>().color=Charcoal;
        }
        internal static void DarkButton(Button button)
        {
            var image=button.GetComponent<Image>();
            image.color=new Color(.30f,.23f,.23f);
            button.transition=Selectable.Transition.ColorTint;
            var colors=button.colors; colors.highlightedColor=new Color(1,.91f,.70f);
            colors.pressedColor=new Color(.76f,.65f,.56f);button.colors=colors;
            var label=button.GetComponentInChildren<Text>(true);
            label.color=Ivory;
        }
        static Button Button(Transform parent,string name,string caption,Vector2 position,Vector2 size,System.Action action)
        {
            var button=DeliveryReadableStyle.CreateButton(parent,name,caption);
            DeliverySharedArtwork.Place((RectTransform)button.transform,position,size);
            DeliverySharedArtwork.Button(button);DarkButton(button);
            button.onClick.AddListener(()=>action());
            return button;
        }
    }
}
