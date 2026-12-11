using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    // 각 배달 창의 현재 버튼만 훑는다. F는 클릭과 같은 콜백을 한 번 실행한다.
    internal sealed class DeliveryKeyboardFocus
    {
        Button focused;
        RectTransform marker;
        internal bool HasFocusWithin(Transform root) => focused != null && focused.transform.IsChildOf(root);

        internal void Clear()
        {
            focused = null;
            if (marker != null) marker.gameObject.SetActive(false);
        }

        internal void FollowSelection(Button button) => SetFocus(button, showMarker:false);

        internal bool Read(IEnumerable<Button> buttons, System.Predicate<Button> selectsBag = null)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || GameplayLoadingBridge.IsSystemMenuOpen) return false;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected != null && selected.GetComponentInParent<InputField>() != null) return false;
            Vector2 direction = new Vector2(
                (keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (keyboard.leftArrowKey.wasPressedThisFrame ? 1 : 0),
                (keyboard.upArrowKey.wasPressedThisFrame ? 1 : 0) - (keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0));
            bool activate = keyboard.fKey.wasPressedThisFrame;
            if (direction == Vector2.zero && !activate) return false;

            var available = new List<Button>();
            foreach (var button in buttons)
                if (button != null && button.isActiveAndEnabled && button.IsInteractable()) available.Add(button);
            if (available.Count == 0) { Clear(); return false; }
            Button previous = focused;
            if (!available.Contains(focused)) focused = available[0];
            if (direction != Vector2.zero)
            {
                Vector2 start = Center(focused);
                Button next = focused;
                float best = float.PositiveInfinity;
                direction.Normalize();
                foreach (var button in available)
                {
                    Vector2 delta = Center(button) - start;
                    float forward = Vector2.Dot(delta, direction);
                    if (forward <= 1) continue;
                    float sideways = (delta - direction * forward).magnitude;
                    float score = forward + sideways * 2;
                    if (score < best) { next = button; best = score; }
                }
                focused = next;
            }
            bool bag = selectsBag?.Invoke(focused) == true;
            SetFocus(focused, showMarker:!bag);
            if (activate || (bag && focused != previous)) focused.onClick.Invoke();
            return true;
        }

        static Vector2 Center(Button button)
        {
            var rect = (RectTransform)button.transform;
            return rect.TransformPoint(rect.rect.center);
        }

        void SetFocus(Button button, bool showMarker)
        {
            focused = button;
            if (!showMarker)
            {
                if (marker != null) marker.gameObject.SetActive(false);
                return;
            }
            if (marker == null)
            {
                marker = new GameObject("DeliveryKeyboardFocus", typeof(RectTransform)).GetComponent<RectTransform>();
                Edge(Vector2.zero, Vector2.right, new Vector2(0, 3));
                Edge(Vector2.up, Vector2.one, new Vector2(0, -3));
                Edge(Vector2.zero, Vector2.up, new Vector2(3, 0));
                Edge(Vector2.right, Vector2.one, new Vector2(-3, 0));
            }
            marker.SetParent(button.transform, false);
            marker.anchorMin = Vector2.zero;
            marker.anchorMax = Vector2.one;
            marker.offsetMin = marker.offsetMax = Vector2.zero;
            marker.SetAsLastSibling();
            marker.gameObject.SetActive(true);
        }

        void Edge(Vector2 min, Vector2 max, Vector2 inward)
        {
            var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            edge.transform.SetParent(marker, false);
            edge.rectTransform.anchorMin = min;
            edge.rectTransform.anchorMax = max;
            edge.rectTransform.offsetMin = Vector2.Min(Vector2.zero, inward);
            edge.rectTransform.offsetMax = Vector2.Max(Vector2.zero, inward);
            edge.color = new Color32(255, 192, 64, 255);
            edge.raycastTarget = false;
        }
    }

    // 표시 전용: 공용 원화의 SpriteSwap·9-slice를 재사용한다. 입력/판정/시간을 변경하지 않는다.
    public static class DeliverySharedArtwork
    {
        /// <summary>배달 창 표시 담당: 가방·봉투 내용·전달 확인·결과 창 원화를 튜토리얼과 1~5스테이지 공통 회색으로 표시한다.
        /// 원화와 클릭 영역은 그대로이며 머티리얼만 바꾼다. 에셋이 없으면 기본 머티리얼로 둔다.</summary>
        internal static void MuteTutorialPanel(Image panel)
        {
            panel.material = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork")?.TutorialPanelMaterial;
        }
        internal const string ConfirmDelivery = "전달 확정", ReselectBag = "봉투 다시 선택",
            BackToCorridor = "복도로 돌아가기", LeaveAtDoor = "문 앞에 놓기";
        internal static void PlaceFinalAction(Button button, bool confirm, float y) =>
            Place((RectTransform)button.transform,new Vector2(confirm ? 83 : -83,y),new Vector2(154,48));
        internal static void Panel(GameObject target)
        {
            HideFrame(target.transform,"CasualFrame");
            var image=target.GetComponent<Image>()??target.AddComponent<Image>();
            image.enabled=true;image.color=Color.white;image.sprite=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").tooltip;
            image.overrideSprite=null;image.type=Image.Type.Sliced;image.preserveAspect=false;
            image.pixelsPerUnitMultiplier=5;
        }
        /// <summary>프론트 표시 담당: 생성된 버튼에 기존 공용 원화를 적용한다. 클릭 콜백·활성 상태는 유지하며 null 대상은 호출하지 않는다.</summary>
        public static void Button(Button button,bool gold=false)
        {
            var ui=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            HideFrame(button.transform,"PixelFrame");
            var image=button.GetComponent<Image>();image.enabled=true;image.color=Color.white;
            image.sprite=gold?ui.button:ui.tooltip;image.overrideSprite=null;image.type=Image.Type.Sliced;image.preserveAspect=false;image.pixelsPerUnitMultiplier=5;
            button.targetGraphic=image;button.transition=Selectable.Transition.SpriteSwap;
            button.spriteState=new SpriteState {highlightedSprite=gold?ui.highlightedButton:ui.confirmation,
                selectedSprite=gold?ui.highlightedButton:ui.confirmation,pressedSprite=gold?ui.pressedButton:ui.result,disabledSprite=image.sprite};
            var label=button.GetComponentInChildren<Text>(true);
            if(label!=null)
            {
                label.gameObject.SetActive(true);
                DeliveryReadableStyle.TextStyle(label,20);
                var rect = label.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(9, 4);
                rect.offsetMax = new Vector2(-9, -4);
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 20;
            }
        }
        internal static Text ShowNextDeliveryShortcut(Button button, Text caption)
        {
            var hint = button.transform.Find("NextDeliveryShortcut")?.GetComponent<Text>();
            if (hint == null)
                hint = Label(button.transform, "NextDeliveryShortcut", "스페이스바", Vector2.zero, Vector2.zero, 14);
            hint.color = caption.color;
            hint.alignment = TextAnchor.MiddleRight;
            var key = hint.rectTransform;
            key.anchorMin = key.anchorMax = key.pivot = new Vector2(1, .5f);
            key.anchoredPosition = new Vector2(-12, 0);
            key.sizeDelta = new Vector2(75, 24);
            caption.rectTransform.offsetMax = new Vector2(-92, caption.rectTransform.offsetMax.y);
            hint.gameObject.SetActive(true);
            return hint;
        }

        /// <summary>봉투 슬롯 담당이 읽기 라벨을 한 번 구성한다. 어두운 글씨와 밝은 바탕을 사용하며 클릭은 슬롯이 받는다.</summary>
        public static void BagTag(Text label, Vector2 position, Vector2 size, int fontSize)
        {
            var plate = new GameObject("BagTag", typeof(RectTransform)).GetComponent<RectTransform>();
            plate.SetParent(label.transform.parent, false);
            Place(plate, position, size);
            Panel(plate.gameObject);
            plate.GetComponent<Image>().raycastTarget = false;
            label.transform.SetParent(plate, false);
            Place(label.rectTransform, Vector2.zero, size - new Vector2(8, 2));
            DeliveryReadableStyle.TextStyle(label, fontSize);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.CeilToInt(fontSize * .58f);
            label.resizeTextMaxSize = fontSize;
            label.raycastTarget = false;
            var outline = label.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            label.gameObject.SetActive(true);
        }
        internal static string BagHeading(int number,string note) =>
            string.IsNullOrWhiteSpace(note) ? $"봉투 {number}" : $"봉투 {number} · {note}";
        internal static void Action(Button button,string caption,Sprite icon,Sprite key,bool compact=false)
        {
            Button(button);var r=(RectTransform)button.transform;float w=r.sizeDelta.x;
            var label=button.GetComponentInChildren<Text>(true);label.text=caption;label.alignment=TextAnchor.MiddleCenter;
            Place(label.rectTransform,new Vector2(compact?20:0,0),new Vector2(w-(compact?60:100),r.sizeDelta.y-8));label.fontSize=compact?21:23;
            Picture(button.transform,"ActionIcon",icon,new Vector2(w*.5f-28,0),new Vector2(40,36),!compact);
            Picture(button.transform,"NumberKeycap",key,new Vector2(-w*.5f+27,0),new Vector2(36,38),true);
        }
        internal static Image Picture(Transform parent,string name,Sprite sprite,Vector2 position,Vector2 size,bool visible=true)
        {
            var child=parent.Find(name);var image=child!=null?child.GetComponent<Image>():new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);image.sprite=sprite;image.color=Color.white;image.preserveAspect=true;image.raycastTarget=false;
            Place(image.rectTransform,position,size);image.gameObject.SetActive(visible&&sprite!=null);return image;
        }
        internal static void DoorPrompt(GameObject target)
        {
            foreach(Transform child in target.transform)child.gameObject.SetActive(false);
            // F/C 안내는 모두 340×64로 맞추고 8px 간격으로 쌓는다. F는 Stage1 공용 원화를 보존한다.
            var background=target.GetComponent<Image>();
            var interactionArtwork=background.sprite;
            background.enabled=false;background.raycastTarget=false;
            ((RectTransform)target.transform).sizeDelta=new Vector2(340,136);
            Picture(target.transform,"InteractionArtwork",interactionArtwork,new Vector2(0,36),new Vector2(340,64));
            var hideRow=Picture(target.transform,"HideRow",null,new Vector2(0,-36),new Vector2(340,64));
            Panel(hideRow.gameObject);hideRow.raycastTarget=false;hideRow.gameObject.SetActive(true);
            var art=SchoolGuideArt.Load();
            Picture(target.transform,"HideKey",art.KeyC,new Vector2(-128,-36),new Vector2(42,44));
            var caption=Label(target.transform,"HideCaption","숨기",new Vector2(24,-36),new Vector2(240,50),28);
            caption.alignment=TextAnchor.MiddleCenter;
        }
        internal static Text Label(Transform parent,string name,string value,Vector2 position,Vector2 size,int font)
        {
            var text=new GameObject(name,typeof(RectTransform),typeof(Text)).GetComponent<Text>();text.transform.SetParent(parent,false);
            DeliveryReadableStyle.TextStyle(text,font);text.text=value;text.alignment=TextAnchor.MiddleLeft;text.raycastTarget=false;Place(text.rectTransform,position,size);return text;
        }
        internal static void Place(RectTransform r,Vector2 position,Vector2 size)
        {r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=size;}
        static void HideFrame(Transform parent,string name){var frame=parent.Find(name);if(frame!=null)frame.gameObject.SetActive(false);}
    }
}
