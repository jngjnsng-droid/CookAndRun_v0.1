using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    // 제3대기실의 인물과 배경을 한 좌표계에 두고 문턱을 중심으로 확대한다.
    sealed class StudioMiniatureCity
    {
        internal const float ApproachStart = 2.30f, ApproachEnd = 5.67f;
        const string Directory = "Stage5/MiniatureCity/";
        readonly RectTransform opening, hall;
        readonly Vector2 openingOrigin, hallOrigin;
        const float FinalMagnification = 253f / 4.68f;
        const float RoomScale = 1f / 1.14f;
        const float BackdropDepth = 1.25f;
        const float StartingDepthScale = .58f;
        const float CloseDepthScale = (1f + BackdropDepth) / (1f / FinalMagnification + BackdropDepth);
        // 384px 셀의 보이는 인물은 220px이다. 마지막 구도에서 화면 높이의 약 2/3를 차지한다.
        const float CloseActorHeight = 840f;
        static readonly float ActorZoomExponent = Mathf.Log(FinalMagnification) / Mathf.Log(CloseDepthScale / StartingDepthScale);
        readonly RectTransform shoeShadow;
        readonly Vector2 wideFeet, widePortal, closeFeet;
        readonly Image actor;
        readonly RawImage discoveryBubble;
        readonly Clip idle, receive, happy, upset;
        Clip active;
        float age;

        [Serializable] sealed class Timing { public Animations animations; }
        [Serializable] sealed class Animations { public Sequence Idle, Receive, Dance, Disappointed; }
        [Serializable] sealed class Sequence { public int[] durationsMs; }

        sealed class Clip
        {
            readonly Sprite[] frames;
            readonly float[] ends;
            internal float Duration => ends[ends.Length - 1];

            internal Clip(string name, Sequence sequence, List<Sprite> owned)
            {
                var texture = Resources.Load<Texture2D>(Directory + "LeeSooGeun_" + name);
                int count = sequence.durationsMs.Length;
                frames = new Sprite[count];
                ends = new float[count];
                int size = texture.height;
                for (int i = 0; i < count; i++)
                {
                    frames[i] = Sprite.Create(texture, new Rect(i * size, 0, size, size),
                        new Vector2(.5f, 4f / size), 100, 0, SpriteMeshType.FullRect);
                    owned.Add(frames[i]);
                    ends[i] = (i == 0 ? 0 : ends[i - 1]) + sequence.durationsMs[i] * .001f;
                }
            }

            internal Sprite At(float seconds)
            {
                for (int i = 0; i < ends.Length - 1; i++)
                    if (seconds < ends[i]) return frames[i];
                return frames[frames.Length - 1];
            }
        }

        internal StudioMiniatureCity(RectTransform opening, RawImage roomPlate, RectTransform hall,
            Rect doorInHall, List<Sprite> owned)
        {
            this.opening = opening;
            this.hall = hall;
            openingOrigin = opening.anchoredPosition;
            hallOrigin = hall.anchoredPosition;
            // 복도 쇼윈도와 열린 문 안쪽은 같은 빈 대기실 원화를 사용한다.
            roomPlate.uvRect = new Rect(0, 0, 1, 1);
            roomPlate.texture = Resources.Load<Texture2D>(Directory + "Room3CarpetInterior");
            roomPlate.material = Resources.Load<Material>("Stage5/Room3CarpetSurface");
            roomPlate.raycastTarget = false;
            roomPlate.color = Color.white;
            var stage = (RectTransform)opening.parent;
            float framingUnit = stage.rect.height / 720f;
            // 문 앞의 러너가 보이도록 첫 구도에서 문턱 아래에 화면 높이의 8.5%를 남긴다.
            wideFeet = new Vector2(0, stage.rect.yMin + stage.rect.height * .085f);
            closeFeet = new Vector2(0, stage.rect.yMin + stage.rect.height * .12f);
            // 발은 금속 문턱 윗면에 고정된다. 카메라가 확대되어도 문턱과 발의 접점은 같다.
            float sillHeight = 3f * framingUnit / RoomScale;
            float contactX = .5f + (wideFeet.x - openingOrigin.x) / (opening.rect.width * RoomScale);
            var stance = new Vector2((contactX - .5f) * opening.rect.width, opening.rect.yMin + sillHeight * .6f);
            var sill = StudioFirstPersonHandOff.Rect(opening, "DoorSill", stance, new Vector2(opening.rect.width, sillHeight))
                .gameObject.AddComponent<RawImage>();
            sill.rectTransform.pivot = new Vector2(contactX, .6f);
            sill.texture = Resources.Load<Texture2D>(Directory + "Room3DoorSill");
            float tileWidth = sillHeight * sill.texture.width / sill.texture.height;
            float tiles = opening.rect.width / tileWidth;
            sill.uvRect = new Rect(.80f - contactX * tiles, 0, tiles, 1);
            sill.raycastTarget = false;
            widePortal = wideFeet - stance * RoomScale;
            var timing = JsonUtility.FromJson<Timing>(Resources.Load<TextAsset>(Directory + "LeeSooGeun_Timing").text).animations;
            idle = new Clip("Idle", timing.Idle, owned);
            receive = new Clip("Receive", timing.Receive, owned);
            happy = new Clip("Dance", timing.Dance, owned);
            upset = new Clip("Disappointed", timing.Disappointed, owned);
            active = idle;
            shoeShadow = StudioFirstPersonHandOff.Rect(opening, "ShoeShadow", stance, Vector2.one);
            var shadow = shoeShadow.gameObject.AddComponent<DeliveryContactShadow>();
            shadow.color = new Color(.12f, .065f, .035f, .8f);
            shadow.raycastTarget = false;
            actor = DeliverySharedArtwork.Picture(opening, "Resident", idle.At(0), Vector2.zero, Vector2.one);
            actor.rectTransform.pivot = new Vector2(.5f, 4f / 384);
            actor.preserveAspect = true;
            actor.rectTransform.anchoredPosition = stance;
            float actorSize = CloseActorHeight / (FinalMagnification * RoomScale);
            actor.rectTransform.sizeDelta = Vector2.one * actorSize;
            shoeShadow.sizeDelta = new Vector2(.25f, .036f) * actorSize;
            var bubbleTexture = Resources.Load<Texture2D>(Directory + "LeeSooGeun_DiscoveryBubble");
            var bubbleSize = new Vector2(bubbleTexture.width, bubbleTexture.height) * framingUnit / RoomScale;
            float headHeight = actorSize * (220f / 384f);
            var bubbleBase = stance + Vector2.up * (headHeight + 3f * framingUnit / RoomScale);
            discoveryBubble = StudioFirstPersonHandOff.Rect(opening, "DiscoveryBubble", bubbleBase, bubbleSize)
                .gameObject.AddComponent<RawImage>();
            discoveryBubble.rectTransform.pivot = new Vector2(.5f, 0);
            discoveryBubble.texture = bubbleTexture;
            discoveryBubble.raycastTarget = false;
            discoveryBubble.enabled = false;
            // 복도 원화에서 창 안에 그린 실내의 왼쪽·위쪽 원점과 폭(픽셀).
            const float windowLeft = 1430f, roomTop = 320.5f, roomWidth = 459f;
            float hallPixel = opening.rect.height / doorInHall.height;
            float roomHeight = roomWidth * roomPlate.texture.height / roomPlate.texture.width;
            float doorX = Mathf.Repeat(doorInHall.center.x - windowLeft, roomWidth);
            var plate = roomPlate.rectTransform;
            plate.pivot = new Vector2(.5f, 1f);
            plate.sizeDelta = new Vector2(roomWidth, roomHeight) * hallPixel;
            plate.anchoredPosition = new Vector2(roomWidth * .5f - doorX, doorInHall.center.y - roomTop) * hallPixel;
            Frame(0);
        }

        internal RectTransform Actor => actor.rectTransform;
        internal bool AdvanceOpening(float seconds)
        {
            // 문이 다 열린 뒤 세 번만 깜빡인다. 카메라가 되돌아갈 때는 재생하지 않는다.
            const float firstBlink = .88f, blinkPeriod = .46f;
            float elapsed = seconds - firstBlink;
            float phase = Mathf.Repeat(elapsed, blinkPeriod);
            discoveryBubble.enabled = elapsed >= 0 && elapsed < 3 * blinkPeriod && phase < .34f;
            if (discoveryBubble.enabled)
            {
                float alpha = Mathf.SmoothStep(0, 1, Mathf.Min(phase / .06f, (.34f - phase) / .08f));
                discoveryBubble.color = new Color(1, 1, 1, alpha);
            }
            float progress = Mathf.InverseLerp(ApproachStart, ApproachEnd, seconds);
            Frame(progress);
            return progress >= 1;
        }

        internal void Frame(float progress)
        {
            float t = Mathf.SmoothStep(0, 1, progress);
            float cameraDistance = Mathf.Pow(1f / FinalMagnification, t);
            float pan = (1f - cameraDistance) / (1f - 1f / FinalMagnification);
            float depth = (1f + BackdropDepth) / (cameraDistance + BackdropDepth);
            depth *= Mathf.Lerp(StartingDepthScale, 1f, pan * (2f - pan));
            float zoom = Mathf.Pow(depth / StartingDepthScale, ActorZoomExponent);
            Vector2 focus = Vector2.Lerp(wideFeet, closeFeet, pan);
            float scale = zoom * RoomScale;
            Vector2 portal = focus + (widePortal - wideFeet) * zoom;
            opening.localScale = hall.localScale = Vector3.one * scale;
            opening.anchoredPosition = portal;
            hall.anchoredPosition = portal + (hallOrigin - openingOrigin) * scale;
        }

        internal void Tick(float dt)
        {
            if (active == receive) return;
            age += dt;
            if (active == idle) age %= idle.Duration;
            actor.sprite = active.At(age);
        }

        internal void Offer(float progress)
        {
            active = receive;
            actor.sprite = receive.At(progress * receive.Duration);
        }

        internal void React(bool success)
        {
            active = success ? happy : upset;
            age = 0;
            actor.sprite = active.At(0);
        }
    }
}
