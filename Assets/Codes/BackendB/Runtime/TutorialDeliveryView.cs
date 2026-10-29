using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace CookAndRun.Delivery
{
    /// <summary>편집 시점에 저장한 UI를 갱신. 데이터 판정/소비는 Controller만 담당한다.</summary>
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
        public Text menuStatus;
        public Text receiptHudLabel, receiptOrderBadge;
        public RectTransform minimapHud;
        public Image customerPortrait;
        public ScrollRect resultScroll;
        public bool IsReceiptOpen => receiptPanel.activeSelf;
        TutorialDeliveryController controller;
        DeliverySession session;
        DeliveryOrder order;
        DeliveryResult presentedResult;
        int page, displayedRevision;
        string selectedId, hoveredId;
        bool resultLayout, hoverPending, skipHandoff;
        float hideAt;
        bool resumeMenu, resumeWindow;
        Transform handoffDestination;
        Vector3 handoffStart;
        float handoffProgress;
        Vector2 handMenuPosition, doorMenuPosition;
        Sprite keyOne, keyTwo, keyThree;
        public void Bind(TutorialDeliveryController owner)
        {
            controller = owner; close.onClick.AddListener(controller.Close);
            receiptButton.onClick.AddListener(controller.OpenTravelReceipt);
            receiptEntry.onClick.AddListener(() => {
                receiptList.SetActive(false); receiptImage.gameObject.SetActive(true);
                receiptBack.gameObject.SetActive(true);
                receipt.Show(order);
            });
            receiptBack.onClick.AddListener(() => OpenReceiptList(order, controller.LastResult != null));
            receiptClose.onClick.AddListener(CloseReceipts);
            previousPage.onClick.AddListener(() => { page--; RefreshBags(); });
            nextPage.onClick.AddListener(() => { page++; RefreshBags(); });
            actionButtons[0].onClick.AddListener(() => controller.ActivateInteractionSlot(2));
            actionButtons[1].onClick.AddListener(() => controller.ActivateInteractionSlot(1));
            actionButtons[2].onClick.AddListener(() => controller.ActivateInteractionSlot(controller.CustomerState == DeliveryCustomerState.Inside ? 3 : 2));
            actionButtons[3].onClick.AddListener(() => controller.ActivateInteractionSlot(1));
            menuClose.onClick.AddListener(controller.Close);
            handMenuPosition = ((RectTransform)actionButtons[3].transform).anchoredPosition;
            doorMenuPosition = ((RectTransform)actionButtons[2].transform).anchoredPosition;
            keyOne = Keycap(actionButtons[1]).sprite;
            keyTwo = Keycap(actionButtons[0]).sprite;
            keyThree = Keycap(actionButtons[2]).sprite;
            skip.onClick.AddListener(() => skipHandoff = true);
            resultDetails.onClick.AddListener(() => ShowResult(presentedResult, controller.RemainingBags));
            contents.catalog = owner.data.ingredientCatalog;
        }
        void Base(string heading, string content)
        {
            resultLayout = false; window.SetActive(true); prompt.SetActive(false);
            bagArea.SetActive(false); actionArea.SetActive(false); HideTooltip();
            details.gameObject.SetActive(false); ingredientsButton.gameObject.SetActive(false);
            resultIcon.gameObject.SetActive(false); selectedBagIcon.gameObject.SetActive(false);
            foreach (var image in confirmationActions) image.gameObject.SetActive(false);
            title.text = heading; body.text = content; message.text = ""; count.text = "";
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
            CloseReceipts(); window.SetActive(false); HideTooltip(); prompt.SetActive(false);
            selectedBagIcon.gameObject.SetActive(false);
            actionArea.SetActive(false);
        }
        public void SetReceiptButton(bool value) { receiptButton.gameObject.SetActive(value); }
        public void SetPrompt(bool value) { prompt.SetActive(value); }
        public void CloseReceipts()
        {

            receiptPanel.SetActive(false); receipt.hint.gameObject.SetActive(false);
            if (resumeMenu) { actionArea.SetActive(true); resumeMenu = false; }
            if (resumeWindow) { window.SetActive(true); resumeWindow = false; }
        }
        public void OpenReceiptList(DeliveryOrder value, bool completed)
        {
            resumeMenu = resumeMenu || actionArea.activeSelf;
            resumeWindow = resumeWindow || window.activeSelf;
            actionArea.SetActive(false); window.SetActive(false); HideTooltip(); prompt.SetActive(false);
            order = value; receiptPanel.SetActive(true);
            receiptList.SetActive(true); receiptImage.gameObject.SetActive(false);
            receipt.hint.gameObject.SetActive(false); receiptBack.gameObject.SetActive(false);
            receiptEntryLabel.text = value.orderId + " · " + value.destinationId + (completed ? " · 완료" : " · 배달 중");
            receiptCount.text = "영수증 1 · 미완료 " + (completed ? "0" : "1");
        }
        public void ShowTravelReceipt(DeliveryOrder value) { OpenReceiptList(value, false); }
        /// <summary>기존 버튼만 재배치한다. 집 안은 1/2/3, 고객 등장 후는 1 직접 전달/2 문 앞이다.
        /// 키캡 Sprite는 저장된 노크/벨/문앞 버튼에서 재사용하며 새 UI나 에셋을 만들지 않는다.</summary>
        public void ShowInteractionMenu(DeliveryCustomerState state)
        {
            window.SetActive(false); HideTooltip(); selectedBagIcon.gameObject.SetActive(false);
            actionArea.SetActive(true); prompt.SetActive(false);
            bool inside = state == DeliveryCustomerState.Inside;
            actionButtons[0].gameObject.SetActive(inside); actionButtons[1].gameObject.SetActive(inside);
            actionButtons[2].gameObject.SetActive(true); actionButtons[3].gameObject.SetActive(!inside);
            ((RectTransform)actionButtons[3].transform).anchoredPosition = inside ? handMenuPosition : ((RectTransform)actionButtons[1].transform).anchoredPosition;
            ((RectTransform)actionButtons[2].transform).anchoredPosition = inside ? doorMenuPosition : handMenuPosition;
            Keycap(actionButtons[3]).sprite = keyOne;
            Keycap(actionButtons[2]).sprite = inside ? keyThree : keyTwo;
            menuStatus.text = inside ? "현관" : "고객";
            for (int i = 0; i < actionSelections.Length; i++) actionSelections[i].enabled = false;
        }
        static Image Keycap(Button button) => button.transform.Find("NumberKeycap").GetComponent<Image>();
        public void ShowBags(DeliverySession value, DeliveryOrder current, DeliveryAction plan)
        {
            session = value; order = current; page = 0; selectedId = null;
            CloseReceipts(); Base("배달 가방", "봉투와 행동을 선택하세요.");
            bagArea.SetActive(true);
            body.gameObject.SetActive(false); resultScroll.gameObject.SetActive(false);
            Buttons("전달 확인", controller.OpenConfirmation, "닫기", controller.Close);
            currentActions = plan; RefreshBags(); UpdateActions(plan);
        }
        void RefreshBags()
        {
            HideTooltip(); var ids = session.BagIds;
            displayedRevision = session.Revision;
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (ids.Length - 1) / slots.Length));
            for (int i = 0; i < slots.Length; i++) { int index = page * slots.Length + i; slots[i].Bind(this, index < ids.Length ? session.ReadBag(ids[index]) : null); }
            Highlight(selectedId); count.text = "남은 봉투 " + session.BagCount;
            previousPage.gameObject.SetActive(page > 0); nextPage.gameObject.SetActive((page + 1) * slots.Length < ids.Length);
        }
        public void SelectBag(string id) { controller.SelectBag(id); }
        public void Highlight(string id)
        {
            selectedId = id; foreach (var slot in slots) slot.selection.enabled = id != null && slot.BagId == id;
            selectedBagIcon.gameObject.SetActive(id != null);
            UpdateActions(currentActions);
        }
        DeliveryAction currentActions;
        public void ShowTooltip(Bag bag)
        {
            hoverPending = false; hoveredId = bag.id;
            tooltipText.text = bag.id;
            contentsTitle.text = bag.id + " · 구성품";
            contents.Show(bag.contents, true); tooltip.SetActive(true);
        }
        public void ScheduleTooltipHide() { hoverPending = true; hideAt = Time.unscaledTime + .15f; }
        public void KeepTooltip() { hoverPending = false; }
        public void HideTooltip() { tooltip.SetActive(false); hoverPending = false; hoveredId = null; }
        public void ScrollTooltip(PointerEventData e) { if (tooltip.activeSelf) contents.Scroll(e); }
        public void ShowActions(DeliveryAction plan) { UpdateActions(plan); }
        public void UpdateActions(DeliveryAction plan)
        {
            currentActions = plan;
            // 메뉴 포커스는 Button의 절제된 SpriteSwap 테두리다. 실행 기록을 큰 O로 표시하지 않는다.
            foreach (var selection in actionSelections) selection.enabled = false;
            if (!resultLayout) primary.interactable = selectedId != null && DeliverySession.ValidPlan(plan);
        }
        public void ShowConfirmation(Bag bag, DeliveryAction actions)
        {
            CloseReceipts(); Base("이대로 전달할까요?", bag.id + "\n" + DeliveryJudge.Describe(actions));
            selectedBagIcon.gameObject.SetActive(true);
            Buttons("전달 확정", controller.Confirm, "다시 선택", controller.OpenBag);
        }
        public void SetMessage(string value) { message.text = value; }
        public void BeginHandoff(DeliveryResult result)
        {
            presentedResult = result; selectedId = null; CloseReceipts(); HideTooltip();
            window.SetActive(false); selectedBagIcon.gameObject.SetActive(false);
            handoffIcon.gameObject.SetActive(true); skipHandoff = false;
            skip.gameObject.SetActive(true); resultDetails.gameObject.SetActive(false);
            actionArea.SetActive(false);
            speech.gameObject.SetActive(false); customerPortrait.gameObject.SetActive(false);
        }
        public IEnumerator AnimateHandoff(Transform destination)
        {
            handoffStart = controller.player.position + Vector3.up;
            handoffDestination = destination;
            float t = 0;
            while (t < .45f && !skipHandoff) {
                handoffProgress = Mathf.Clamp01(t / .45f); UpdateHandoffPosition();
                t += Time.unscaledDeltaTime; yield return null;
            }
            handoffProgress = 1; UpdateHandoffPosition();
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
        public void ShowReaction(DeliveryResult result, string response, bool portrait)
        {
            presentedResult = result; Base(result.Success ? "배달 성공" : "배달 실패", ""); resultLayout = true;
            portraitReaction = portrait; customerPortrait.gameObject.SetActive(portrait);
            speech.gameObject.SetActive(false); speechText.text = response;
            resultDetails.gameObject.SetActive(true);
            Buttons("반응 확인", controller.AcknowledgeResult, "", () => {});
            primary.interactable = false; secondary.gameObject.SetActive(false); close.gameObject.SetActive(false);
            title.color = result.Success ? new Color(.15f,.4f,.17f) : new Color(.65f,.14f,.1f);
        }
        public void ShowResult(DeliveryResult result, int remaining)
        {
            customerPortrait.gameObject.SetActive(false);
            body.text = result.Success ? "주문과 요청사항이 모두 일치합니다." : string.Join("\n", result.Reasons);
            body.gameObject.SetActive(true); resultScroll.gameObject.SetActive(true);
            body.rectTransform.sizeDelta = new Vector2(body.rectTransform.sizeDelta.x, Mathf.Max(130, body.preferredHeight));
            resultScroll.verticalNormalizedPosition = 1;
            primary.interactable = controller.ReactionFinished;
            resultDetails.gameObject.SetActive(false);
        }
        public void SetPortraitFrame(Sprite sprite) { if (portraitReaction) customerPortrait.sprite = sprite; }
        public void ShowCustomerResponse(string response) { speechText.text = response; speech.gameObject.SetActive(true); }
        public void AllowResultAcknowledge() { primary.interactable = true; }
        public void ShowReturn()
        {
            Base("배달 완료", ""); resultLayout = true;
            speech.gameObject.SetActive(false); customerPortrait.gameObject.SetActive(false);
            resultDetails.gameObject.SetActive(false);
            Buttons("가게로 돌아가기", controller.ReturnToShop, "", () => {});
            secondary.gameObject.SetActive(false); close.gameObject.SetActive(false);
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
            Vector2 playerPoint = WorldPoint(controller.player.position + Vector3.up * .6f);
            float scale = Mathf.Min(1, (area.width - 24) / rect.rect.width, (area.height - 190) / rect.rect.height);
            rect.localScale = Vector3.one * Mathf.Max(.3f, scale);
            var half = rect.rect.size * rect.localScale.x * .5f;
            float gap = 58;
            float rightEdge = playerPoint.x + gap;
            var doorPoint=WorldPoint(controller.doorstep.position);
            if(doorPoint.x>=playerPoint.x) rightEdge=Mathf.Max(rightEdge,doorPoint.x+60);
            if(controller.CustomerState==DeliveryCustomerState.Available) {
                var npcPoint=WorldPoint(controller.customer.position+Vector3.up);
                if(npcPoint.x>=playerPoint.x) rightEdge=Mathf.Max(rightEdge,npcPoint.x+60);
            }
            float x = rightEdge + half.x; // 기본은 오른쪽, 가능하면 현관/고객 표현 너머에 둔다.
            if (x + half.x > area.xMax - 12) x = playerPoint.x - half.x - gap;
            // 나온 고객을 가릴 때에는 왼쪽 여유 공간을 사용한다.
            if (controller.CustomerState == DeliveryCustomerState.Available) {
                Vector2 npc = WorldPoint(controller.customer.position + Vector3.up);
                if (Mathf.Abs(npc.x-x) < half.x+45 && playerPoint.x-half.x*2-gap >= area.xMin+12) x=playerPoint.x-half.x-gap;
            }
            return new Vector2(Mathf.Clamp(x, area.xMin + half.x + 12, area.xMax - half.x - 12),
                Mathf.Clamp(playerPoint.y + 30, area.yMin + half.y + 12, area.yMax - 175 - half.y));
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
            if (receiptOrderBadge != null) receiptOrderBadge.text = controller.LastResult == null ? "1" : "0";
            var area = ((RectTransform)transform).rect;
            ((RectTransform)skip.transform).anchoredPosition = new Vector2(0, area.yMin + 42);
            var r = window.GetComponent<RectTransform>();
            float scale = Mathf.Min(1, (area.width - 32) / 380f, (area.height - 240) / 390f);
            r.localScale = Vector3.one * Mathf.Max(.3f, scale);
            r.anchoredPosition = new Vector2(area.xMin + 16 + 190 * scale, area.yMin + 16 + 195 * scale);
            if (actionArea.activeSelf) ((RectTransform)actionArea.transform).anchoredPosition = FitBesidePlayer((RectTransform)actionArea.transform, area);
            if (prompt.activeSelf) {
                Vector2 p = WorldPoint(controller.player.position + Vector3.up * 2.2f);
                ((RectTransform)prompt.transform).anchoredPosition = new Vector2(Mathf.Clamp(p.x,area.xMin+170,area.xMax-170),Mathf.Clamp(p.y,area.yMin+45,area.yMax-245));
            }
            var tr = tooltip.GetComponent<RectTransform>();
            float w = Mathf.Min(245, Mathf.Max(190, area.width * .20f)); tr.sizeDelta = new Vector2(245, 390);
            tr.localScale = Vector3.one * (w / 245f);
            tr.anchoredPosition = new Vector2(-16, minimapHud != null ? -minimapHud.rect.height-30 : -225);
            var rr = receiptPanel.GetComponent<RectTransform>();
            float rs = Mathf.Min(1, (area.height - 100) / 740f, (area.width - 32) / 470f);
            rr.localScale = Vector3.one * rs;
            if (speech.gameObject.activeSelf && controller.customer != null) {
                Vector2 p = WorldPoint((portraitReaction ? controller.doorstep.position : controller.customer.position) + Vector3.up * 2.2f);
                speech.anchoredPosition = new Vector2(Mathf.Clamp(p.x, area.xMin + 165, area.xMax - 165), Mathf.Clamp(p.y, area.yMin + 50, area.yMax - 110));
            }
        }
    }
}
