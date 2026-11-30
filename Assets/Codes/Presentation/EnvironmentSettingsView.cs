using CookAndRun.Audio;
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
            for (int i = 0; i < 3; i++) {
                int index = i; float y = 165 - i * 105;
                var label = Instantiate(template, transform); label.name = channels[i] + "Label";
                label.text = titles[i]; label.fontSize = 27; label.alignment = TextAnchor.MiddleLeft;
                Place(label.rectTransform, -145, y, 300, 40);
                var slider = i == 0 ? menu.volume : Instantiate(menu.volume, transform);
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
                values[i] = Instantiate(template, transform); values[i].fontSize = 24;
                Place(values[i].rectTransform, 100, y - 39, 116, 40);
                var mute = CopyButton(channels[i] + "Mute", 255, y, 110, 42);
                muteLabels[i] = mute.GetComponentInChildren<Text>(); muteLabels[i].fontSize = 21;
                mute.onClick.AddListener(() => GamePreferences.SetMuted(channels[index], !GamePreferences.Muted(channels[index])));
            }
            template.gameObject.SetActive(false);
            guide = CopyButton("PlayGuide", 0, -170, 540, 52);
            guideLabel = guide.GetComponentInChildren<Text>(); guideLabel.fontSize = 25;
            guide.onClick.AddListener(() => GamePreferences.SetPlayGuideEnabled(!GamePreferences.PlayGuideEnabled));
            var hint = Instantiate(template, transform); hint.gameObject.SetActive(true);
            hint.text = "단계별 플레이 도움말 · 추후 적용 예정"; hint.fontSize = 19;
            Place(hint.rectTransform, 0, -215, 610, 32);
            menu.fullscreen.GetComponentInChildren<Text>().color = new Color(1, .94f, .77f);
            Place(menu.fullscreen.GetComponent<RectTransform>(), 0, -258, 380, 40);
            Place(buttonTemplate.GetComponent<RectTransform>(), 0, -318, 380, 55);
            Refresh();
        }
        Button CopyButton(string objectName, float x, float y, float w, float h)
        {
            var button = Instantiate(buttonTemplate, transform); button.name = objectName;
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
        void OnEnable() { GamePreferences.Changed += Refresh; if (built) Refresh(); }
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
