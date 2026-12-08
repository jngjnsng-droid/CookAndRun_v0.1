using CookAndRun.Audio;
using CookAndRun.Progression;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>메인 화면과 ESC 메뉴가 공유하는 환경설정 표시. 기존 메뉴 창/버튼/슬라이더를 재사용한다.</summary>
    public sealed class EnvironmentSettingsView : MonoBehaviour
    {
        readonly string[] channels = { "Master", "Music", "Effects" };
        readonly string[] titles = { "전체 사운드", "배경음악", "효과음" };
        readonly Slider[] sliders = new Slider[3];
        readonly Text[] values = new Text[3];
        readonly Text[] muteLabels = new Text[3];
        Button guide;
        Text guideLabel;
        Text template;
        Button buttonTemplate;
        bool built;
        RectTransform soundPage, controlsPage;
        Button soundTab, controlsTab;
        Text bindingHint;
        readonly Text[,] bindingLabels = new Text[7, 2];
        TutorialControl? waitingForKey;
        bool waitingForAlternate;
        int captureFrame;
        /// <summary>메뉴 소유자가 Awake에서 한 번 호출. 기존 menu 프리팹을 전달한다. 진행 상태/시간 변경 없음.</summary>
        public void Initialize(GlobalPauseMenu menu)
        {
            if (built) return;
            built = true;
            template = transform.Find("VolumeLabel").GetComponent<Text>();
            buttonTemplate = transform.Find("BackToPause").GetComponent<Button>();
            Place((RectTransform)transform, 0, 0, 760, 780);
            Place((RectTransform)transform.Find("Window"), 0, 0, 760, 780);
            Place((RectTransform)transform.Find("Title"), 0, 272, 620, 60);
            soundPage = CreatePage("SoundSettings");
            for (int i = 0; i < 3; i++) {
                int index = i; float y = 165 - i * 105;
                var label = Instantiate(template, soundPage); label.name = channels[i] + "Label";
                label.text = titles[i]; label.fontSize = 27; label.alignment = TextAnchor.MiddleLeft;
                Place(label.rectTransform, -145, y, 300, 40);
                var slider = i == 0 ? menu.volume : Instantiate(menu.volume, soundPage);
                slider.transform.SetParent(soundPage, false);
                sliders[i] = slider; slider.name = channels[i] + "Volume";
                slider.onValueChanged = new Slider.SliderEvent();
                Place(slider.GetComponent<RectTransform>(), -125, y - 39, 320, 32);
                var track = slider.transform.Find("Track").GetComponent<Image>();
                Place(track.rectTransform, 0, 0, 320, 14);
                track.sprite = buttonTemplate.GetComponent<Image>().sprite;
                track.color = new Color(.43f, .27f, .12f); track.type = Image.Type.Sliced;
                var area = slider.transform.Find("FillArea") as RectTransform;
                if (area == null) {
                    area = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
                    area.SetParent(slider.transform, false); area.SetSiblingIndex(1);
                }
                area.anchorMin = new Vector2(0, .5f); area.anchorMax = new Vector2(1, .5f);
                area.sizeDelta = new Vector2(0, 10);
                var existingFill = area.Find("VolumeFill");
                var fill = existingFill != null ? existingFill.GetComponent<Image>() :
                    new GameObject("VolumeFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                fill.transform.SetParent(area, false);
                fill.sprite = track.sprite; fill.color = new Color(1f, .77f, .25f); fill.raycastTarget = false;
                fill.rectTransform.sizeDelta = Vector2.zero; slider.fillRect = fill.rectTransform;
                var handleArea = slider.transform.Find("HandleArea") as RectTransform;
                if (handleArea == null) {
                    handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
                    handleArea.SetParent(slider.transform, false);
                }
                handleArea.anchorMin = new Vector2(0, .5f); handleArea.anchorMax = new Vector2(1, .5f);
                handleArea.sizeDelta = Vector2.zero;
                slider.handleRect.SetParent(handleArea, false); slider.handleRect.sizeDelta = new Vector2(14, 24);
                var handleImage = slider.handleRect.GetComponent<Image>();
                handleImage.sprite = track.sprite; handleImage.color = new Color(1, .94f, .77f);
                if (channels[i] == "Effects") slider.gameObject.AddComponent<EffectsVolumePreview>();
                else slider.onValueChanged.AddListener(v => GamePreferences.SetVolume(channels[index], v));
                values[i] = Instantiate(template, soundPage); values[i].fontSize = 24;
                Place(values[i].rectTransform, 100, y - 39, 116, 40);
                var mute = CopyButton(channels[i] + "Mute", 255, y, 110, 42, soundPage);
                muteLabels[i] = mute.GetComponentInChildren<Text>(); muteLabels[i].fontSize = 21;
                mute.onClick.AddListener(() => GamePreferences.SetMuted(channels[index], !GamePreferences.Muted(channels[index])));
            }
            template.gameObject.SetActive(false);
            guide = CopyButton("PlayGuide", 0, -170, 540, 52, soundPage);
            guideLabel = guide.GetComponentInChildren<Text>(); guideLabel.fontSize = 25;
            guide.onClick.AddListener(() => GamePreferences.SetPlayGuideEnabled(!GamePreferences.PlayGuideEnabled));
            var hint = Instantiate(template, soundPage); hint.gameObject.SetActive(true);
            hint.text = "단계별 플레이 도움말 · 추후 적용 예정"; hint.fontSize = 19;
            Place(hint.rectTransform, 0, -215, 610, 32);
            menu.fullscreen.transform.SetParent(soundPage, false);
            menu.fullscreen.GetComponentInChildren<Text>().color = new Color(1, .94f, .77f);
            Place(menu.fullscreen.GetComponent<RectTransform>(), 0, -258, 380, 40);
            Place(buttonTemplate.GetComponent<RectTransform>(), 0, -318, 380, 55);
            BuildControls();
            ShowSound();
            Refresh();
        }

        RectTransform CreatePage(string name)
        {
            var page = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(transform, false);
            page.anchorMin = Vector2.zero;
            page.anchorMax = Vector2.one;
            page.offsetMin = page.offsetMax = Vector2.zero;
            return page;
        }

        void BuildControls()
        {
            controlsPage = CreatePage("ControlSettings");
            soundTab = CopyButton("SoundTab", -145, 215, 270, 42);
            soundTab.GetComponentInChildren<Text>().text = "사운드";
            soundTab.onClick.AddListener(ShowSound);
            controlsTab = CopyButton("ControlsTab", 145, 215, 270, 42);
            controlsTab.GetComponentInChildren<Text>().text = "조작법";
            controlsTab.onClick.AddListener(() =>
            {
                ShowPage(true);
                GlobalPauseMenu.RecordTutorialControlsViewed();
            });

            string[] rows = { "조립 · 햄버거 완성", "포장 · 위로 이동", "포장 · 아래로 이동",
                "포장 · 왼쪽으로 이동", "포장 · 오른쪽으로 이동", "포장 · 선택 / 해제", "포장 · 봉투에 담기" };
            for (int i = 0; i < rows.Length; i++)
            {
                var action = (TutorialControl)i;
                float y = 153 - i * 52;
                ControlLabel(rows[i], -155, y, 315, TextAnchor.MiddleLeft);
                bool alternate = TutorialControls.HasAlternate(action);
                AddBinding(action, false, alternate ? 80 : 157, y);
                if (alternate) AddBinding(action, true, 235, y);
            }
            bindingHint = ControlLabel("바꿀 키를 클릭하세요.", 0, -212, 636, TextAnchor.MiddleCenter);
            var reset = CopyButton("ResetControls", 0, -264, 250, 43, controlsPage);
            reset.GetComponentInChildren<Text>().text = "기본 조작키 복원";
            reset.onClick.AddListener(() =>
            {
                TutorialControls.Reset();
                waitingForKey = null;
                bindingHint.text = "기본 조작키로 복원했어요.";
                RefreshBindings();
            });
        }

        Text ControlLabel(string value, float x, float y, float width, TextAnchor alignment)
        {
            var label = Instantiate(template, controlsPage);
            label.gameObject.SetActive(true);
            label.text = value;
            label.fontSize = 24;
            label.alignment = alignment;
            Place(label.rectTransform, x, y, width, 40);
            return label;
        }

        void AddBinding(TutorialControl action, bool alternate, float x, float y)
        {
            var button = CopyButton(action + (alternate ? "Alternate" : "Binding"), x, y, 140, 41, controlsPage);
            var label = button.GetComponentInChildren<Text>();
            label.fontSize = 22;
            bindingLabels[(int)action, alternate ? 1 : 0] = label;
            button.onClick.AddListener(() =>
            {
                waitingForKey = action;
                waitingForAlternate = alternate;
                captureFrame = Time.frameCount;
                EventSystem.current?.SetSelectedGameObject(null);
                bindingHint.text = "새 키를 누르세요. Esc로 취소할 수 있어요.";
                RefreshBindings();
            });
        }

        void RefreshBindings()
        {
            for (int i = 0; i < bindingLabels.GetLength(0); i++)
            for (int slot = 0; slot < 2; slot++)
            {
                var label = bindingLabels[i, slot];
                if (label == null) continue;
                bool alternate = slot == 1;
                label.text = waitingForKey == (TutorialControl)i && waitingForAlternate == alternate
                    ? "입력 대기" : TutorialControls.Label((TutorialControl)i, alternate);
            }
        }

        void ShowSound() => ShowPage(false);

        void ShowPage(bool showControls)
        {
            bool tutorial = GameplayLoadingBridge.IsTutorialMode;
            soundTab.gameObject.SetActive(tutorial);
            controlsTab.gameObject.SetActive(tutorial);
            showControls &= tutorial;
            waitingForKey = null;
            soundPage.gameObject.SetActive(!showControls);
            controlsPage.gameObject.SetActive(showControls);
            soundTab.interactable = showControls;
            controlsTab.interactable = !showControls;
            if (showControls)
            {
                bindingHint.text = "바꿀 키를 클릭하세요.";
                RefreshBindings();
            }
        }

        internal bool HandleBindingInput()
        {
            if (!isActiveAndEnabled || !waitingForKey.HasValue || !controlsPage.gameObject.activeSelf) return false;
            var keyboard = Keyboard.current;
            if (keyboard == null || captureFrame == Time.frameCount) return true;
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                if (key.keyCode == Key.Escape)
                {
                    waitingForKey = null;
                    bindingHint.text = "키 변경을 취소했어요.";
                }
                else if (TutorialControls.TrySet(waitingForKey.Value, waitingForAlternate, key.keyCode))
                {
                    waitingForKey = null;
                    bindingHint.text = "조작키를 저장했어요.";
                }
                else bindingHint.text = "사용할 수 없는 키예요. 다른 키를 누르세요.";
                RefreshBindings();
                break;
            }
            return true;
        }

        Button CopyButton(string objectName, float x, float y, float w, float h, Transform parent = null)
        {
            var button = Instantiate(buttonTemplate, parent != null ? parent : transform); button.name = objectName;
            // 복제 원본의 뒤로 가기 persistent listener도 제거한다.
            button.onClick = new Button.ButtonClickedEvent();
            Place(button.GetComponent<RectTransform>(), x, y, w, h);
            return button;
        }
        static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h);
        }
        void OnEnable() { GamePreferences.Changed += Refresh; if (built) { ShowSound(); Refresh(); } }
        void OnDisable() { GamePreferences.Changed -= Refresh; PlayerPrefs.Save(); }
        void Refresh()
        {
            if (!built || guideLabel == null) return;
            for (int i = 0; i < 3; i++) {
                sliders[i].SetValueWithoutNotify(GamePreferences.Volume(channels[i]));
                values[i].text = Mathf.RoundToInt(GamePreferences.Volume(channels[i]) * 100) + "%";
                muteLabels[i].text = GamePreferences.Muted(channels[i]) ? "음소거 중" : "음소거";
                muteLabels[i].color = GamePreferences.Muted(channels[i]) ? new Color(.7f,.18f,.08f) : new Color(.22f,.12f,.05f);
            }
            guideLabel.text = "플레이 가이드   " + (GamePreferences.PlayGuideEnabled ? "ON" : "OFF");
        }
    }
}
