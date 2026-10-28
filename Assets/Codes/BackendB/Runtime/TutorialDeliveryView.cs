using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>씬에 저장된 이미지 UI만 갱신. 판정·소비·이동 요청은 기존 Controller로 위임한다.</summary>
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
        TutorialDeliveryController controller;
        DeliverySession session;
        DeliveryOrder order;
        int page;
        string selectedId;
        bool resultLayout;
        void Awake()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 22);
            if (font != null) foreach (var text in GetComponentsInChildren<Text>(true)) text.font = font;
        }
        public void Bind(TutorialDeliveryController owner)
        {
            controller = owner; close.onClick.AddListener(controller.Close);
            receiptButton.onClick.AddListener(controller.OpenTravelReceipt);
            ingredientsButton.onClick.AddListener(() => { details.gameObject.SetActive(!details.gameObject.activeSelf); if (details.gameObject.activeSelf) details.Show(order.expected, false); });
            previousPage.onClick.AddListener(() => { page--; RefreshBags(); }); nextPage.onClick.AddListener(() => { page++; RefreshBags(); });
            for (int i = 0; i < actionButtons.Length; i++)
            { var action = (DeliveryAction)(1 << i); actionButtons[i].onClick.AddListener(() => controller.ToggleAction(action)); }
        }
        void Base(string heading, string content)
        {
            resultLayout = false;
            var rect = window.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(1180, 820);
            window.GetComponent<Image>().sprite = art.confirmation;
            receiptImage.gameObject.SetActive(true); receiptImage.rectTransform.anchoredPosition = new Vector2(-310, 10);
            title.rectTransform.anchoredPosition = new Vector2(0, 325); title.rectTransform.sizeDelta = new Vector2(1000, 52);
            body.rectTransform.anchoredPosition = new Vector2(270, 195); body.rectTransform.sizeDelta = new Vector2(540, 120);
            body.alignment = TextAnchor.UpperLeft;
            primary.GetComponent<RectTransform>().anchoredPosition = new Vector2(270, -365);
            count.rectTransform.anchoredPosition = new Vector2(270, -275);
            window.SetActive(true); prompt.SetActive(false); receiptButton.gameObject.SetActive(false);
            bagArea.SetActive(false); actionArea.SetActive(false); tooltip.SetActive(false); details.gameObject.SetActive(false);
            resultIcon.gameObject.SetActive(false); selectedBagIcon.gameObject.SetActive(false);
            foreach (var image in confirmationActions) image.gameObject.SetActive(false);
            ingredientsButton.gameObject.SetActive(true);
            title.text = heading; body.text = content; message.text = ""; count.text = "";
            previousPage.gameObject.SetActive(false); nextPage.gameObject.SetActive(false);
            primary.gameObject.SetActive(true); primary.interactable = true; secondary.gameObject.SetActive(true); close.gameObject.SetActive(true);
            primary.onClick.RemoveAllListeners(); secondary.onClick.RemoveAllListeners();
        }
        void Buttons(string first, Action onFirst, string second, Action onSecond)
        {
            primaryLabel.text = first; primary.onClick.AddListener(() => onFirst());
            secondaryLabel.text = second; secondary.onClick.AddListener(() => onSecond());
        }
        public void Hide()
        {
            receipt.SetRequestVisibility(false); window.SetActive(false); tooltip.SetActive(false); prompt.SetActive(false);
            receiptButton.gameObject.SetActive(controller == null || controller.LastResult == null);
        }
        public void SetReceiptButton(bool value) { receiptButton.gameObject.SetActive(value); }
        public void SetPrompt(bool value) { prompt.SetActive(value); }
        public void SetRequestVisibility(bool value)
        {
            if (receipt == null) return;
            bool showing = window.activeSelf && receiptImage.gameObject.activeSelf;
            receipt.SetRequestVisibility(value && !resultLayout && showing);
            receipt.hint.gameObject.SetActive(showing && !value);
        }
        public void ShowTravelReceipt(DeliveryOrder value)
        {
            order = value; Base("배달 영수증", "주문 음식과 재료를 확인할 수 있습니다.\n단가·세금의 — 표시는 데이터 미제공입니다.");
            receipt.Show(value, false); details.Show(value.expected, false); ingredientsButton.gameObject.SetActive(false);
            Buttons("닫기", controller.Close, "닫기", controller.Close); secondary.gameObject.SetActive(false);
        }
        public void ShowOrder(DeliveryOrder value)
        {
            order = value; Base("고객 주문 확인", "주문 음식과 요청사항을 확인하세요.\n단가·세금의 — 표시는 데이터 미제공입니다.");
            receipt.Show(value, controller.CanReadRequests); details.Show(value.expected, false);
            ingredientsButton.gameObject.SetActive(false); Buttons("배달 가방 열기", controller.OpenBag, "닫기", controller.Close);
        }
        public void ShowBags(DeliverySession value, DeliveryOrder current)
        {
            session = value; order = current; page = 0; selectedId = null;
            Base("배달 가방", ""); receipt.Show(current, controller.CanReadRequests);
            bagArea.SetActive(true); Buttons("행동 선택", controller.OpenActions, "취소", controller.Close); RefreshBags();
        }
        void RefreshBags()
        {
            HideTooltip(); var ids = session.BagIds;
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (ids.Length - 1) / slots.Length));
            for (int i = 0; i < slots.Length; i++) { int index = page * slots.Length + i; slots[i].Bind(this, index < ids.Length ? session.ReadBag(ids[index]) : null); }
            Highlight(selectedId); count.text = $"남은 봉투 {session.BagCount}개 · {page + 1}페이지";
            previousPage.gameObject.SetActive(page > 0); nextPage.gameObject.SetActive((page + 1) * slots.Length < ids.Length);
        }
        public void SelectBag(string id) { HideTooltip(); controller.SelectBag(id); }
        public void Highlight(string id) { selectedId = id; foreach (var slot in slots) slot.selection.enabled = id != null && slot.BagId == id; }
        public void ShowTooltip(Bag bag)
        {
            tooltipText.text = bag.id + "\n" + DeliveryJudge.Describe(bag.contents);
            if (contentsTitle != null) contentsTitle.text = bag.id + " · 실제 구성";
            contents.Show(bag.contents, true); tooltip.SetActive(true);
        }
        public void HideTooltip() { tooltip.SetActive(false); }
        public void ScrollTooltip(UnityEngine.EventSystems.PointerEventData e) { if (tooltip.activeSelf) contents.Scroll(e); }
        public void ShowActions(DeliveryAction plan)
        {
            Base("배달 행동 선택", "");
            receipt.Show(order, controller.CanReadRequests); actionArea.SetActive(true);
            for (int i = 0; i < actionLabels.Length; i++)
            { var a = (DeliveryAction)(1 << i); actionLabels[i].text = DeliveryJudge.ActionName(a); actionSelections[i].enabled = (plan & a) != 0; }
            Buttons("최종 확인", controller.OpenConfirmation, "봉투 다시 선택", controller.OpenBag); primary.interactable = DeliverySession.ValidPlan(plan);
        }
        public void ShowConfirmation(Bag bag, DeliveryAction actions)
        {
            Base("이대로 전달할까요?", bag.id + " · 실제 봉투 구성"); receipt.Show(order, controller.CanReadRequests);
            details.Show(bag.contents, true); ingredientsButton.gameObject.SetActive(false); selectedBagIcon.gameObject.SetActive(true);
            for (int i = 0; i < confirmationActions.Length; i++) confirmationActions[i].gameObject.SetActive((actions & (DeliveryAction)(1 << i)) != 0);
            Buttons("전달 확정", controller.Confirm, "취소 / 다시 선택", controller.OpenBag);
        }
        public void SetMessage(string value) { message.text = value; }
        public void ShowResult(DeliveryResult result, int remaining)
        {
            selectedId = null; if (session != null) RefreshBags();
            Base(result.Success ? "배달 성공" : "배달 실패", ""); resultLayout = true;
            window.GetComponent<Image>().sprite = art.result;
            var rect = window.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(560, 820);
            receiptImage.gameObject.SetActive(false); receipt.hint.gameObject.SetActive(false); ingredientsButton.gameObject.SetActive(false);
            title.rectTransform.sizeDelta = new Vector2(500, 52);
            body.rectTransform.anchoredPosition = new Vector2(0, 5); body.rectTransform.sizeDelta = new Vector2(450, 355);
            primary.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -365);
            count.rectTransform.anchoredPosition = new Vector2(0, -280);
            var food = result.Reasons.Where(r => r.StartsWith("음식") || r.Contains("재료")).ToArray();
            var requests = result.Reasons.Except(food).ToArray();
            body.text = result.Success ? "주문한 음식과 요청사항이 모두 일치합니다." :
                (food.Length > 0 ? "음식 확인\n" + string.Join("\n", food) + "\n\n" : "") + (requests.Length > 0 ? "요청사항 확인\n" + string.Join("\n", requests) : "");
            resultIcon.sprite = art.Food(result.Success ? "success" : "failure"); resultIcon.gameObject.SetActive(true);
            count.text = "남은 봉투 " + remaining + "개";
            Buttons("결과 확인", controller.AcknowledgeResult, "", () => { });
            secondary.gameObject.SetActive(false); close.gameObject.SetActive(false); primary.interactable = false;
        }
        public void AllowResultAcknowledge() { primary.interactable = true; }
        public void ShowReturn()
        {
            Base("배달 완료", "가게로 돌아갈 수 있습니다."); receiptImage.gameObject.SetActive(false); receipt.hint.gameObject.SetActive(false);
            ingredientsButton.gameObject.SetActive(false);
            Buttons("가게로 돌아가기", controller.ReturnToShop, "", () => { }); secondary.gameObject.SetActive(false); close.gameObject.SetActive(false);
        }
    }
}
