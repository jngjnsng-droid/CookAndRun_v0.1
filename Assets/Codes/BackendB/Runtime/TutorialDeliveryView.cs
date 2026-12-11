using System;
using CookAndRun.Audio;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace CookAndRun.Delivery
{
    /// <summary>편집 시점에 저장한 UI를 갱신. 데이터 판정/소비는 Controller만 담당한다.</summary>
    [DefaultExecutionOrder(21000)] // HUD 배치가 끝난 뒤 표시 영역만 읽는다. A 시간 계산은 변경하지 않는다.
    public sealed class TutorialDeliveryView : MonoBehaviour
    {
        public GameObject window, prompt, bagArea, actionArea, tooltip;
        public Text title, body, message, tooltipText, count;
        public Button primary, secondary, close, previousPage, nextPage;
        public Text primaryLabel, secondaryLabel;
        public DeliveryBagSlot[] slots;
        public Button[] actionButtons;
        public Text[] actionLabels;
        public Image receiptImage, bagImage;
        public DeliveryArtAssets art;
        public DeliveryReceiptView receipt;
        public DeliveryItemList contents, details;
        public Button receiptButton, ingredientsButton;
        public Image resultIcon, selectedBagIcon;
        public Text contentsTitle;
        public Image[] actionSelections, confirmationActions;
        public GameObject receiptPanel, receiptList;
        public Button receiptEntry, receiptBack, receiptClose;
        public Text receiptEntryLabel, receiptCount;
        public Image handoffIcon;
        public RectTransform speech;
        public Text speechText;
        public Button skip, resultDetails;
        public Button menuClose;
        [Tooltip("제공된 새 PNG 묶음. 미연결 시 기존 표시 연결을 유지합니다.")]
        public DeliveryAssetPack assetPack;
        public DeliveryFirstPersonPresentation firstPerson;
        public Text confirmationDestination, confirmationBag, confirmationPlan;
        public Text menuStatus;
        public Text receiptHudLabel, receiptOrderBadge;
        public RectTransform minimapHud;
        public Image customerPortrait;
        public ScrollRect resultScroll;
        [Tooltip("최종 확인 내용 칸 중심(Canvas 단위). 기존 위치에서 6만큼 위로 올리고 아이콘 왼쪽을 유지한다.")]
        public Vector2 confirmationContentsPosition=new Vector2(-22,-44);
        [Tooltip("NPC 대사 최대 너비와 글자 안쪽 여백(Canvas 단위). 긴 대사는 기존 창 높이를 늘려 줄바꿈한다.")]
        public float speechMaxWidth=330;
        public Vector2 speechPadding=new Vector2(16,12);
        [Min(0)] public float overlayGap=12;
        public bool IsReceiptOpen => receiptPanel.activeSelf;
        /// <summary>튜토리얼 표시 담당이 읽는 영수증 열람 회차. 닫힌 목록을 새로 열 때만 증가한다.
        /// 상세/목록 왕복은 같은 회차이며 읽기 완료나 주문 판정을 변경하지 않는다.</summary>
        public int ReceiptVisit { get; private set; }
        IDeliveryViewContext controller;
        DeliverySession session;
        DeliveryOrder order;
        DeliveryResult presentedResult;
        bool showingResultDetails;
        GameObject resultSummary;
        Text resultSettlement, resultScrollHint;
        Text summaryFood,summaryDelivery,summaryFoodHint,summaryDeliveryHint,summaryMoney,detailsLabel;
        Image summaryFoodIcon,summaryDeliveryIcon;
        int page, displayedRevision;
        string selectedId, hoveredId;
        bool resultLayout, hoverPending, skipHandoff;
        Image[] resultStatusIcons;
        float hideAt;
        bool confirmationScrollLayout;
        RectTransform schoolMethods;
        internal RectTransform SchoolMethodsPanel => schoolMethods;
        Button schoolKnock,schoolQuiet,schoolHand,schoolMethodBack;
        Transform confirmationBagParent;
        int confirmationBagSibling;
        int savedConfirmationFontSize;
        TextAnchor savedConfirmationAlignment;
        float savedConfirmationLineSpacing;
        float savedScrollSensitivity;
        Vector2 savedBagMin,savedBagMax,savedBagPivot,savedBagPosition,savedBagSize,savedScrollPosition,savedScrollSize;
        Transform handoffDestination;
        Vector3 handoffStart;
        float handoffProgress;
        Vector2 handMenuPosition, doorMenuPosition;
        Sprite keyOne, keyTwo, keyThree;
        Stage1HUD flowHud;
        readonly Vector3[] overlayCorners=new Vector3[4];
        Button keyboardPressedButton;
        Text parkTargetMarker;
        RectTransform receiptRowsContent;
        Button[] receiptRows;
        void Awake()
        {
            // 기존 배달 씬에 직렬화된 지도 전체를 첫 화면이 그려지기 전에 끈다.
            if (minimapHud != null) minimapHud.gameObject.SetActive(false);
        }

        public void Bind(IDeliveryViewContext owner)
        {
            DeliveryReadableStyle.ApplyTree(transform);
            DeliveryReadableStyle.TextStyle(confirmationDestination,21,true);
            DeliveryReadableStyle.TextStyle(confirmationPlan,19,true);
            DeliveryReadableStyle.TextStyle(contentsTitle,16,true);
            controller = owner; close.onClick.AddListener(controller.Close);
            // 봉투 내용 창은 튜토리얼과 1~5스테이지 모두 회색 테두리 원화로 통일한다.
            DeliverySharedArtwork.MuteTutorialPanel(tooltip.GetComponent<Image>());
            if (GuidedTutorial && firstPerson != null) DeliverySharedArtwork.MuteTutorialPanel(firstPerson.noticeBubble);
            if(assetPack!=null && assetPack.prompt!=null && assetPack.prompt.normal!=null) {
                var image=prompt.GetComponent<Image>();image.enabled=true;image.color=Color.white;image.sprite=assetPack.prompt.normal;image.overrideSprite=null;
                image.type=Image.Type.Simple;image.preserveAspect=true;
                foreach(Transform child in prompt.transform)child.gameObject.SetActive(false);
            }
            if(SchoolDelivery)DeliverySharedArtwork.DoorPrompt(prompt);
            foreach (var slot in slots)
                if (slot.label.transform.parent.name != "BagTag")
                    DeliverySharedArtwork.BagTag(slot.label, new Vector2(0, -23), new Vector2(64, 22), 17);
            // 기존 씬 참조는 보존하되 영수증 진입과 잔여 콜백을 모두 해제한다.
            foreach(var button in new[]{receiptButton,receiptEntry,receiptBack,receiptClose})button.onClick.RemoveAllListeners();
            SetReceiptButton(false);CloseReceipts();
            previousPage.onClick.AddListener(() => { page--; RefreshBags(); });
            nextPage.onClick.AddListener(() => { page++; RefreshBags(); });
            actionButtons[0].onClick.AddListener(() => controller.ActivateInteractionSlot(2));
            actionButtons[1].onClick.AddListener(() => controller.ActivateInteractionSlot(1));
            actionButtons[2].onClick.AddListener(() => controller.ActivateInteractionSlot(SchoolDelivery?2:controller.CustomerState == DeliveryCustomerState.Inside ? 3 : 2));
            actionButtons[3].onClick.AddListener(() => controller.ActivateInteractionSlot(1));
            menuClose.onClick.AddListener(controller.Close);
            handMenuPosition = ((RectTransform)actionButtons[3].transform).anchoredPosition;
            doorMenuPosition = ((RectTransform)actionButtons[2].transform).anchoredPosition;
            keyOne = Keycap(actionButtons[1]).sprite;
            keyTwo = Keycap(actionButtons[0]).sprite;
            keyThree = Keycap(actionButtons[2]).sprite;
            skip.onClick.AddListener(() => skipHandoff = true);
            resultDetails.onClick.AddListener(ToggleResultDetails);
            contents.catalog = owner.PresentationData.ingredientCatalog;
            LayoutReceiptArtwork();
        }
        // 결과 전용 배치를 닫으면 저장된 봉투/확인 창 배치로 복구한다.
        struct SavedRect { public RectTransform rect; public Vector2 min,max,pivot,pos,size; }
        readonly System.Collections.Generic.List<SavedRect> resultRects=new System.Collections.Generic.List<SavedRect>();
        int oldBodyFont,oldTitleFont,oldPrimaryFont; bool oldBodyFit; TextAnchor oldBodyAlignment;
        float oldBodyLineSpacing;int oldMessageFont;TextAnchor oldMessageAlignment;
        void ResultRect(RectTransform rect,Vector2 position,Vector2 size,Vector2 pivot)
        {
            resultRects.Add(new SavedRect {rect=rect,min=rect.anchorMin,max=rect.anchorMax,pivot=rect.pivot,pos=rect.anchoredPosition,size=rect.sizeDelta});
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=pivot;rect.anchoredPosition=position;rect.sizeDelta=size;
        }
        void ApplyResultLayout()
        {
            if(SchoolDelivery){ApplySchoolResultLayout();return;}
            oldBodyFont=body.fontSize;oldTitleFont=title.fontSize;oldPrimaryFont=primaryLabel.fontSize;oldBodyFit=body.resizeTextForBestFit;oldBodyAlignment=body.alignment;
            oldBodyLineSpacing=body.lineSpacing;oldMessageFont=message.fontSize;oldMessageAlignment=message.alignment;
            // 튜토리얼도 1~5스테이지와 같은 결과 원화(두꺼운 테두리)를 쓰고, 가방·전달 확인 창처럼 회색으로 표시한다.
            var frame=window.transform.Find("CasualFrame");if(frame!=null)frame.gameObject.SetActive(false);
            var background=window.GetComponent<Image>();background.enabled=true;background.sprite=assetPack!=null?assetPack.resultPanel:art.result;background.type=Image.Type.Simple;background.preserveAspect=true;background.color=Color.white;
            DeliverySharedArtwork.MuteTutorialPanel(background);
            ResultRect((RectTransform)window.transform,Vector2.zero,new Vector2(460,460*background.sprite.rect.height/background.sprite.rect.width),new Vector2(.5f,.5f));
            ResultRect(title.rectTransform,new Vector2(0,224),new Vector2(388,44),new Vector2(.5f,.5f));title.fontSize=30;title.text="배달 결과";
            ResultRect(resultIcon.rectTransform,new Vector2(-184,224),new Vector2(28,28),new Vector2(.5f,.5f));resultIcon.gameObject.SetActive(false);
            bool showSettlement=controller is Stage1DeliveryController;
            float bodyHeight=showSettlement?198:304;
            ResultRect((RectTransform)resultScroll.transform,new Vector2(0,178),new Vector2(396,bodyHeight),new Vector2(.5f,1));
            ResultRect(body.rectTransform,Vector2.zero,new Vector2(396,bodyHeight),new Vector2(0,1));body.rectTransform.anchorMin=body.rectTransform.anchorMax=new Vector2(0,1);
            body.fontSize=22;body.resizeTextForBestFit=false;body.alignment=TextAnchor.UpperLeft;body.color=new Color(.20f,.09f,.04f);
            body.supportRichText=true;body.lineSpacing=1.16f;
            ResultRect(message.rectTransform,new Vector2(0,-177),new Vector2(396,70),new Vector2(.5f,.5f));
            DeliveryReadableStyle.TextStyle(message,18);message.alignment=TextAnchor.MiddleLeft;message.gameObject.SetActive(true);
            ResultRect((RectTransform)primary.transform,new Vector2(0,-242),new Vector2(396,52),new Vector2(.5f,.5f));
            primary.transition=Selectable.Transition.ColorTint;primary.image.sprite=art.button;primary.image.overrideSprite=null;primary.image.color=Color.white;primary.image.preserveAspect=false;
            ResultRect(primaryLabel.rectTransform,Vector2.zero,new Vector2(330,44),new Vector2(.5f,.5f));primaryLabel.fontSize=24;
            primaryLabel.gameObject.SetActive(true);primaryLabel.text="확인";
            if(assetPack!=null) {
                DeliveryAssetLayout.Place((RectTransform)resultScroll.transform,background,new Rect(164,310,826,showSettlement?480:625));
                DeliveryAssetLayout.Place(message.rectTransform,background,new Rect(164,945,826,145));
                DeliveryAssetLayout.Place(primary.transform as RectTransform,background,new Rect(174,1145,806,84));
                title.gameObject.SetActive(false);
            }
            if(showSettlement)
            {
                if(resultSettlement==null)
                {
                    resultSettlement=DeliverySharedArtwork.Label(window.transform,"Settlement","",new Vector2(0,-73),new Vector2(396,92),19);
                    resultSettlement.alignment=TextAnchor.UpperLeft;
                    resultSettlement.supportRichText=true;
                    resultScrollHint=DeliverySharedArtwork.Label(window.transform,"ResultScrollHint","↓ 스크롤",new Vector2(140,-49),new Vector2(92,20),15);
                    resultScrollHint.alignment=TextAnchor.MiddleRight;
                    resultScrollHint.gameObject.SetActive(false);
                }
                if(assetPack!=null)
                {
                    DeliveryAssetLayout.Place(resultSettlement.rectTransform,background,new Rect(164,808,826,240));
                    DeliveryAssetLayout.Place(resultScrollHint.rectTransform,background,new Rect(725,806,265,52));
                }
            }
            body.rectTransform.sizeDelta=new Vector2(((RectTransform)resultScroll.transform).rect.width-8,body.rectTransform.sizeDelta.y);
            UseResultButtonArtwork();
            ResultRect((RectTransform)resultDetails.transform,new Vector2(0,-168),new Vector2(200,42),Vector2.one*.5f);
        }
        void RestoreResultLayout()
        {
            if (nextDeliveryShortcut != null) nextDeliveryShortcut.gameObject.SetActive(false);
            if(resultSummary!=null)resultSummary.SetActive(false);
            if(resultSettlement!=null)resultSettlement.gameObject.SetActive(false);
            if(resultScrollHint!=null)resultScrollHint.gameObject.SetActive(false);
            if(resultRects.Count==0)return;
            foreach(var r in resultRects){r.rect.anchorMin=r.min;r.rect.anchorMax=r.max;r.rect.pivot=r.pivot;r.rect.anchoredPosition=r.pos;r.rect.sizeDelta=r.size;}
            resultRects.Clear();primaryLabel.fontSize=oldPrimaryFont;body.fontSize=oldBodyFont;title.fontSize=oldTitleFont;body.resizeTextForBestFit=oldBodyFit;body.alignment=oldBodyAlignment;
            body.lineSpacing=oldBodyLineSpacing;message.fontSize=oldMessageFont;message.alignment=oldMessageAlignment;
        }
        readonly DeliveryKeyboardFocus keyboardFocus = new DeliveryKeyboardFocus();
        Text nextDeliveryShortcut;

        internal bool ReadKeyboardActions()
        {
            if (!window.activeInHierarchy || IsReceiptOpen) return false;
            return keyboardFocus.Read(KeyboardButtons(), IsBagButton);
        }

        bool IsBagButton(Button button) => bagArea.activeInHierarchy &&
            button.TryGetComponent<DeliveryBagSlot>(out var slot) && slot.BagId != null;

        System.Collections.Generic.IEnumerable<Button> KeyboardButtons()
        {
            if (bagArea.activeInHierarchy)
            {
                foreach (var slot in slots)
                    if (slot.BagId != null) yield return slot.button;
                yield return previousPage;
                yield return nextPage;
            }
            yield return primary;
            yield return secondary;
            yield return close;
        }

        void Base(string heading, string content)
        {
            keyboardFocus.Clear();
            if(schoolMethods!=null)schoolMethods.gameObject.SetActive(false);
            RestoreConfirmationScroll();
            RestoreResultLayout();
            HideResultPresentation();
            var frame=window.transform.Find("CasualFrame");if(frame!=null)frame.gameObject.SetActive(false);
            window.GetComponent<Image>().color=Color.white;
            resultLayout = false; window.SetActive(true); prompt.SetActive(false);
            bagArea.SetActive(false); actionArea.SetActive(false); HideTooltip();
            details.gameObject.SetActive(false); ingredientsButton.gameObject.SetActive(false);
            resultIcon.gameObject.SetActive(false); selectedBagIcon.gameObject.SetActive(false);
            foreach (var image in confirmationActions) image.gameObject.SetActive(false);
            title.gameObject.SetActive(true); title.text = heading; body.text = content; message.text = ""; count.text = "";
            if(confirmationDestination!=null) { confirmationDestination.gameObject.SetActive(false); confirmationBag.gameObject.SetActive(false); confirmationPlan.gameObject.SetActive(false); }
            resultScroll.gameObject.SetActive(!string.IsNullOrEmpty(content));
            resultScroll.verticalNormalizedPosition = 1;
            body.gameObject.SetActive(true); title.color = new Color(1,.96f,.83f);
            previousPage.gameObject.SetActive(false); nextPage.gameObject.SetActive(false);
            primary.gameObject.SetActive(true); primary.interactable = true;
            secondary.gameObject.SetActive(true); close.gameObject.SetActive(true);
            primary.onClick.RemoveAllListeners(); secondary.onClick.RemoveAllListeners();
        }
        void Buttons(string first, Action onFirst, string second, Action onSecond)
        {
            primaryLabel.text = first; primary.onClick.AddListener(() => onFirst());
            secondaryLabel.text = second; secondary.onClick.AddListener(() => onSecond());
        }
        public void Hide()
        {
            keyboardFocus.Clear();
            if(schoolMethods!=null)schoolMethods.gameObject.SetActive(false);
            RestoreConfirmationScroll();
            RestoreResultLayout();
            HideResultPresentation();
            CloseReceipts(); window.SetActive(false); HideTooltip(); prompt.SetActive(false);
            selectedBagIcon.gameObject.SetActive(false);
            actionArea.SetActive(false); Highlight(null);
        }
        /// <summary>화면 전환 때 이전 배달의 표현만 해제한다. 말풍선은 창 바깥에도 있으므로
        /// window만 닫으면 다른 현관을 따라다닌다. 가방/주문/정산 데이터는 변경하지 않는다.</summary>
        void HideResultPresentation()
        {
            if(resultStatusIcons!=null)foreach(var icon in resultStatusIcons)icon.gameObject.SetActive(false);
            speech.gameObject.SetActive(false); speechText.text = "";
            customerPortrait.gameObject.SetActive(false); portraitReaction = false;
            resultDetails.gameObject.SetActive(false);
            handoffIcon.gameObject.SetActive(false); skip.gameObject.SetActive(false);
        }
        /// <summary>이전 씬 연결 호환용. 영수증 기능 폐지로 항상 숨긴다.</summary>
        public void SetReceiptButton(bool value) { receiptButton.gameObject.SetActive(false); }
        /// <summary>배달 Controller 표시 연결. true 요청이어도 현재 문 거리/창/등장 조건을 재검사한다.
        /// 실제 F 메뉴도 같은 CanStartInteraction을 사용하며 시간이나 입력 상태는 변경하지 않는다.</summary>
        public void SetPrompt(bool value) { prompt.SetActive(value && (controller==null || controller.CanStartInteraction)); }
        public void CloseReceipts()
        {
            receiptPanel.SetActive(false); receipt.hint.gameObject.SetActive(false);
        }
        /// <summary>기존 버튼만 재배치한다. 집 안은 1/2/3, 고객 등장 후는 1 직접 전달만 표시한다.
        /// 키캡 Sprite는 저장된 노크/벨/문앞 버튼에서 재사용하며 새 UI나 에셋을 만들지 않는다.</summary>
        public void ShowInteractionMenu(DeliveryCustomerState state)
        {
            HideResultPresentation();
            window.SetActive(false); HideTooltip(); selectedBagIcon.gameObject.SetActive(false);
            actionArea.SetActive(true); prompt.SetActive(false);
            bool inside = state == DeliveryCustomerState.Inside;
            actionButtons[0].gameObject.SetActive(inside); actionButtons[1].gameObject.SetActive(inside);
            actionButtons[2].gameObject.SetActive(inside || (controller is TutorialDeliveryController tutorial && tutorial.AllowsDoorAfterCall)); actionButtons[3].gameObject.SetActive(!inside);
            ((RectTransform)actionButtons[3].transform).anchoredPosition = inside ? handMenuPosition : ((RectTransform)actionButtons[1].transform).anchoredPosition;
            ((RectTransform)actionButtons[2].transform).anchoredPosition = inside ? doorMenuPosition : handMenuPosition;
            Keycap(actionButtons[3]).sprite = keyOne;
            Keycap(actionButtons[2]).sprite = inside ? keyThree : keyTwo;
            menuStatus.text = inside ? "현관" : "고객";
            for (int i = 0; i < actionSelections.Length; i++) actionSelections[i].enabled = false;
            if(assetPack!=null) {
                assetPack.knock.Apply(actionButtons[1]); assetPack.bell.Apply(actionButtons[0]);
                (inside ? assetPack.doorstepInside : assetPack.doorstepOutside).Apply(actionButtons[2]);
                assetPack.hand.Apply(actionButtons[3]);
            }
            if(SchoolDelivery) {
                actionButtons[0].gameObject.SetActive(false);actionButtons[3].gameObject.SetActive(false);
                ((RectTransform)actionButtons[2].transform).anchoredPosition=handMenuPosition;
                Keycap(actionButtons[2]).sprite=keyTwo;menuStatus.text="교실 문 앞";
            }
        }
        bool SchoolDelivery => controller is Stage1DeliveryController c && c.IsSchoolDelivery;
        bool GuidedTutorial => controller is TutorialDeliveryController {UseGuidedDeliveryArt:true};
        static Image Keycap(Button button) => button.transform.Find("NumberKeycap").GetComponent<Image>();
        /// <summary>학교 표시 담당: F 진입/방식 재선택에 기존 행동 메뉴만 표시한다. 가방은 노크 O/X 확정 후 ShowBags로 연다.
        /// 이 화면은 봉투 조회·소비·시계 변경을 하지 않으며 ESC/닫기는 Controller.Close로 연결한다.</summary>
        public void ShowSchoolChoices()
        {
            Hide();bagArea.SetActive(false);EnsureSchoolMethods();schoolMethods.gameObject.SetActive(true);
            menuStatus.gameObject.SetActive(false);UpdateActions(((Stage1DeliveryController)controller).SchoolPlan);
        }
        public void ShowBags(DeliverySession value, DeliveryOrder current, DeliveryAction plan)
        {
            GameAudio.Play(SoundCue.BagOpen);
            session = value; order = current; page = 0; selectedId = null;
            CloseReceipts(); Base("배달 가방", SchoolDelivery?"전달할 봉투를 고르세요.":"봉투와 행동을 선택하세요.");
            bagArea.SetActive(true);
            body.gameObject.SetActive(false); resultScroll.gameObject.SetActive(false);
            Buttons("전달 확인", controller.OpenConfirmation, DeliverySharedArtwork.BackToCorridor, controller.Close);
            if(assetPack!=null) { PackWindow(assetPack.bagPanel,assetPack.review,null); title.gameObject.SetActive(false); }
            currentActions = plan; RefreshBags(); UpdateActions(plan);
            if (slots.Length > 0 && slots[0].BagId is string firstBag)
                SelectBag(firstBag);
        }
        void EnsureSchoolMethods() {
            if(schoolMethods!=null)return;
            schoolMethods=new GameObject("SchoolDeliveryMethods",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            schoolMethods.SetParent(transform,false);schoolMethods.anchorMin=schoolMethods.anchorMax=schoolMethods.pivot=Vector2.one*.5f;schoolMethods.sizeDelta=((RectTransform)actionArea.transform).sizeDelta;
            DeliverySharedArtwork.Panel(schoolMethods.gameObject);
            schoolMethods.GetComponent<Image>().enabled=false;
            schoolKnock=SchoolMethodButton("SchoolKnock","1  "+DeliverySharedArtwork.LeaveAtDoor,0,1);
            schoolQuiet=SchoolMethodButton("SchoolQuiet","2  선결제 전달",0,2);
            schoolHand=SchoolMethodButton("SchoolHand","3  현금 받고 전달",0,3);
            schoolMethodBack=DeliveryReadableStyle.CreateButton(schoolMethods,"ChangeMethod","배달 방식 다시 선택");
            schoolMethodBack.onClick.AddListener(()=>((Stage1DeliveryController)controller).ResetSchoolMethod());
            var back=(RectTransform)schoolMethodBack.transform;back.anchorMin=back.anchorMax=back.pivot=Vector2.one*.5f;
            back.anchoredPosition=new Vector2(0,-38);back.sizeDelta=new Vector2(354,42);
            DeliveryReadableStyle.TextStyle(schoolMethodBack.GetComponentInChildren<Text>(),19);
            DeliverySharedArtwork.Button(schoolMethodBack);
            // 튜토리얼 메뉴의 닫기 버튼과 오류 안내를 재사용한다. 학교 전용 크기/여백을 추가하지 않는다.
            menuClose.transform.SetParent(schoolMethods,false);menuStatus.transform.SetParent(schoolMethods,false);
            DeliverySharedArtwork.Place(menuStatus.rectTransform,new Vector2(0,145),new Vector2(350,58));
            menuStatus.alignment=TextAnchor.MiddleCenter;DeliveryReadableStyle.TextStyle(menuStatus,18);
        }
        Button SchoolMethodButton(string name,string caption,float x,int slot) {
            var button=DeliveryReadableStyle.CreateButton(schoolMethods,name,caption);var r=(RectTransform)button.transform;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,0);r.sizeDelta=new Vector2(172,66);
            DeliveryReadableStyle.TextStyle(button.GetComponentInChildren<Text>(),20);
            button.onClick.AddListener(()=>controller.ActivateInteractionSlot(slot));return button;
        }
        void RefreshBags()
        {
            HideTooltip(); var ids = session.PackedBagIds;
            displayedRevision = session.Revision;
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (ids.Length - 1) / slots.Length));
            for (int i = 0; i < slots.Length; i++) {
                int index = page * slots.Length + i; slots[i].Bind(this, index < ids.Length ? session.ReadBag(ids[index]) : null);
            }
            Highlight(selectedId); count.text = "남은 봉투 " + session.BagCount;
            previousPage.gameObject.SetActive(page > 0); nextPage.gameObject.SetActive((page + 1) * slots.Length < ids.Length);
        }
        public void SelectBag(string id)
        {
            controller.SelectBag(id);
            if (id != null && selectedId == id)
            {
                var slot = Array.Find(slots, candidate => candidate.BagId == id);
                if (slot != null) keyboardFocus.FollowSelection(slot.button);
            }
        }
        public void Highlight(string id)
        {
            bool changed=selectedId!=id; selectedId = id; foreach (var slot in slots) {
                bool selected=id!=null && slot.BagId==id; slot.selection.enabled=selected;
                if(changed&&selected)
                    keyboardFocus.FollowSelection(slot.button);
                if(slot.selectedCheck!=null) slot.selectedCheck.enabled=selected;
            }
            selectedBagIcon.gameObject.SetActive(assetPack==null && id != null);
            UpdateActions(currentActions);
            if(id!=null && session!=null && bagArea.activeInHierarchy) {var bag=session.ReadBag(id);if(bag!=null)ShowTooltip(bag);}
            else if(id==null)HideTooltip();
        }
        DeliveryAction currentActions;
        public void ShowTooltip(Bag bag)
        {
            // 클릭 선택한 봉투는 다른 슬롯을 스쳐도 유지한다. 내용물 창의 음식에 접근할 수 있다.
            if(selectedId!=null && bag.id!=selectedId && bagArea.activeInHierarchy)return;
            hoverPending = false; hoveredId = bag.id;
            string heading=DeliverySharedArtwork.BagHeading(BagNumber(bag.id),Stage1Run.Instance?.ReadBagNote(bag.id));
            tooltipText.text=contentsTitle.text=heading;
            contentsTitle.gameObject.SetActive(true);
            if(assetPack!=null && tooltipText!=contentsTitle)tooltipText.gameObject.SetActive(false);
            bool checkLayers=Stage1Run.Instance?.StageNumber is 3 or 4;
            contents.Show(bag.contents,includeLayerOrder:checkLayers);
            tooltip.SetActive(true);
        }
        public void ScheduleTooltipHide() { if(selectedId!=null && bagArea.activeInHierarchy)return; hoverPending = true; hideAt = Time.unscaledTime + .15f; }
        public void KeepTooltip() { hoverPending = false; }
        readonly System.Collections.Generic.Dictionary<string,int> bagDisplayNumbers=new System.Collections.Generic.Dictionary<string,int>();
        // 내부 연결 ID는 판정에 그대로 사용하고 표시 문자열만 짧게 바꾼다.
        /// <summary>가방 슬롯과 상세 창이 공유하는 표시 이름. 내부 ID와 주문 연결은 변경하지 않는다.</summary>
        public string FriendlyBagName(string id) {
            string note = Stage1Run.Instance?.ReadBagNote(id) ?? "";
            int number=BagNumber(id);
            return string.IsNullOrEmpty(note)?DeliverySharedArtwork.BagHeading(number,null):note.Replace("학년 ","-");
        }
        int BagNumber(string id)
        {
            if(!bagDisplayNumbers.TryGetValue(id,out int number))
                bagDisplayNumbers.Add(id,number=bagDisplayNumbers.Count+1);
            return number;
        }
        public void HideTooltip() { tooltip.SetActive(false); hoverPending = false; hoveredId = null; }
        public void ScrollTooltip(PointerEventData e) { if (tooltip.activeSelf) contents.Scroll(e); }
        public void UpdateActions(DeliveryAction plan)
        {
            currentActions = plan;
            // 메뉴 포커스는 Button의 절제된 SpriteSwap 테두리다. 실행 기록을 큰 O로 표시하지 않는다.
            foreach (var selection in actionSelections) selection.enabled = false;
            if (!resultLayout) primary.interactable = selectedId != null && DeliverySession.ValidPlan(plan);
            if(SchoolDelivery && schoolMethods!=null) {
                var school=(Stage1DeliveryController)controller;bool knockStep=school.SchoolChoosingKnock;
                schoolHand.gameObject.SetActive(!knockStep);schoolMethodBack.gameObject.SetActive(knockStep);
                var buttons=new[]{schoolKnock,schoolQuiet,schoolHand};var originals=new[]{actionButtons[1],actionButtons[0],actionButtons[2]};
                for(int i=0;i<buttons.Length;i++) {
                    var source=(RectTransform)originals[i].transform;
                    DeliverySharedArtwork.Place((RectTransform)buttons[i].transform,source.anchoredPosition,source.sizeDelta);
                }
                var third=(RectTransform)actionButtons[2].transform;
                DeliverySharedArtwork.Place((RectTransform)schoolMethodBack.transform,third.anchoredPosition,third.sizeDelta);
                SchoolButtonArtwork(schoolKnock,knockStep?assetPack.schoolKnockYes:assetPack.schoolDoorstep);
                SchoolButtonArtwork(schoolQuiet,knockStep?assetPack.schoolKnockNo:assetPack.schoolPrepaid);
                SchoolButtonArtwork(schoolHand,assetPack.schoolCash);
                SchoolButtonArtwork(schoolMethodBack,assetPack.back);
                primary.interactable=school.CanConfirmSchoolPlan;
            }
        }
        static void SchoolButtonArtwork(Button button,DeliveryAssetPack.ButtonArt artwork)
        {
            if(artwork==null || artwork.normal==null)return;
            foreach(Transform child in button.transform)child.gameObject.SetActive(false);
            var image=button.GetComponent<Image>();image.enabled=true;button.targetGraphic=image;artwork.Apply(button);
        }
        /// <summary>프론트/B의 유효 봉투 선택 후 최종 확인 연결. bag의 실제 음식과 개수(개), 실제 행동 비트를 표시한다.
        /// 내부 ID는 표시하지 않고 판정/봉투 소비는 하지 않는다. 재선택 시 다시 호출하면 내용을 교체하고 긴 목록은 기존 스크롤로 읽는다.</summary>
        public void ShowConfirmation(Bag bag, DeliveryAction actions)
        {
            string actualContents=DescribeSelectedFoods(bag);
            CloseReceipts(); Base("이대로 전달할까요?", actualContents + "\n" + DeliveryJudge.Describe(actions));
            body.rectTransform.sizeDelta=new Vector2(body.rectTransform.sizeDelta.x,Mathf.Max(150,body.preferredHeight));
            selectedBagIcon.gameObject.SetActive(true);
            Buttons(DeliverySharedArtwork.ConfirmDelivery, controller.Confirm, DeliverySharedArtwork.ReselectBag, controller.OpenBag);
            if(assetPack!=null) {
                PackWindow(assetPack.confirmPanel,assetPack.confirm,assetPack.reselect);
                DeliverySharedArtwork.Button(primary,true);
                DeliverySharedArtwork.Button(secondary);
                DeliverySharedArtwork.PlaceFinalAction(primary,true,-198);
                DeliverySharedArtwork.PlaceFinalAction(secondary,false,-198);
                foreach(var label in new[]{primaryLabel,secondaryLabel})
                {
                    label.gameObject.SetActive(true);
                    label.alignment=TextAnchor.MiddleCenter;
                    DeliveryReadableStyle.TextStyle(label,19);
                    DeliverySharedArtwork.Place(label.rectTransform,Vector2.zero,new Vector2(132,36));
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 13;
                    label.resizeTextMaxSize = 19;
                }
                DeliveryAssetLayout.Place(confirmationDestination.rectTransform,window.GetComponent<Image>(),new Rect(160,432,824,166));
                confirmationDestination.alignment=TextAnchor.MiddleLeft;
                confirmationDestination.resizeTextForBestFit=true;
                confirmationDestination.resizeTextMinSize=14;
                confirmationDestination.resizeTextMaxSize=20;
                title.gameObject.SetActive(false); body.gameObject.SetActive(false); resultScroll.gameObject.SetActive(false);
                confirmationDestination.text=controller.PresentationData.DestinationLabel; confirmationBag.text=actualContents; confirmationPlan.text=DeliveryJudge.Describe(actions);
                confirmationDestination.gameObject.SetActive(true); confirmationBag.gameObject.SetActive(true); confirmationPlan.gameObject.SetActive(true);
                UseConfirmationScroll();
            }
        }
        internal void ShowConfirmationAddress(string ordered,string current,bool mismatch)
        {
            string address=$"주문 배달지  {ordered}\n현재 위치  {current}";
            if(mismatch)address+="\n<color=#9A2C1A>배달지 불일치 · 100% 감액</color>";
            confirmationDestination.supportRichText=true;
            confirmationDestination.text=address;
            if(assetPack==null)
            {
                body.supportRichText=true;
                body.text=address+"\n\n"+body.text;
            }
        }
        // 실제 봉투의 음식 ID로만 합산한다. 주문·봉투 ID/요구 음식으로 표시를 대체하지 않는다.
        static string DescribeSelectedFoods(Bag bag)
        {
            return string.Join("\n",bag.contents.foods.GroupBy(food=>food.id).Select(group=> {
                string name;
                switch(group.Key) {
                    case "cola":name="일반 콜라 캔";break;
                    case "cola-bottle":name="일반 콜라 페트";break;
                    case "zero-cola":name="제로 콜라 캔";break;
                    case "zero-cola-bottle":name="제로 콜라 페트";break;
                    default:name=group.Select(food=>food.label).FirstOrDefault(label=>!string.IsNullOrWhiteSpace(label))??"음식";break;
                }
                return name+" ×"+group.Sum(food=>(long)food.count);
            }));
        }
        void UseConfirmationScroll()
        {
            // 저장된 결과용 스크롤/마스크를 선택 봉투 칸에 재사용한다. 새 UI를 만들지 않는다.
            var bag=confirmationBag.rectTransform;var scroll=(RectTransform)resultScroll.transform;
            confirmationBagParent=bag.parent;confirmationBagSibling=bag.GetSiblingIndex();
            savedBagMin=bag.anchorMin;savedBagMax=bag.anchorMax;savedBagPivot=bag.pivot;
            savedBagPosition=bag.anchoredPosition;savedBagSize=bag.sizeDelta;
            savedConfirmationFontSize=confirmationBag.fontSize;confirmationBag.fontSize=16;
            savedConfirmationAlignment=confirmationBag.alignment;savedConfirmationLineSpacing=confirmationBag.lineSpacing;
            confirmationBag.alignment=TextAnchor.UpperLeft;confirmationBag.lineSpacing=1;
            savedScrollPosition=scroll.anchoredPosition;savedScrollSize=scroll.sizeDelta;
            savedScrollSensitivity=resultScroll.scrollSensitivity;resultScroll.scrollSensitivity=18;
            confirmationScrollLayout=true;
            scroll.anchoredPosition=confirmationContentsPosition;scroll.sizeDelta=new Vector2(246,64);
            resultScroll.gameObject.SetActive(true);resultScroll.StopMovement();
            bag.SetParent(resultScroll.viewport,false);
            bag.anchorMin=bag.anchorMax=bag.pivot=new Vector2(0,1);bag.anchoredPosition=Vector2.zero;
            bag.sizeDelta=new Vector2(246,64);
            // Canvas 배율 변경 시 글꼴의 픽셀 반올림으로 마지막 줄이 잘리지 않도록 여유를 둔다.
            bag.sizeDelta=new Vector2(246,Mathf.Max(64,Mathf.Ceil(confirmationBag.preferredHeight)+confirmationBag.fontSize));
            resultScroll.content=bag;resultScroll.verticalNormalizedPosition=1;
        }
        void RestoreConfirmationScroll()
        {
            if(!confirmationScrollLayout)return;
            confirmationScrollLayout=false;
            var bag=confirmationBag.rectTransform;var scroll=(RectTransform)resultScroll.transform;
            resultScroll.StopMovement();resultScroll.content=body.rectTransform;
            resultScroll.scrollSensitivity=savedScrollSensitivity;
            confirmationBag.fontSize=savedConfirmationFontSize;
            confirmationBag.alignment=savedConfirmationAlignment;confirmationBag.lineSpacing=savedConfirmationLineSpacing;
            bag.SetParent(confirmationBagParent,false);bag.SetSiblingIndex(confirmationBagSibling);
            bag.anchorMin=savedBagMin;bag.anchorMax=savedBagMax;bag.pivot=savedBagPivot;
            bag.anchoredPosition=savedBagPosition;bag.sizeDelta=savedBagSize;
            scroll.anchoredPosition=savedScrollPosition;scroll.sizeDelta=savedScrollSize;
        }
        public void SetMessage(string value) {
            if(SchoolDelivery && schoolMethods!=null && schoolMethods.gameObject.activeSelf){menuStatus.text=value;menuStatus.gameObject.SetActive(!string.IsNullOrEmpty(value));}
            else message.text = value;
            if(!string.IsNullOrEmpty(value))GameAudio.Play(SoundCue.Rejected);
        }
        public void BeginHandoff(DeliveryResult result)
        {
            if(schoolMethods!=null)schoolMethods.gameObject.SetActive(false);
            presentedResult = result; selectedId = null; CloseReceipts(); HideTooltip();
            window.SetActive(false); selectedBagIcon.gameObject.SetActive(false);
            handoffIcon.gameObject.SetActive(true); skipHandoff = false;
            skip.gameObject.SetActive(true); resultDetails.gameObject.SetActive(false);
            actionArea.SetActive(false);
            speech.gameObject.SetActive(false); customerPortrait.gameObject.SetActive(false);
        }
        public IEnumerator AnimateHandoff(Transform destination)
        {
            GameAudio.Play(SoundCue.Handoff);
            handoffStart = controller.Player.position + Vector3.up;
            handoffDestination = destination;
            float t = 0;
            while (t < .45f && !skipHandoff) {
                handoffProgress = Mathf.Clamp01(t / .45f); UpdateHandoffPosition();
                t += CookAndRun.Feedback.GameFeedback.Delta; yield return null;
            }
            handoffProgress = 1; UpdateHandoffPosition();
            CookAndRun.Feedback.GameFeedback.Contact(handoffIcon);
            if ((presentedResult.Actions & DeliveryAction.Door) != 0) yield return new WaitForSecondsRealtime(.2f);
            handoffIcon.gameObject.SetActive(false); skip.gameObject.SetActive(false);
        }
        void UpdateHandoffPosition()
        {
            if (handoffDestination == null) return;
            handoffIcon.rectTransform.anchoredPosition = Vector2.Lerp(WorldPoint(handoffStart), WorldPoint(handoffDestination.position), handoffProgress)
                + Vector2.up * Mathf.Sin(handoffProgress * Mathf.PI) * 45;
        }
        bool portraitReaction;
        DeliveryResult feedbackResult;
        public void ShowReaction(DeliveryResult result, string response, bool portrait)
        {
            presentedResult = result; Base("배달 결과", ""); resultLayout = true;
            portraitReaction = portrait; customerPortrait.gameObject.SetActive(false);
            Buttons("확인", controller.AcknowledgeResult, "", () => {});
            secondary.gameObject.SetActive(false); close.gameObject.SetActive(false);
            if(assetPack!=null) PackWindow(assetPack.resultPanel,assetPack.reaction,null);
            ApplyResultLayout();
            title.color = result.Success ? new Color(.15f,.4f,.17f) : new Color(.65f,.14f,.1f);
            ShowResult(result,controller.RemainingBags);primary.interactable=false;
            ShowCustomerResponse(response);
            if(!ReferenceEquals(feedbackResult,result)){feedbackResult=result;CookAndRun.Feedback.GameFeedback.Celebrate(speechText.rectTransform,result.Success,true);}
        }
        public void ShowResult(DeliveryResult result, int remaining)
        {
            if(SchoolDelivery){ShowSchoolResult(result,remaining);return;}
            // 판정과 정산은 재실행하지 않고 Controller가 제공한 실제 정산만 읽는다.
            customerPortrait.gameObject.SetActive(false);
            showingResultDetails=false;
            body.text=DeliveryResultDisplay.Summary(result);
            if(resultSettlement!=null)
            {
                resultSettlement.text=controller.SettlementSummary;
                resultSettlement.gameObject.SetActive(true);
            }
            message.text="";
            body.gameObject.SetActive(true);resultScroll.gameObject.SetActive(true);
            body.rectTransform.sizeDelta=new Vector2(body.rectTransform.sizeDelta.x,Mathf.Max(resultScroll.viewport.rect.height,body.preferredHeight+12));
            resultScroll.verticalNormalizedPosition=1;
            primary.interactable=controller.ReactionFinished;resultDetails.gameObject.SetActive(true);
            SetResultDetailLabel("상세 보기");ShowResultStatusIcons(result);
        }
        void SetResultDetailLabel(string text)
        {
            var label=resultDetails.GetComponentInChildren<Text>(true);
            if(label==null) {
                label=new GameObject("DetailLabel",typeof(RectTransform),typeof(Text)).GetComponent<Text>();label.transform.SetParent(resultDetails.transform,false);
            }
            label.gameObject.SetActive(true);label.text=text;DeliveryReadableStyle.TextStyle(label,19);
            label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=new Vector2(8,2);label.rectTransform.offsetMax=new Vector2(-8,-2);
            // 기존 스킨의 hover/pressed 그림에는 '상세결과' 글자가 포함되어 있다.
            // 모든 입력 상태에서 빈 버튼 위에 현재 전환 문구 하나만 표시한다.
            resultDetails.transition=Selectable.Transition.ColorTint;
            resultDetails.spriteState=default;
            resultDetails.targetGraphic=resultDetails.image;
            resultDetails.image.sprite=art.button;resultDetails.image.overrideSprite=null;resultDetails.image.color=Color.white;
        }
        void ShowResultStatusIcons(DeliveryResult result)
        {
            if(resultStatusIcons==null) {
                resultStatusIcons=new Image[2];
                for(int i=0;i<2;i++) {
                    var image=new GameObject("ResultStatus_"+i,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    image.transform.SetParent(body.transform,false);image.raycastTarget=false;image.preserveAspect=true;
                    var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=Vector2.one*.5f;
                    rect.sizeDelta=new Vector2(30,30);rect.anchoredPosition=new Vector2(16,-15-i*body.fontSize*body.lineSpacing*3);
                    resultStatusIcons[i]=image;
                }
            }
            for(int i=0;i<2;i++) {
                resultStatusIcons[i].sprite=art.Food((i==0?result.FoodMatches:result.DeliveryReasons.Count==0)?"success":"failure");
                resultStatusIcons[i].gameObject.SetActive(!showingResultDetails);
            }
        }
        void ToggleResultDetails()
        {
            if(SchoolDelivery){showingResultDetails=!showingResultDetails;RefreshResultContent();return;}
            showingResultDetails=!showingResultDetails;
            body.text=showingResultDetails?DeliveryResultDisplay.Sections(presentedResult):DeliveryResultDisplay.Summary(presentedResult);
            if(resultScrollHint!=null)
                resultScrollHint.gameObject.SetActive(showingResultDetails && body.preferredHeight>resultScroll.viewport.rect.height);
            body.rectTransform.sizeDelta=new Vector2(body.rectTransform.sizeDelta.x,Mathf.Max(resultScroll.viewport.rect.height,body.preferredHeight+12));
            resultScroll.verticalNormalizedPosition=1;SetResultDetailLabel(showingResultDetails?"요약 보기":"상세 보기");ShowResultStatusIcons(presentedResult);
        }
        public void SetPortraitFrame(Sprite sprite) { if (portraitReaction) customerPortrait.sprite = sprite; }
        public void ShowCustomerResponse(string response)
        {
            if(string.IsNullOrWhiteSpace(response)){speechText.text="";speech.gameObject.SetActive(false);return;}
            speechText.text=DeliveryReadableStyle.DisplayText(response);speech.gameObject.SetActive(true);
            // 긴 대사를 읽을 수 있도록 장식 띠 대신 여백 있는 말풍선으로 표시한다.
            var image=speech.GetComponent<Image>();image.sprite=null;image.color=new Color(1,.97f,.86f);
            var outline=speech.GetComponent<Outline>();if(outline==null)outline=speech.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color(.25f,.12f,.05f);outline.effectDistance=new Vector2(3,-3);
            speechText.color=new Color(.20f,.09f,.04f);
        }
        /// <summary>튜토리얼 결과 표시 담당: 실제 판정 두 구역과 다음 행동을 기존 상세 스크롤/고정 안내 칸에 표시한다.
        /// null 판정은 확인하지 않음이며 음식·보상·재시도 상태를 변경하지 않는다.</summary>
        public void ShowDeliveryOutcome(DeliveryResult result,string nextAction)
        {
            if(SchoolDelivery){ShowSchoolDeliveryOutcome(result,nextAction);return;}
            if(resultStatusIcons!=null)foreach(var icon in resultStatusIcons)icon.gameObject.SetActive(false);
            resultDetails.gameObject.SetActive(false);
            body.text=DeliveryResultDisplay.Sections(result);body.gameObject.SetActive(true);resultScroll.gameObject.SetActive(true);
            body.rectTransform.sizeDelta=new Vector2(body.rectTransform.sizeDelta.x,Mathf.Max(resultScroll.viewport.rect.height,body.preferredHeight+12));
            message.text=nextAction ?? "";resultScroll.verticalNormalizedPosition=1;
        }
        public void AllowResultAcknowledge() { primary.interactable = true; }
        internal void ShowEarlyClearChoice(Action finish, bool capturePending)
        {
            var primaryRect = (RectTransform)primary.transform;
            var row = primaryRect.anchoredPosition;
            var size = new Vector2((primaryRect.rect.width - 10) / 2, primaryRect.rect.height);
            var offset = Vector2.right * (size.x + 10) * .5f;
            primaryRect.anchoredPosition = row + offset;
            primaryRect.sizeDelta = size;
            ResultRect((RectTransform)secondary.transform, row - offset, size, Vector2.one * .5f);
            DeliverySharedArtwork.Button(secondary, true);
            secondaryLabel.text = capturePending ? "직원 잡고 종료" : "여기서 클리어";
            secondary.onClick.AddListener(() => finish());
            secondary.interactable = true;
            secondary.gameObject.SetActive(true);
            primaryLabel.text = "계속 배달";
        }
        internal void ShowNextDeliveryShortcut() =>
            nextDeliveryShortcut = DeliverySharedArtwork.ShowNextDeliveryShortcut(primary, primaryLabel);

        public void ShowReturn()
        {
            Base("배달 완료", ""); resultLayout = true;
            speech.gameObject.SetActive(false); customerPortrait.gameObject.SetActive(false);
            resultDetails.gameObject.SetActive(false);
            Buttons("가게로 돌아가기", controller.ReturnToShop, "", () => {});
            if(assetPack!=null) PackWindow(assetPack.resultPanel,assetPack.returning,null);
            secondary.gameObject.SetActive(false); close.gameObject.SetActive(false);
        }
        /// <summary>튜토리얼 결과 확인 뒤 호출. 성공은 스테이지 선택, 실패는 같은 연습 재도전으로 표시한다.
        /// 기존 결과 창/버튼을 재사용하며 주문·돈은 변경하지 않는다.</summary>
        public void ShowTutorialContinue(bool passed)
        {
            ShowReturn();
            ApplyResultLayout();
            ShowDeliveryOutcome(controller.LastResult,passed?"튜토리얼을 완료했습니다. 스테이지를 선택하세요.":"주문에 맞게 음식을 다시 준비해 주세요.");
            primary.transition=Selectable.Transition.ColorTint;
            primary.image.sprite=null;primary.image.overrideSprite=null;
            primary.image.color=new Color(1f,.92f,.7f);
            primaryLabel.gameObject.SetActive(true);
            primaryLabel.text=passed?"스테이지 선택하기":"튜토리얼 다시 하기";
            UseResultButtonArtwork();
            primaryLabel.rectTransform.anchorMin=Vector2.zero;primaryLabel.rectTransform.anchorMax=Vector2.one;
            primaryLabel.rectTransform.offsetMin=new Vector2(12,3);primaryLabel.rectTransform.offsetMax=new Vector2(-12,-3);
        }
        void UseResultButtonArtwork()
        {
            var frame=primary.transform.Find("PixelFrame");if(frame!=null)frame.gameObject.SetActive(false);
            primary.image.enabled=true;
            primary.targetGraphic=primary.image;
            // 회색 창 안의 확인 버튼은 가방·전달 확인 창과 같은 금색 공용 버튼을 쓴다.
            primary.image.material=null;
            primary.image.sprite=art.button;primary.image.overrideSprite=null;primary.image.type=Image.Type.Sliced;primary.image.color=Color.white;
            primary.transition=Selectable.Transition.SpriteSwap;
            primary.spriteState=new SpriteState {highlightedSprite=art.highlightedButton,selectedSprite=art.highlightedButton,pressedSprite=art.pressedButton,disabledSprite=art.button};
            DeliveryReadableStyle.TextStyle(primaryLabel,20,true);primaryLabel.gameObject.SetActive(true);primaryLabel.alignment=TextAnchor.MiddleCenter;
            primaryLabel.rectTransform.anchorMin=Vector2.zero;primaryLabel.rectTransform.anchorMax=Vector2.one;
            primaryLabel.rectTransform.offsetMin=new Vector2(12,3);primaryLabel.rectTransform.offsetMax=new Vector2(-12,-3);
        }
        void LayoutReceiptArtwork()
        {
            if(assetPack==null)return;
            var background=receiptPanel.GetComponent<Image>();background.sprite=assetPack.listPanel;background.preserveAspect=true;
            DeliveryAssetLayout.Place(receiptCount.rectTransform,background,new Rect(145,300,770,70));
            DeliveryReadableStyle.TextStyle(receiptCount,20);receiptCount.alignment=TextAnchor.MiddleCenter;
            DeliveryAssetLayout.Place(receiptList.transform as RectTransform,background,new Rect(145,415,770,855));
            if(receiptRowsContent==null) {
                receiptRows=receiptList.GetComponentsInChildren<Button>(true);
                receiptRowsContent=DeliveryAssetLayout.Container(receiptList.transform,"ReceiptRowsContent");
                foreach(var entry in receiptRows)entry.transform.SetParent(receiptRowsContent,false);
                DeliveryAssetLayout.Scroll(receiptList.transform as RectTransform,receiptRowsContent);
            }
            receiptRowsContent.anchorMin=receiptRowsContent.anchorMax=receiptRowsContent.pivot=new Vector2(.5f,1);
            float width=((RectTransform)receiptList.transform).rect.width;
            int row=0;
            foreach(var entry in receiptRows) {
                if(!entry.gameObject.activeSelf)continue;
                var rect=entry.transform as RectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
                // 원본 항목 버튼의 종횡비를 유지하고, 왼쪽 영수증 그림/오른쪽 화살표는 텍스트에서 제외한다.
                float height=width*assetPack.listItem.normal.rect.height/assetPack.listItem.normal.rect.width;
                rect.sizeDelta=new Vector2(width,height);rect.anchoredPosition=new Vector2(0,-row*(height+16));row++;
                var label=entry.GetComponentInChildren<Text>(true);
                if(label!=null){DeliveryReadableStyle.TextStyle(label,18);label.alignment=TextAnchor.MiddleLeft;label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=new Vector2(width*.18f,6);label.rectTransform.offsetMax=new Vector2(-width*.12f,-6);}
            }
            float rowHeight=width*assetPack.listItem.normal.rect.height/assetPack.listItem.normal.rect.width+16;
            receiptRowsContent.sizeDelta=new Vector2(width,Mathf.Max(((RectTransform)receiptList.transform).rect.height,row*rowHeight));
            bool detail=receiptImage.gameObject.activeSelf;
            if(detail) {
                receipt.LayoutArtwork(receiptImage);
                DeliveryAssetLayout.Place(receiptClose.transform as RectTransform,receiptImage,new Rect(875,80,65,65));
            } else DeliveryAssetLayout.Place(receiptClose.transform as RectTransform,background,new Rect(902,84,58,58));
        }
        void PackWindow(Sprite panel, DeliveryAssetPack.ButtonArt first, DeliveryAssetPack.ButtonArt second)
        {
            // 계속하기에서 쓴 코드형 테두리를 원화 버튼으로 돌아갈 때 숨긴다.
            foreach(var button in new[]{primary,secondary}) {
                var frame=button.transform.Find("PixelFrame");if(frame!=null)frame.gameObject.SetActive(false);
                button.GetComponent<Image>().enabled=true;button.targetGraphic=button.GetComponent<Image>();
            }
            var background=window.GetComponent<Image>();
            background.sprite=panel;
            if (GuidedTutorial)
            {
                background.type=Image.Type.Simple;
                background.preserveAspect=true;
            }
            // 가방·전달 확인·결과 창은 튜토리얼과 1~5스테이지 모두 같은 회색 두꺼운 테두리로 표시한다.
            DeliverySharedArtwork.MuteTutorialPanel(background);
            title.color=new Color(.20f,.09f,.04f);
            primaryLabel.gameObject.SetActive(false); secondaryLabel.gameObject.SetActive(false);
            first.Apply(primary);
            ((RectTransform)primary.transform).anchoredPosition=new Vector2(second==null?0:84,-198);
            ((RectTransform)primary.transform).sizeDelta=new Vector2(second==null?310:160,52);
            secondary.gameObject.SetActive(second!=null);
            if(second!=null) { second.Apply(secondary); ((RectTransform)secondary.transform).anchoredPosition=new Vector2(-84,-198); ((RectTransform)secondary.transform).sizeDelta=new Vector2(160,52); }
        }
        /// <summary>입력 담당: 현재 메뉴의 눌린 숫자(1~3), 해제 시 0. 그림 상태만 바꾸며 행동·소비는 호출하지 않는다.</summary>
        public void SetMenuKeyboardState(int slot)
        {
            if(assetPack==null || !(actionArea.activeInHierarchy || SchoolDelivery && schoolMethods!=null && schoolMethods.gameObject.activeInHierarchy)) return;
            bool inside=controller.CustomerState==DeliveryCustomerState.Inside;
            Button target=slot==1?(inside?actionButtons[1]:actionButtons[3]):slot==2 && inside?actionButtons[0]:slot==3 && inside?actionButtons[2]:null;
            if(SchoolDelivery)target=slot==1?schoolKnock:slot==2?schoolQuiet:slot==3 && schoolHand.gameObject.activeSelf?schoolHand:null;
            if(target==keyboardPressedButton) return;
            var events=EventSystem.current;
            if(events==null) return;
            var pointer=new PointerEventData(events) {button=PointerEventData.InputButton.Left};
            if(keyboardPressedButton!=null) keyboardPressedButton.OnPointerUp(pointer);
            keyboardPressedButton=target;
            if(target!=null) target.OnPointerDown(pointer);
        }
        Vector2 WorldPoint(Vector3 position)
        {
            var canvas = GetComponent<Canvas>(); Vector2 point;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                RectTransformUtility.WorldToScreenPoint(Camera.main, position), canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out point);
            return point;
        }
        Vector2 FitBesidePlayer(RectTransform rect, Rect area)
        {
            Vector2 playerPoint = WorldPoint(controller.Player.position + Vector3.up * .6f);
            float scale = Mathf.Min(1, (area.width - 24) / rect.rect.width, (area.height - 190) / rect.rect.height);
            rect.localScale = Vector3.one * Mathf.Max(.3f, scale);
            var half = rect.rect.size * rect.localScale.x * .5f;
            float gap = 58;
            float rightEdge = playerPoint.x + gap;
            var doorPoint=WorldPoint(controller.Doorstep.position);
            if(doorPoint.x>=playerPoint.x) rightEdge=Mathf.Max(rightEdge,doorPoint.x+60);
            if(controller.CustomerState==DeliveryCustomerState.Available) {
                var npcPoint=WorldPoint(controller.Customer.position+Vector3.up);
                if(npcPoint.x>=playerPoint.x) rightEdge=Mathf.Max(rightEdge,npcPoint.x+60);
            }
            float x = rightEdge + half.x; // 기본은 오른쪽, 가능하면 현관/고객 표현 너머에 둔다.
            if (x + half.x > area.xMax - 12) x = playerPoint.x - half.x - gap;
            // 나온 고객을 가릴 때에는 왼쪽 여유 공간을 사용한다.
            if (controller.CustomerState == DeliveryCustomerState.Available) {
                Vector2 npc = WorldPoint(controller.Customer.position + Vector3.up);
                if (Mathf.Abs(npc.x-x) < half.x+45 && playerPoint.x-half.x*2-gap >= area.xMin+12) x=playerPoint.x-half.x-gap;
            }
            return new Vector2(Mathf.Clamp(x, area.xMin + half.x + 12, area.xMax - half.x - 12),
                Mathf.Clamp(playerPoint.y + 30, area.yMin + half.y + 12, ReservedTop(area) - half.y));
        }
        void LateUpdate()
        {
            if (hoverPending && Time.unscaledTime >= hideAt) HideTooltip();
            if (session != null && bagArea.activeInHierarchy && displayedRevision != session.Revision) RefreshBags();
            if (tooltip.activeSelf && session != null && session.ReadBag(hoveredId) == null) HideTooltip();
            if (selectedId != null && session != null && session.ReadBag(selectedId) == null) Highlight(null);
            if (controller == null) return;
            if (handoffIcon.gameObject.activeSelf) UpdateHandoffPosition();
            if (receiptHudLabel != null) receiptHudLabel.text = "영수증";
            if (receiptOrderBadge != null) receiptOrderBadge.text = controller.PendingOrderCount.ToString();
            var area = ((RectTransform)transform).rect;
            LayoutFixedHud(area);
            if(controller is Stage1DeliveryController stage1)stage1.LayoutOrderContext();
            if(GuidedTutorial)DeliveryUiLayout.PositionDeliveryGuide(true);
            LayoutReceiptArtwork();
            ((RectTransform)skip.transform).anchoredPosition = new Vector2(0, area.yMin + 42);
            var r = window.GetComponent<RectTransform>();
            bool choosingBag = window.activeSelf && bagArea.activeInHierarchy;
            System.Collections.Generic.List<Rect> doorwaySpace = null;
            if (choosingBag)
            {
                var root = (RectTransform)transform;
                doorwaySpace = new System.Collections.Generic.List<Rect>();
                if (firstPerson != null && firstPerson.IsOpen)
                    firstPerson.ReserveBagPreviewSpace(doorwaySpace, root);
                else ReserveWorldDeliverySpace(doorwaySpace);
                DeliveryUiLayout.PlaceBagStack(r, flowHud?.ordersPanel.transform as RectTransform, root, doorwaySpace);
            }
            else
            {
                float scale = Mathf.Min(1, (area.width - 32) / r.rect.width, (area.height - 124) / r.rect.height);
                if (window.activeSelf && controller is Stage1DeliveryController { ParkDeliveryUiFocused: true } &&
                    flowHud != null && flowHud.ordersPanel.transform is RectTransform orderPanel && DeliveryUiLayout.Visible(orderPanel))
                {
                    float heightBelowOrder = DeliveryUiLayout.Bounds(orderPanel, (RectTransform)transform).yMin - area.yMin - 32;
                    if (heightBelowOrder >= r.rect.height * .55f) scale = Mathf.Min(scale, heightBelowOrder / r.rect.height);
                }
                r.localScale = Vector3.one * Mathf.Max(.1f,scale);
                var lowerLeft = new Vector2(confirmationScrollLayout ? area.center.x : area.xMin+16+r.rect.width*r.localScale.x*.5f,area.yMin+16+r.rect.height*r.localScale.y*.5f);
                if (GuidedTutorial && resultLayout) SetCenter(r,lowerLeft);
                else PlacePanel(r,lowerLeft);
            }
            if(SchoolDelivery && schoolMethods!=null && schoolMethods.gameObject.activeSelf)LayoutFixedDeliveryMenu(schoolMethods,area,schoolLayout:true);
            if (actionArea.activeSelf) {
                var menu=(RectTransform)actionArea.transform;
                bool firstPersonOpen=firstPerson!=null && firstPerson.IsOpen;
                if(firstPersonOpen || controller is Stage1DeliveryController { UsesParkInteraction: true }) {
                    LayoutFixedDeliveryMenu(menu,area,schoolLayout:false);
                    if(firstPersonOpen && firstPerson.stage3Art!=null && firstPerson.npc.gameObject.activeSelf && actionButtons[3].gameObject.activeSelf) {
                        var hand=(RectTransform)actionButtons[3].transform;
                        hand.anchoredPosition=((RectTransform)actionButtons[1].transform).anchoredPosition;
                        var face=firstPerson.Stage3FaceBounds((RectTransform)transform);
                        var button=DeliveryUiLayout.Bounds(hand,(RectTransform)transform);
                        if(button.Overlaps(face))hand.anchoredPosition+=Vector2.up*((face.yMin-12-button.yMax)/menu.localScale.y);
                    }
                    else if (controller is Stage1DeliveryController { UsesParkInteraction: true } && actionButtons[3].gameObject.activeSelf)
                        FitParkDirectHandButton(menu, area);
                } else menu.anchoredPosition = FitBesidePlayer(menu, area);
            }
            if(prompt.activeSelf && !controller.CanStartInteraction)prompt.SetActive(false);
            if(parkTargetMarker!=null)parkTargetMarker.gameObject.SetActive(false);
            if (prompt.activeSelf) {
                float promptHeight = SchoolDelivery ? 1.2f : controller is Stage1DeliveryController { UsesParkInteraction: true } ? 1.7f : 2.05f;
                Vector2 p = WorldPoint(controller.InteractionTarget.position + Vector3.up * promptHeight);
                if(SchoolDelivery)p.y+=38; // 같은 크기의 F/C 안내 두 줄이 캐릭터 머리를 가리지 않게 하단 위치를 유지한다.
                var promptRect=(RectTransform)prompt.transform;
                var root=(RectTransform)transform;
                var obstacles=DeliveryUiLayout.HudObstacles(root,promptRect);
                bool park=controller is Stage1DeliveryController { UsesParkInteraction: true };
                if(park && controller.InteractionTarget.TryGetComponent<SpriteRenderer>(out var resident))
                {
                    var head=WorldPoint(new Vector3(resident.bounds.center.x,resident.bounds.max.y,resident.bounds.center.z));
                    if(parkTargetMarker==null)
                    {
                        parkTargetMarker=DeliverySharedArtwork.Label(root,"ParkInteractionTarget","▼",Vector2.zero,new Vector2(32,30),24);
                        parkTargetMarker.color=new Color32(255,207,75,255);
                        parkTargetMarker.gameObject.AddComponent<Outline>().effectColor=new Color32(61,28,9,255);
                    }
                    parkTargetMarker.gameObject.SetActive(true);
                    SetCenter(parkTargetMarker.rectTransform,head+Vector2.up*17);
                    DeliveryUiLayout.Reserve(obstacles,parkTargetMarker.rectTransform,root,4);
                    foreach(var person in UnityEngine.Object.FindObjectsByType<Stage4ParkResident>(FindObjectsSortMode.None))
                        if(person.TryGetComponent<SpriteRenderer>(out var sprite) && sprite.enabled)
                        {
                            var min=WorldPoint(sprite.bounds.min)-Vector2.one*10;
                            var max=WorldPoint(sprite.bounds.max)+Vector2.one*10;
                            obstacles.Add(Rect.MinMaxRect(min.x,min.y,max.x,max.y));
                        }
                    p=head+Vector2.up*(promptRect.rect.height*.5f+40);
                }
                SetCenter(promptRect,DeliveryUiLayout.Place(area,promptRect.rect.size,p,obstacles,!park));
            }
            var tr = tooltip.GetComponent<RectTransform>();
            var contentsBackground = tooltip.GetComponent<Image>();
            bool contentsFits = true;
            if (tooltip.activeSelf && choosingBag)
            {
                var root = (RectTransform)transform;
                var obstacles = DeliveryUiLayout.HudObstacles(root, tr, includeGuide:true);
                obstacles.AddRange(doorwaySpace);
                contentsFits = DeliveryUiLayout.PlaceBagContents(contentsBackground, r, root, obstacles);
            }
            else
            {
                const float contentsWidth=400;
                tr.sizeDelta = assetPack!=null?new Vector2(contentsWidth,contentsWidth*assetPack.contentsPanel.rect.height/assetPack.contentsPanel.rect.width):new Vector2(245,390);
                tr.localScale = Vector3.one * Mathf.Min(1,(area.height-32)/tr.rect.height,(area.width-32)/tr.rect.width);
                PlacePanel(tr,new Vector2(area.xMax-16-tr.rect.width*tr.localScale.x*.5f,area.yMin+16+tr.rect.height*tr.localScale.x*.5f));
            }
            if(assetPack!=null && tooltip.activeSelf && contentsFits) {
                DeliveryReadableStyle.TextStyle(contentsTitle,18,true);contentsTitle.alignment=TextAnchor.MiddleCenter;
                DeliveryAssetLayout.Place(contentsTitle.rectTransform,contentsBackground,new Rect(128,278,805,72));
                if (choosingBag) contents.LayoutPreviewArtwork(contentsBackground);
                else contents.LayoutArtwork(contentsBackground);
            }
            var rr = receiptPanel.GetComponent<RectTransform>();
            float rs = Mathf.Min(1, (area.height - 100) / 740f, (area.width - 32) / 470f);
            rr.localScale = Vector3.one * rs;
            PlacePanel(rr,new Vector2(area.xMin+16+rr.rect.width*rs*.5f,area.yMin+16+rr.rect.height*rs*.5f));
            if (speech.gameObject.activeSelf && controller.Customer != null) {
                float safeTop=ReservedTop(area);
                speech.sizeDelta=new Vector2(Mathf.Min(speechMaxWidth,area.width-32),80);
                speechText.rectTransform.anchorMin=Vector2.zero;speechText.rectTransform.anchorMax=Vector2.one;
                speechText.rectTransform.offsetMin=speechPadding;speechText.rectTransform.offsetMax=-speechPadding;
                speechText.horizontalOverflow=HorizontalWrapMode.Wrap;speechText.verticalOverflow=VerticalWrapMode.Truncate;
                speechText.resizeTextForBestFit=true;speechText.resizeTextMinSize=12;speechText.resizeTextMaxSize=20;
                float maxHeight=Mathf.Max(24,safeTop-area.yMin-24);
                speech.sizeDelta=new Vector2(speech.sizeDelta.x,Mathf.Min(maxHeight,Mathf.Max(80,speechText.preferredHeight+speechPadding.y*2)));
                var half=speech.rect.size*.5f;
                Vector2 p = WorldPoint((portraitReaction ? controller.Doorstep.position : controller.Customer.position) + Vector3.up * 2.2f);
                speech.anchoredPosition = new Vector2(Mathf.Clamp(p.x, area.xMin + half.x+12, area.xMax-half.x-12),Mathf.Clamp(p.y,area.yMin+half.y+12,safeTop-half.y));
                // 결과 창과 NPC 대사는 별도 영역을 사용한다. 좁은 화면은 결과 위에 대사를 쌓는다.
                if(window.activeSelf && resultRects.Count>0) {
                    var resultRect=new Rect(r.anchoredPosition-r.rect.size*r.localScale.x*.5f,r.rect.size*r.localScale.x);
                    var bubbleRect=new Rect(speech.anchoredPosition-half,speech.rect.size);
                    if(resultRect.Overlaps(bubbleRect)) {
                        if(resultRect.xMax+speech.rect.width+24<=area.xMax)
                            speech.anchoredPosition=new Vector2(Mathf.Max(speech.anchoredPosition.x,resultRect.xMax+half.x+12),speech.anchoredPosition.y);
                        else if(resultRect.yMax+speech.rect.height+12<=safeTop)
                            speech.anchoredPosition=new Vector2(speech.anchoredPosition.x,resultRect.yMax+half.y+12);
                    }
                }
            }
            DeliveryUiLayout.LayoutResidentialFirstPerson(this);
        }
        void LayoutFixedHud(Rect area)
        {
            if(flowHud==null)flowHud=UnityEngine.Object.FindFirstObjectByType<Stage1HUD>();
            float top=16;
            var receiptRect=(RectTransform)receiptButton.transform;
            receiptRect.anchorMin=receiptRect.anchorMax=receiptRect.pivot=new Vector2(0,1);
            receiptRect.anchoredPosition=new Vector2(16,-top);
            if(flowHud!=null && DeliveryUiLayout.Visible(flowHud.HeaderRect)) {
                var root=(RectTransform)transform;
                Rect header=DeliveryUiLayout.Bounds(flowHud.HeaderRect,root);
                Rect receiptBounds=DeliveryUiLayout.Bounds(receiptRect,root);
                if(header.Overlaps(receiptBounds))
                    receiptRect.anchoredPosition=new Vector2(16,-Mathf.Max(top,area.yMax-header.yMin+12));
            }

        }
        void FitParkDirectHandButton(RectTransform menu, Rect area)
        {
            var root = (RectTransform)transform;
            var hand = (RectTransform)actionButtons[3].transform;
            hand.anchoredPosition = ((RectTransform)actionButtons[1].transform).anchoredPosition;
            var obstacles = DeliveryUiLayout.HudObstacles(root, menu);
            if (flowHud != null && flowHud.navigation != null)
                DeliveryUiLayout.Reserve(obstacles, flowHud.navigation.transform as RectTransform, root);
            Rect current = DeliveryUiLayout.Bounds(hand, root);
            Vector2 preferred = current.center;
            if (firstPerson != null && firstPerson.IsOpen && firstPerson.IsParkView)
            {
                var portrait = firstPerson.ParkBodyBounds(root);
                preferred = new Vector2(portrait.center.x, portrait.yMin - current.height * .5f - 14);
                DeliveryUiLayout.Reserve(obstacles, menuClose.transform as RectTransform, root, 8);
                portrait.min -= Vector2.one * 12;
                portrait.max += Vector2.one * 12;
                obstacles.Add(portrait);
            }
            else
            {
                foreach (var target in new[] { controller.Player, controller.Customer })
                {
                    if (target == null || !target.TryGetComponent<SpriteRenderer>(out var body) || !body.enabled) continue;
                    Vector2 min = WorldPoint(body.bounds.min) - Vector2.one * 12;
                    Vector2 max = WorldPoint(body.bounds.max) + Vector2.one * 12;
                    obstacles.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
                }
            }
            Vector2 center = DeliveryUiLayout.Place(area, current.size, preferred, obstacles);
            hand.anchoredPosition += (center - current.center) / menu.localScale.y;
        }

        void LayoutFixedDeliveryMenu(RectTransform menu,Rect area,bool schoolLayout)
        {
            float scale=Mathf.Min(1,area.width/1280f,area.height/720f);
            menu.localScale=Vector3.one*scale;
            menu.anchoredPosition=new Vector2(area.width*.32f,(schoolLayout || firstPerson?.animationPack!=null?-190:-175)*scale+
                (firstPerson?.motionPack!=null && firstPerson.motionPack.continuousV41?firstPerson.composition.anchoredPosition.y:0));
        }
        static void SetCenter(RectTransform rect,Vector2 center)
        {
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=center;
        }
        void PlacePanel(RectTransform rect,Vector2 preferred)
        {
            if(!DeliveryUiLayout.Visible(rect))return;
            var root=(RectTransform)transform;
            var obstacles=DeliveryUiLayout.HudObstacles(root,rect,true);
            if(firstPerson!=null && firstPerson.IsOpen && DeliveryUiLayout.Visible(firstPerson.npc.rectTransform))
            {
                Rect portrait;
                if(firstPerson.IsParkView)portrait=firstPerson.ParkBodyBounds(root);
                else if(firstPerson.stage3Art!=null)portrait=firstPerson.Stage3FaceBounds(root);
                else
                {
                    portrait=DeliveryUiLayout.ImageBounds(firstPerson.npc,root);
                    portrait.yMin=portrait.yMax-portrait.height*.5f;
                }
                portrait.min-=Vector2.one*16;
                portrait.max+=Vector2.one*16;
                obstacles.Add(portrait);
            }
            SetCenter(rect,DeliveryUiLayout.Place(root.rect,Vector2.Scale(rect.rect.size,rect.localScale),preferred,obstacles));
        }
        void ReserveWorldDeliverySpace(System.Collections.Generic.List<Rect> obstacles)
        {
            if (controller.CustomerState == DeliveryCustomerState.Available && controller.Customer != null &&
                controller.Customer.TryGetComponent<SpriteRenderer>(out var resident) && resident.enabled)
            {
                Vector2 min = WorldPoint(resident.bounds.min);
                Vector2 max = WorldPoint(resident.bounds.max);
                DeliveryUiLayout.ReserveBounds(obstacles, Rect.MinMaxRect(min.x,min.y,max.x,max.y));
            }
        }
        float ReservedTop(Rect area)
        {
            float top=area.yMax-overlayGap;
            if(flowHud==null)flowHud=UnityEngine.Object.FindFirstObjectByType<Stage1HUD>();
            if(flowHud!=null)Reserve(flowHud.TimerRect,ref top);
            if(controller is Stage1DeliveryController stage1 && stage1.selectedReceiptLabel!=null)
                Reserve(stage1.selectedReceiptLabel.rectTransform,ref top);
            Reserve(receiptButton.transform as RectTransform,ref top);
            return top;
        }
        void Reserve(RectTransform target,ref float top)
        {
            if(!DeliveryUiLayout.Visible(target))return;
            var source=target.GetComponentInParent<Canvas>();if(source!=null && !source.enabled)return;
            var destination=GetComponent<Canvas>();
            Camera from=source!=null && source.renderMode!=RenderMode.ScreenSpaceOverlay?source.worldCamera:null;
            Camera to=destination.renderMode!=RenderMode.ScreenSpaceOverlay?destination.worldCamera:null;
            target.GetWorldCorners(overlayCorners);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,RectTransformUtility.WorldToScreenPoint(from,overlayCorners[0]),to,out var lower);
            top=Mathf.Min(top,lower.y-overlayGap);
        }
        void ApplySchoolResultLayout()
        {
            oldBodyFont=body.fontSize;oldTitleFont=title.fontSize;oldPrimaryFont=primaryLabel.fontSize;oldBodyFit=body.resizeTextForBestFit;oldBodyAlignment=body.alignment;
            oldBodyLineSpacing=body.lineSpacing;oldMessageFont=message.fontSize;oldMessageAlignment=message.alignment;
            var frame=window.transform.Find("CasualFrame");if(frame!=null)frame.gameObject.SetActive(false);
            var background=window.GetComponent<Image>();background.enabled=true;background.sprite=assetPack!=null?assetPack.resultPanel:art.result;background.type=Image.Type.Simple;background.preserveAspect=true;background.color=Color.white;
            DeliverySharedArtwork.MuteTutorialPanel(background);
            ResultRect((RectTransform)window.transform,Vector2.zero,new Vector2(460,460*background.sprite.rect.height/background.sprite.rect.width),new Vector2(.5f,.5f));
            ResultRect(title.rectTransform,new Vector2(0,224),new Vector2(388,44),new Vector2(.5f,.5f));title.fontSize=30;title.text="배달 결과";
            ResultRect(resultIcon.rectTransform,new Vector2(-184,224),new Vector2(28,28),new Vector2(.5f,.5f));resultIcon.gameObject.SetActive(false);
            ResultRect((RectTransform)resultScroll.transform,new Vector2(0,178),new Vector2(396,304),new Vector2(.5f,1));
            ResultRect(body.rectTransform,Vector2.zero,new Vector2(396,304),new Vector2(0,1));body.rectTransform.anchorMin=body.rectTransform.anchorMax=new Vector2(0,1);
            body.fontSize=22;body.resizeTextForBestFit=false;body.alignment=TextAnchor.UpperLeft;body.color=new Color(.20f,.09f,.04f);
            body.supportRichText=true;body.lineSpacing=1.16f;
            ResultRect(message.rectTransform,new Vector2(0,-177),new Vector2(396,70),new Vector2(.5f,.5f));
            DeliveryReadableStyle.TextStyle(message,18);message.alignment=TextAnchor.MiddleLeft;message.gameObject.SetActive(true);
            ResultRect((RectTransform)primary.transform,new Vector2(0,-242),new Vector2(396,52),new Vector2(.5f,.5f));
            primary.transition=Selectable.Transition.ColorTint;primary.image.sprite=art.button;primary.image.overrideSprite=null;primary.image.color=Color.white;primary.image.preserveAspect=false;
            ResultRect(primaryLabel.rectTransform,Vector2.zero,new Vector2(330,44),new Vector2(.5f,.5f));primaryLabel.fontSize=24;
            ResultRect((RectTransform)resultDetails.transform,new Vector2(0,-174),new Vector2(150,38),Vector2.one*.5f);
            DeliverySharedArtwork.Button(resultDetails,true);
            detailsLabel=resultDetails.GetComponentInChildren<Text>(true);
            if(detailsLabel==null)detailsLabel=DeliverySharedArtwork.Label(resultDetails.transform,"ToggleLabel","상세 보기",Vector2.zero,new Vector2(144,34),20);
            DeliverySharedArtwork.Place(detailsLabel.rectTransform,Vector2.zero,new Vector2(144,34));detailsLabel.alignment=TextAnchor.MiddleCenter;
            primaryLabel.gameObject.SetActive(true);primaryLabel.text="확인";
            if(assetPack!=null) {
                DeliveryAssetLayout.Place((RectTransform)resultScroll.transform,background,new Rect(145,315,862,590));
                DeliveryAssetLayout.Place(message.rectTransform,background,new Rect(145,925,862,70));
                DeliveryAssetLayout.Place((RectTransform)resultDetails.transform,background,new Rect(386,1014,380,96));
                DeliveryAssetLayout.Place(primary.transform as RectTransform,background,new Rect(174,1145,806,84));
                title.gameObject.SetActive(false);
            }
            body.rectTransform.sizeDelta=new Vector2(((RectTransform)resultScroll.transform).rect.width-8,body.rectTransform.sizeDelta.y);
            UseResultButtonArtwork();
        }
        void ShowSchoolResult(DeliveryResult result, int remaining)
        {
            // 판정과 정산은 재실행하지 않고 Controller가 제공한 실제 정산만 읽는다.
            customerPortrait.gameObject.SetActive(false);
            presentedResult=result;showingResultDetails=false;
            message.text=controller is Stage1DeliveryController?(result.Success?"결과를 확인하고 다음 배달을 진행하세요.":"주문 처리가 끝났습니다. 결과를 확인하세요."):"결과를 확인해 주세요.";
            if(controller is Stage1DeliveryController && CookAndRun.Progression.GameFlowController.Instance!=null) {
                var state=CookAndRun.Progression.GameFlowController.Instance.Session;
                message.text=$"처리 {state.CompletedOrders} / 3건 · 성공 {state.AccurateOrders}";
            }
            primaryLabel.text="확인 · 다음 배달";
            RefreshResultContent();primary.interactable=controller.ReactionFinished;
        }
        void ShowSchoolDeliveryOutcome(DeliveryResult result,string nextAction)
        {
            presentedResult=result;showingResultDetails=false;
            message.text=nextAction ?? "";RefreshResultContent();
        }
        void EnsureResultSummary()
        {
            if(resultSummary!=null)return;
            resultSummary=new GameObject("ResultSummary",typeof(RectTransform));resultSummary.transform.SetParent(body.transform,false);
            var r=(RectTransform)resultSummary.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=Vector2.zero;r.sizeDelta=new Vector2(336,260);
            summaryFood=SummaryLabel("FoodStatus",38,0,296,30,22);
            summaryFoodHint=SummaryLabel("FoodHint",38,32,296,28,18);
            summaryDelivery=SummaryLabel("DeliveryStatus",38,68,296,30,22);
            summaryDeliveryHint=SummaryLabel("DeliveryHint",38,100,296,28,18);
            summaryMoney=SummaryLabel("Settlement",0,144,336,102,20);
            summaryFoodIcon=DeliverySharedArtwork.Picture(r,"FoodIcon",null,Vector2.zero,new Vector2(27,27));
            summaryDeliveryIcon=DeliverySharedArtwork.Picture(r,"DeliveryIcon",null,Vector2.zero,new Vector2(27,27));
            foreach(var icon in new[]{summaryFoodIcon,summaryDeliveryIcon}) {icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=icon.rectTransform.pivot=new Vector2(0,1);}
            summaryFoodIcon.rectTransform.anchoredPosition=new Vector2(0,-2);summaryDeliveryIcon.rectTransform.anchoredPosition=new Vector2(0,-70);
        }
        Text SummaryLabel(string name,float x,float y,float width,float height,int font)
        {
            var label=DeliverySharedArtwork.Label(resultSummary.transform,name,"",Vector2.zero,new Vector2(width,height),font);
            label.alignment=TextAnchor.UpperLeft;label.supportRichText=true;
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=label.rectTransform.pivot=new Vector2(0,1);label.rectTransform.anchoredPosition=new Vector2(x,-y);return label;
        }
        void RefreshResultContent()
        {
            EnsureResultSummary();body.gameObject.SetActive(true);resultScroll.gameObject.SetActive(true);
            resultSummary.SetActive(!showingResultDetails);resultDetails.gameObject.SetActive(true);resultDetails.transform.SetAsLastSibling();
            detailsLabel.text=showingResultDetails?"요약 보기":"상세 보기";
            body.text=showingResultDetails?DeliveryResultDisplay.Sections(presentedResult):"";
            if(!showingResultDetails) {
                bool foodOk=presentedResult!=null&&presentedResult.FoodMatches;
                bool deliveryOk=presentedResult!=null&&presentedResult.DeliveryReasons.Count==0&&presentedResult.PaymentReasons.Count==0;
                string status=presentedResult==null?"확인하지 않음":null;
                summaryFood.text="음식 — "+(status??(foodOk?"성공":"실패"));
                summaryDelivery.text="배달 조건 — "+(status??(deliveryOk?"성공":"실패"));
                summaryFoodHint.text=foodOk?"재료·수량이 맞아요":"재료·수량 확인";
                summaryDeliveryHint.text=deliveryOk?"요청한 방식으로 전달했어요":presentedResult?.PaymentReasons.Count>0?"결제·거스름돈 확인":"호출·전달 방법 확인";
                summaryFoodIcon.sprite=art.Food(foodOk?"success":"failure");summaryDeliveryIcon.sprite=art.Food(deliveryOk?"success":"failure");
                summaryFoodIcon.gameObject.SetActive(presentedResult!=null);summaryDeliveryIcon.gameObject.SetActive(presentedResult!=null);
                summaryMoney.text=controller.SettlementSummary;
            }
            float height=showingResultDetails?body.preferredHeight+12:144+summaryMoney.preferredHeight;
            body.rectTransform.sizeDelta=new Vector2(body.rectTransform.sizeDelta.x,Mathf.Max(resultScroll.viewport.rect.height,height));
            Canvas.ForceUpdateCanvases();resultScroll.verticalNormalizedPosition=1;
        }
    }
}
