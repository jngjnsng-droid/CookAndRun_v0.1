using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>복도 안내와 세 방해의 입력 구간을 표시한다. 입력/판정은 소유하지 않는다.</summary>
    sealed class StudioEncounterPanel
    {
        static readonly Color32 Ink = new Color32(43, 34, 36, 255);
        static readonly Color32 Cream = new Color32(255, 242, 215, 255);
        static readonly Color32 Gold = new Color32(248, 199, 106, 255);
        static readonly Color32 Green = new Color32(86, 193, 155, 255);
        static readonly Color32 Red = new Color32(233, 136, 113, 255);
        const float TrackWidth = 410;
        readonly RectTransform panel, track, band, marker;
        readonly Text title, hint;
        readonly Image keyF, interaction;
        readonly DeliveryPixelButton frame;
        readonly RectTransform spaceKey, actionKey;
        readonly Text actionLetter;
        readonly RectTransform counterBubble;
        readonly Text counterLine;
        readonly Sprite counterBubbleSprite;

        public StudioEncounterPanel(RectTransform canvas, Sprite interactionPrompt, Texture2D speechTexture)
        {
            panel = new GameObject("StudioDoorCue", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(canvas, false);
            frame = panel.gameObject.AddComponent<DeliveryPixelButton>();
            frame.color = Ink; frame.raycastTarget = false;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0);
            panel.pivot = new Vector2(.5f, 0);
            panel.anchoredPosition = new Vector2(0, 92);
            interaction = DeliverySharedArtwork.Picture(panel, "현관 상호작용", interactionPrompt,
                Vector2.zero, new Vector2(340, 64), false);
            title = Label(panel, "동작", 27, Gold);
            hint = Label(panel, "입력", 20, Cream);
            hint.rectTransform.anchoredPosition = new Vector2(0, -29);
            keyF = DeliverySharedArtwork.Picture(panel, "F 키캡", SchoolGuideArt.Load()?.keyF,
                new Vector2(-163, -31), new Vector2(34, 32), false);
            spaceKey = Box(panel, "Space 키캡", 85, 34, Color.white);
            spaceKey.anchoredPosition = new Vector2(-163, -31);
            DeliverySharedArtwork.Panel(spaceKey.gameObject);
            var spaceCaption = DeliverySharedArtwork.Label(spaceKey, "키 이름", "스페이스바", Vector2.zero, new Vector2(76, 29), 14);
            spaceCaption.alignment = TextAnchor.MiddleCenter;
            track = Box(panel, "조작 게이지", TrackWidth, 16, new Color32(98, 82, 78, 255));
            track.anchoredPosition = new Vector2(0, 0);
            band = Box(track, "목표 구간", 1, 16, Green);
            marker = Box(track, "현재 위치", 6, 26, Cream);
            band.pivot = new Vector2(0, .5f);
            actionKey = Box(canvas, "StudioActionKey", 66, 46, Gold);
            var keyFace = Box(actionKey, "키 바탕", 60, 40, Ink);
            actionLetter = Label(keyFace, "조작 키", 23, Cream);
            actionLetter.rectTransform.sizeDelta = new Vector2(60, 38);
            if (speechTexture != null)
                counterBubbleSprite = Sprite.Create(speechTexture, new Rect(0, 0, speechTexture.width, speechTexture.height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            else Debug.LogError("Stage5: 반격 말풍선 원본이 연결되지 않았습니다.");
            counterBubble = DeliverySharedArtwork.Picture(canvas, "StudioCounterSpeech", counterBubbleSprite,
                Vector2.zero, new Vector2(320, 160), false).rectTransform;
            counterBubble.pivot = new Vector2(.5f, 0);
            counterLine = Label(counterBubble, "반격 대사", 27, DeliveryReadableStyle.Ink);
            counterLine.text = "이제 적당히 해!";
            counterLine.rectTransform.sizeDelta = new Vector2(280, 64);
            counterLine.rectTransform.anchoredPosition = new Vector2(0, 10);
            Hide();
        }

        public void Navigation(string prompt, bool canDeliver)
        {
            counterBubble.gameObject.SetActive(false);
            StandardLayout();
            panel.gameObject.SetActive(true);
            actionKey.gameObject.SetActive(false);
            bool showArtwork = canDeliver && interaction.sprite != null;
            interaction.gameObject.SetActive(showArtwork);
            frame.enabled = !showArtwork;
            title.gameObject.SetActive(!showArtwork);
            panel.sizeDelta = showArtwork ? interaction.rectTransform.sizeDelta : new Vector2(430, 54);
            title.rectTransform.anchoredPosition = Vector2.zero;
            title.fontSize = 25;
            title.text = prompt;
            hint.gameObject.SetActive(false); track.gameObject.SetActive(false);
            keyF.gameObject.SetActive(false); spaceKey.gameObject.SetActive(false);
        }

        public void Encounter(int room, float progress, int taps, int goal, float start, float end, bool ready, int lap = 1)
        {
            Detailed();
            keyF.gameObject.SetActive(keyF.sprite != null);
            spaceKey.gameObject.SetActive(false);
            hint.rectTransform.anchoredPosition = new Vector2(37, -31);
            hint.rectTransform.sizeDelta = new Vector2(318, 35);
            if (room == 2)
            {
                title.text = "봉투를 지켜요!    " + taps + " / " + goal;
                hint.text = keyF.sprite != null ? "시간 안에 빠르게 연타" : "시간 안에 [F] 연타";
                Segment(0, taps / (float)goal, Gold);
                Pointer(1 - progress);
            }
            else
            {
                title.text = room == 1 ? $"다리 걸기   {lap} / 3" : "뒤에서 날아차기!";
                hint.text = room == 1 ? (keyF.sprite != null ? "초록 구간에서 누르세요" : "초록 구간에서 [F]") :
                    ready ? "지금 [F] 눌러 피하세요!" : "초록 구간에서 [F]로 피하세요";
                Segment(start, end, Green);
                Pointer(progress);
            }
        }

        public void ParcelTug(float gauge)
        {
            Detailed();
            // 3번 Stage3TugView.LayoutInstruction(true)/BuildPanel과 같은 상단 패널과 단색 충전 막대.
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 1);
            panel.anchoredPosition = new Vector2(0, -82);
            panel.sizeDelta = new Vector2(550, 110);
            frame.color = new Color(1, .96f, .84f);
            title.text = "F 연타! 배달 봉투를 지켜요";
            title.color = DeliveryReadableStyle.Ink;
            title.fontSize = 25;
            title.rectTransform.anchoredPosition = new Vector2(0, 25);
            title.rectTransform.sizeDelta = new Vector2(518, 45);
            hint.gameObject.SetActive(false);
            keyF.gameObject.SetActive(false); spaceKey.gameObject.SetActive(false);
            marker.gameObject.SetActive(false);
            track.sizeDelta = new Vector2(480, 24);
            track.anchoredPosition = new Vector2(0, -28);
            track.GetComponent<Image>().color = new Color(.45f, .14f, .1f);
            band.anchoredPosition = new Vector2(-240, 0);
            band.sizeDelta = new Vector2(480 * Mathf.Clamp01(gauge / 100), 24);
            band.GetComponent<Image>().color = new Color(.98f, .65f, .13f);
        }

        public void CounterSpeech(Vector3 viewport)
        {
            panel.gameObject.SetActive(false);
            actionKey.gameObject.SetActive(false);
            counterBubble.gameObject.SetActive(true);
            counterBubble.anchorMin = counterBubble.anchorMax = new Vector2(Mathf.Clamp(viewport.x, .18f, .82f), Mathf.Clamp(viewport.y, .2f, .72f));
            counterBubble.anchoredPosition = new Vector2(0, -14);
        }

        void StandardLayout()
        {
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0);
            panel.pivot = new Vector2(.5f, 0);
            panel.anchoredPosition = new Vector2(0, 92);
            frame.color = Ink; title.color = Gold;
            title.rectTransform.sizeDelta = new Vector2(456, 39);
            track.sizeDelta = new Vector2(TrackWidth, 16);
            track.anchoredPosition = Vector2.zero;
            track.GetComponent<Image>().color = new Color32(98, 82, 78, 255);
        }

        public void ShowActionKey(Vector3 viewport, bool trip, bool ready)
        {
            actionKey.gameObject.SetActive(viewport.z > 0);
            actionKey.anchorMin = actionKey.anchorMax = new Vector2(Mathf.Clamp(viewport.x, .09f, .91f), Mathf.Clamp(viewport.y, .22f, .80f));
            actionKey.anchoredPosition = Vector2.zero;
            actionKey.localScale = Vector3.one * (ready ? 1.15f : 1);
            actionLetter.text = "F";
            actionLetter.fontSize = 26;
            actionLetter.color = ready ? Green : Cream;
        }

        public void Recovery(float progress, double seconds)
        {
            Detailed();
            keyF.gameObject.SetActive(false); spaceKey.gameObject.SetActive(false);
            hint.rectTransform.anchoredPosition = new Vector2(0, -31);
            hint.rectTransform.sizeDelta = new Vector2(428, 35);
            actionKey.gameObject.SetActive(false);
            title.text = progress < .58f ? "넘어졌어요!" : "배달 가방 회수 중";
            hint.text = $"다시 일어나기까지 {seconds:0.0}초";
            Segment(0, progress, Red);
            marker.gameObject.SetActive(false);
        }

        void Detailed()
        {
            counterBubble.gameObject.SetActive(false);
            StandardLayout();
            panel.gameObject.SetActive(true); panel.sizeDelta = new Vector2(476, 126);
            interaction.gameObject.SetActive(false);
            frame.enabled = true; title.gameObject.SetActive(true);
            title.rectTransform.anchoredPosition = new Vector2(0, 34);
            title.fontSize = 25;
            hint.gameObject.SetActive(true); track.gameObject.SetActive(true); marker.gameObject.SetActive(true);
        }

        void Segment(float start, float end, Color color)
        {
            band.sizeDelta = new Vector2((end - start) * TrackWidth, 16);
            band.anchoredPosition = new Vector2((start - .5f) * TrackWidth, 0);
            band.GetComponent<Image>().color = color;
        }

        void Pointer(float fraction) => marker.anchoredPosition = new Vector2((fraction - .5f) * TrackWidth, 0);
        public void Hide()
        {
            counterBubble.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            actionKey.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (counterBubble != null) Object.Destroy(counterBubble.gameObject);
            if (counterBubbleSprite != null) Object.Destroy(counterBubbleSprite);
            if (panel != null) Object.Destroy(panel.gameObject);
            if (actionKey != null) Object.Destroy(actionKey.gameObject);
        }

        static RectTransform Box(RectTransform parent, string name, float width, float height, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.raycastTarget = false; image.color = color;
            return image.rectTransform;
        }

        static Text Label(RectTransform parent, string name, int size, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(456, 39);
            text.font = DeliveryReadableStyle.GameFont; text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter; text.color = color; text.raycastTarget = false;
            return text;
        }
    }
}
