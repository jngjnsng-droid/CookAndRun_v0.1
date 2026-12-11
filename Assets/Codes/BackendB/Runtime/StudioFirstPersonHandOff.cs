using System.Linq;
using CookAndRun.Audio;
using CookAndRun.Progression;
using CookAndRun.Stage5;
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
        RectTransform presentation;
        Vector2 deliveryFraming;
        RectTransform receipt, contents, methods;
        DeliveryItemList contentsList;
        readonly System.Collections.Generic.Dictionary<string, Image> bagChecks = new System.Collections.Generic.Dictionary<string, Image>();
        StudioGuestDoorway doorway;
        DeliveryArtAssets art;
        DeliveryAssetPack pack;
        float openingAge, handoffAge;
        bool doorReady, offering, positive, showedReaction, doorClosing;
        static StudioFirstPersonHandOff delivering;
        static Color32 Charcoal => StudioBriefing.Charcoal;
        internal static Color32 Ivory => StudioBriefing.Ivory;
        internal static Color32 Gold => StudioBriefing.Gold;
        /// <summary>결과 화면 담당이 매 프레임 읽는다. 결승 봉투가 수락된 뒤 문이 닫힐 때까지 true다.</summary>
        public static bool ShowingHandoff => delivering != null && delivering.isActiveAndEnabled;
        Renderer[] playerRenderers;
        GameObject courierCostume;
        Text instruction, contentsTitle;
        Button nextDelivery;
        StudioPaymentView payment;
        readonly System.Collections.Generic.List<Material> methodTextMaterials = new System.Collections.Generic.List<Material>();
        bool reacting;
        float reactionRemaining;
        int paymentFrame;
        readonly DeliveryKeyboardFocus keyboardFocus = new DeliveryKeyboardFocus();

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
            deliveryFraming = room == 3 ? Vector2.zero : new Vector2(210,0);
            presentation = Rect(layout,"StudioScene",deliveryFraming,new Vector2(1280,720));
            doorway = new StudioGuestDoorway(presentation,room,scene);
            receipt = Rect(layout,"Receipt",new Vector2(-624,344),new Vector2(424,228));
            receipt.pivot = new Vector2(0,1);
            DarkPanel(receipt);
            receipt.gameObject.SetActive(room != 3);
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

            bags = Rect(layout,"DeliveryBags",Vector2.zero,DeliveryUiLayout.BagWindowSize);
            ApplyPanel(bags.gameObject.AddComponent<Image>(), pack.bagPanel);
            DeliverySharedArtwork.Picture(bags,"BagArt",pack.bag,new Vector2(0,10),new Vector2(340,293));
            var ids = run.Batch.Delivery.PackedBagIds;
            for (int i=0;i<ids.Length;i++)
            {
                var id=ids[i];
                var slot=Button(bags,"Bag"+(i+1),"",new Vector2(i<3?(i-1)*82:(i==3?-58:58),i<3?6:-70),new Vector2(64,70),()=>Select(id));
                slot.GetComponent<Image>().color=Color.clear;
                slot.transition=Selectable.Transition.None;
                slot.navigation = new Navigation { mode = Navigation.Mode.None };
                DeliverySharedArtwork.Picture(slot.transform,"Envelope",pack.envelope,Vector2.zero,new Vector2(58,64));
                DeliverySharedArtwork.Picture(slot.transform,"Selection",pack.selection,Vector2.zero,new Vector2(69,73),false);
                string note=run.ReadBagNote(id);
                var label=Caption(slot.transform,"Number",string.IsNullOrEmpty(note)?DeliverySharedArtwork.BagHeading(i+1,null):note.Replace("학년 ","-"),Vector2.zero,new Vector2(62,22),17);
                DeliverySharedArtwork.BagTag(label,new Vector2(0,-23),new Vector2(64,22),17);
                bagChecks[id]=DeliverySharedArtwork.Picture(slot.transform,"SelectedCheck",pack.check,new Vector2(27,25),new Vector2(22,22),false);
            }
            instruction=Caption(bags,"Instruction","",new Vector2(0,-128),new Vector2(300,30),17);
            // 원화의 가방 아래 안내 칸(원본 PNG 픽셀)에 맞춘다. 짧은 선택 문구와 긴 안내 모두 칸 안에서만 줄인다.
            DeliveryAssetLayout.Place(instruction.rectTransform,bags.GetComponent<Image>(),new Rect(160,1052,830,46));
            instruction.resizeTextForBestFit=true;
            instruction.resizeTextMinSize=10; instruction.resizeTextMaxSize=17;
            var review=Button(bags,"Review","전달 확인",new Vector2(0,-198),new Vector2(310,52),ShowMethods);
            pack.review.Apply(review); ApplyButtonPalette(review);
            var close=Button(bags,"Close","",new Vector2(150,154),new Vector2(30,30),Close);
            pack.close.Apply(close);

            // 다른 배달 씬에 저장된 내용 창과 실제 음식·햄버거 재료 표시기를 그대로 재사용한다.
            contents=Instantiate(scene.view.tooltip,layout,false).GetComponent<RectTransform>();
            contents.name="Contents";
            contentsTitle=ClonedComponent(scene.view.contentsTitle,scene.view.tooltip.transform,contents);
            contentsList=ClonedComponent(scene.view.contents,scene.view.tooltip.transform,contents);
            contentsList.art=art;
            ApplyPanel(contents.GetComponent<Image>(),pack.contentsPanel);
            contentsTitle.color=Ivory;

            methods=Rect(layout,"DeliveryMethods",new Vector2(-280,-80),new Vector2(360,240));
            DarkPanel(methods);
            Caption(methods,"Heading","전달 방식 선택",new Vector2(0,83),new Vector2(320,40),24).color=Gold;
            var prepaid=Button(methods,"Prepaid","선결제 전달",new Vector2(-86,8),new Vector2(164,65),()=>Choose(DeliveryPayment.Prepaid));
            pack.schoolPrepaid.Apply(prepaid); ApplyMethodButtonPalette(prepaid);
            var cash=Button(methods,"Cash","현금 받고 전달",new Vector2(86,8),new Vector2(164,65),()=>Choose(DeliveryPayment.Cash));
            pack.schoolCash.Apply(cash); ApplyMethodButtonPalette(cash);
            Button(methods,"Reselect",DeliverySharedArtwork.ReselectBag,new Vector2(0,-77),new Vector2(300,42),ShowBags);
            methods.gameObject.SetActive(false);
            payment=Rect(layout,"Payment",Vector2.zero,Vector2.zero).gameObject.AddComponent<StudioPaymentView>();
            payment.Bind(Confirm,ShowBags,Close,Adjust,true,doorway.Opening,receipt);
            bags.gameObject.SetActive(false);contents.gameObject.SetActive(false);
            Fit();
        }

        bool CanEdit => IsOpen && !offering && !reacting && run != null && !run.Ended && token == run.AttemptToken &&
            GameFlowController.Instance != null && GameFlowController.Instance.CanAcceptActions;

        void ShowBags()
        {
            if (!CanEdit) return;
            keyboardFocus.Clear();
            doorway.ResetChoiHandoff();
            if (room != 3) presentation.anchoredPosition = new Vector2(420, 0);
            payment.Hide(); methods.gameObject.SetActive(false); bags.gameObject.SetActive(true); contents.gameObject.SetActive(false);
            receipt.gameObject.SetActive(true);
            receipt.localScale = Vector3.one * 1.17f;
            var obstacles = new System.Collections.Generic.List<Rect>();
            doorway.ReserveBagPreviewSpace(obstacles, layout);
            DeliveryUiLayout.PlaceBagStack(bags, receipt, layout, obstacles);
            foreach (var check in bagChecks.Values)
            {
                check.gameObject.SetActive(false);
                check.transform.parent.Find("Selection").gameObject.SetActive(false);
            }
            selectedBag = null; change = 0;
            instruction.text = run.Batch.Delivery.BagCount == 0 ? "배달할 봉투가 없어요." : "전달할 봉투를 골라 주세요.";
            var first = run.Batch.Delivery.PackedBagIds.FirstOrDefault();
            if (first != null) Select(first, announce:false);
        }

        void Select(string id, bool announce = true)
        {
            if (!CanEdit || !bags.gameObject.activeSelf) return;
            var session = run.Batch.Delivery;
            var bag = session.ReadBag(id);
            if (bag == null) return;
            int number = System.Array.IndexOf(session.PackedBagIds, id) + 1;
            if (announce) doorway.HideSpeech();
            selectedBag = id; selectedRevision = session.Revision;
            contents.gameObject.SetActive(true);
            keyboardFocus.FollowSelection(bagChecks[id].GetComponentInParent<Button>());
            string note = run.ReadBagNote(id);
            contentsTitle.text=DeliverySharedArtwork.BagHeading(number,note);
            contentsList.Show(bag.contents);
            LayoutContents(refreshRows:true);
            // 공용 재료 스크롤의 밝은 바탕만 5번 톤으로 맞춘다. 음식·선택 체크의 원색은 유지한다.
            foreach(var image in contents.GetComponentsInChildren<Image>(true))
                if(image.sprite==null && image.color.a>.5f) image.color=Charcoal;
            foreach(var check in bagChecks)
            {
                check.Value.gameObject.SetActive(check.Key==id);
                check.Value.transform.parent.Find("Selection").gameObject.SetActive(check.Key==id);
            }
            instruction.text = $"봉투 {number} 선택";
            if (announce) GameAudio.Play(SoundCue.BagOpen);
        }

        static T ClonedComponent<T>(T original,Transform originalRoot,Transform cloneRoot) where T:Component
        {
            var names=new System.Collections.Generic.List<string>();
            for(var node=original.transform;node!=originalRoot;node=node.parent) names.Insert(0,node.name);
            return (names.Count==0?cloneRoot:cloneRoot.Find(string.Join("/",names))).GetComponent<T>();
        }

        void ShowMethods()
        {
            if(!CanEdit || !bags.gameObject.activeSelf)return;
            if(selectedBag==null){instruction.text="먼저 봉투를 골라 주세요.";GameAudio.Play(SoundCue.Rejected);return;}
            keyboardFocus.Clear();
            bags.gameObject.SetActive(false);contents.gameObject.SetActive(false);
            presentation.anchoredPosition = deliveryFraming;
            if (room == 2)
            {
                // 봉투를 건네는 동안은 선택만 보관한다. 실제 차감·정산은 결제 확정에서 한 번 수행한다.
                offering = true;
                handoffAge = 0;
                doorway.Handoff(0);
                GameAudio.Play(SoundCue.Handoff);
            }
            else methods.gameObject.SetActive(true);
        }

        void Choose(DeliveryPayment choice)
        {
            if (!CanEdit || !methods.gameObject.activeSelf) return;
            if (selectedBag == null)
            {
                instruction.text = "먼저 봉투를 골라 주세요.";
                GameAudio.Play(SoundCue.Rejected);
                return;
            }
            chosenPayment = choice;
            change = 0; paymentFrame = Time.frameCount; methods.gameObject.SetActive(false); bags.gameObject.SetActive(false); contents.gameObject.SetActive(false);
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
            if (room != 2)
            {
                doorway.Handoff(0);
                GameAudio.Play(SoundCue.Handoff);
            }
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
            nextDelivery = Button(summary,"Next","확인 · 다음 배달",new Vector2(0,-94),new Vector2(288,46),Close);
            DeliverySharedArtwork.ShowNextDeliveryShortcut(nextDelivery, nextDelivery.GetComponentInChildren<Text>());
        }
        void Update()
        {
            if (run == null || run.AttemptToken != token) { Close(); return; }
            var flow=GameFlowController.Instance;
            if (flow==null || flow.IsSwitchingScene) { Close(); return; }
            if (summary != null)
            {
                if(run.Ended || flow.Session.State==SessionState.Result) Close();
                else if (flow.CanAcceptActions && Keyboard.current is Keyboard resultKeyboard &&
                    (resultKeyboard.fKey.wasPressedThisFrame || resultKeyboard.spaceKey.wasPressedThisFrame))
                    nextDelivery.onClick.Invoke();
                return;
            }
            if (flow.IsSystemMenuOpen || flow.Session.IsPaused) return;
            float dt=Time.unscaledDeltaTime;
            doorway.TickGuest(dt);
            if (reacting)
            {
                handoffAge+=dt;
                if(room != 2 && handoffAge < 1.5f){ doorway.Handoff(handoffAge / 1.5f); return; }
                if(!showedReaction)
                {
                    showedReaction=true; doorway.React(accepted);
                    reactionRemaining=Mathf.Max(2.25f,GameAudio.PlayDelivery(accepted,positive,NpcVoice.Male,this));
                }
                reactionRemaining-=dt;
                if(reactionRemaining<=0) FinishVisit(-reactionRemaining);
                return;
            }
            if(run.Ended){ Close(); return; }
            if (offering)
            {
                if (!flow.CanAcceptActions) return;
                handoffAge += dt;
                float progress = Mathf.Clamp01(handoffAge / StudioGuestDoorway.ChoiHandoffDuration);
                doorway.Handoff(progress);
                if (progress >= 1)
                {
                    offering = false;
                    methods.gameObject.SetActive(true);
                }
                return;
            }
            if(!doorReady)
            {
                if(!CanEdit)return;
                openingAge+=dt;
                if (doorway.AdvanceOpening(openingAge))
                {
                    doorReady = true;
                    receipt.gameObject.SetActive(true);
                    ShowBags();
                    doorway.Greet();
                    GameAudio.Play(SoundCue.BagOpen);
                }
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
                     keyboard.fKey.wasPressedThisFrame && !keyboardFocus.HasFocusWithin(payment.transform)) Confirm();
            else
            {
                var current = payment.IsOpen ? payment.transform : methods.gameObject.activeSelf ? methods : bags;
                keyboardFocus.Read(current.GetComponentsInChildren<Button>(), current == bags ? IsBagButton : null);
            }
        }

        void FinishVisit(float elapsed)
        {
            float closeDuration = .48f, closedHold = 0;
            if (room == 2)
            {
                if (!doorClosing) doorway.StandWithParcel(elapsed);
                closeDuration = .64f;
                closedHold = .14f;
                float reachAge = elapsed - StudioGuestDoorway.ChoiStandDuration;
                if (reachAge < 0) return;
                const float reachDuration = .25f;
                elapsed = reachAge - reachDuration;
                doorway.PullWithFreeHand(Mathf.Clamp01(reachAge / reachDuration), Mathf.Clamp01(elapsed / closeDuration));
                if (elapsed < 0) return;
            }
            if (room == 3)
            {
                const float returnSeconds = 1.2f;
                doorway.HideSpeech();
                doorway.Retreat(elapsed / returnSeconds);
                if (elapsed < returnSeconds) return;
                elapsed -= returnSeconds;
            }
            if (!doorClosing) { doorClosing = true; GameAudio.Play(SoundCue.DoorClose); }
            doorway.Shut(Mathf.Clamp01(elapsed / closeDuration));
            if (elapsed < closeDuration + closedHold) return;
            if (run.Ended || GameFlowController.Instance.Session.State == SessionState.Result) Close();
            else ShowSummary();
        }

        bool IsBagButton(Button button) => button.transform.Find("SelectedCheck") != null;

        void LateUpdate()
        {
            Fit();
            if (contents.gameObject.activeSelf) LayoutContents();
        }

        void LayoutContents(bool refreshRows = false)
        {
            var obstacles = new System.Collections.Generic.List<Rect>();
            DeliveryUiLayout.Reserve(obstacles, receipt, layout);
            DeliveryUiLayout.Reserve(obstacles, Stage5RivalGauge.VisiblePanel, layout);
            doorway.ReserveBagPreviewSpace(obstacles, layout);
            var panel = contents.GetComponent<Image>();
            Vector2 previousSize = contents.rect.size;
            if (!DeliveryUiLayout.PlaceBagContents(panel, bags, layout, obstacles)) return;
            if (!refreshRows && (contents.rect.size - previousSize).sqrMagnitude < .01f) return;
            DeliveryAssetLayout.Place(contentsTitle.rectTransform,panel,new Rect(128,278,805,72));
            contentsList.LayoutPreviewArtwork(panel);
            foreach(var text in contents.GetComponentsInChildren<Text>(true)) text.color=Ivory;
        }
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

        void OnDestroy()
        {
            doorway?.Dispose();
            foreach(var material in methodTextMaterials) Destroy(material);
        }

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
        internal static void ApplyPanel(Image image,Sprite sprite)
        {
            image.enabled=true;image.sprite=sprite;image.overrideSprite=null;image.type=Image.Type.Simple;image.preserveAspect=true;image.color=Color.white;
            image.material=Resources.Load<Material>("Stage5/StudioDeliveryPanel");
        }
        static void ApplyButtonPalette(Button button)
        {
            button.image.material=Resources.Load<Material>("Stage5/StudioDeliveryPanel");
            foreach(Transform child in button.transform) child.gameObject.SetActive(false);
        }
        void ApplyMethodButtonPalette(Button button)
        {
            ApplyButtonPalette(button);
            // 원화에 포함된 글자·번호만 흰색으로 표시한다. 테두리와 오른쪽 전달 아이콘은 기존 금색을 유지한다.
            var material=new Material(button.image.material);
            material.SetFloat("_WhiteText",1);
            var states=new[]{button.image.sprite,button.spriteState.highlightedSprite,button.spriteState.pressedSprite};
            for(int i=0;i<states.Length;i++)
            {
                var sprite=states[i];
                if(sprite==null)continue;
                var rect=sprite.rect;
                string suffix=i==0?"":i.ToString();
                material.SetVector("_WhiteTextRect"+suffix,new Vector4(
                    (rect.x+.20f*rect.width)/sprite.texture.width,(rect.y+.18f*rect.height)/sprite.texture.height,
                    (rect.x+.70f*rect.width)/sprite.texture.width,(rect.y+.82f*rect.height)/sprite.texture.height));
                material.SetVector("_WhiteKeyRect"+suffix,new Vector4(
                    (rect.x+.085f*rect.width)/sprite.texture.width,(rect.y+.27f*rect.height)/sprite.texture.height,
                    (rect.x+.152f*rect.width)/sprite.texture.width,(rect.y+.73f*rect.height)/sprite.texture.height));
            }
            methodTextMaterials.Add(material);
            button.image.material=material;
        }
        internal static void DarkPanel(RectTransform panel)
        {
            DeliverySharedArtwork.Panel(panel.gameObject);
            panel.GetComponent<Image>().material=Resources.Load<Material>("Stage5/StudioDeliveryPanel");
        }
        internal static void DarkButton(Button button)
        {
            var image=button.GetComponent<Image>();
            image.color=Color.white;
            image.material=Resources.Load<Material>("Stage5/StudioDeliveryPanel");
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
