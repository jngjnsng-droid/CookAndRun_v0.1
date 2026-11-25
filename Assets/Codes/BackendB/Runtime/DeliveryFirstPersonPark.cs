using System.Collections;
using CookAndRun.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        const float ParkPortraitScale = 2;
        static readonly Vector2 ParkFoot = new Vector2(285, -254);

        RawImage parkBackground;
        SpriteRenderer parkMap;
        Stage3DeliveryArt parkPlayerArt;
        Stage4ParkResident parkResident;

        internal bool IsParkView => parkBackground != null;

        internal void ConfigureParkView(SpriteRenderer map, Stage3DeliveryArt playerArt)
        {
            name = "Stage4FirstPersonPresentation";
            transform.SetAsFirstSibling();
            stage1Art = null;
            parkPlayerArt = playerArt;
            parkMap = map;

            composition.Find("ApartmentEntrance").gameObject.SetActive(false);
            door.gameObject.SetActive(false);
            var npcClip = composition.Find("DoorwayNpcClip");
            int portraitIndex = npcClip.GetSiblingIndex();
            npc.transform.SetParent(composition, false);
            npc.transform.SetSiblingIndex(portraitIndex);
            npcClip.gameObject.SetActive(false);
            npc.raycastTarget = false;

            var backdrop = new GameObject("ParkLocation", typeof(RectTransform), typeof(RawImage));
            backdrop.transform.SetParent(composition, false);
            backdrop.transform.SetAsFirstSibling();
            parkBackground = backdrop.GetComponent<RawImage>();
            parkBackground.raycastTarget = false;
            parkBackground.rectTransform.anchorMin = Vector2.zero;
            parkBackground.rectTransform.anchorMax = Vector2.one;
            parkBackground.rectTransform.offsetMin = parkBackground.rectTransform.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = Color.black;
        }

        internal void SelectParkResident(Stage4ParkResident resident)
        {
            parkResident = resident;
            var source = parkMap.sprite;
            var texture = source.texture;
            Vector2 local = parkMap.transform.InverseTransformPoint(resident.transform.position);
            Vector2 pixel = local * source.pixelsPerUnit + source.pivot;
            float width = Mathf.Min(780, source.rect.width, source.rect.height * 1280 / 720);
            float height = width * 720 / 1280;
            Vector2 subject = Vector2.one * .5f + new Vector2(ParkFoot.x / 1280, ParkFoot.y / 720);
            float left = Mathf.Clamp(pixel.x - width * subject.x, 0, source.rect.width - width);
            float bottom = Mathf.Clamp(pixel.y - height * subject.y, 0, source.rect.height - height);
            parkBackground.texture = texture;
            // 월드 원화의 해당 구간을 16:9로 표시해 배경과 보도의 비율을 보존한다.
            parkBackground.uvRect = new Rect((source.rect.x + left) / texture.width, (source.rect.y + bottom) / texture.height,
                width / texture.width, height / texture.height);
        }

        void OpenPark()
        {
            Phase = DeliveryPresentationPhase.Choosing;
            DoorIsClosed = true;
            EnvelopeOwnedByNpc = false;
            TransferContinuityError = 0;
            hands.gameObject.SetActive(false);
            rightHand.gameObject.SetActive(false);
            envelope.gameObject.SetActive(false);
            noticeBubble.gameObject.SetActive(false);
            notice.gameObject.SetActive(false);
            speechTail.gameObject.SetActive(false);

            npc.gameObject.SetActive(true);
            var rect = npc.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.anchoredPosition = ParkFoot;
            rect.localScale = Vector3.one;
            npcGrip.anchorMin = npcGrip.anchorMax = new Vector2(.5f, 0);
            npcGrip.anchoredPosition = new Vector2(-12, 149);
            npcHead.anchorMin = npcHead.anchorMax = new Vector2(.5f, 0);
            npcHead.anchoredPosition = Vector2.up * 365;
            DeliveryReadableStyle.TextStyle(notice, 20);
            notice.alignment = TextAnchor.MiddleLeft;
            noticeBubble.preserveAspect = false;
            TickPark();
            DeliveryUiLayout.SyncResidentialHud();
        }

        void OnRectTransformDimensionsChange()
        {
            if (IsParkView && IsOpen) FitParkComposition();
        }

        void FitParkComposition()
        {
            var viewport = ((RectTransform)overlay.transform).rect;
            composition.localScale = Vector3.one * Mathf.Min(viewport.width / 1280, viewport.height / 720);
        }

        void TickPark()
        {
            FitParkComposition();
            var sprite = parkResident.IdleSprite;
            if (npc.sprite != sprite)
            {
                npc.sprite = sprite;
                npc.rectTransform.pivot = sprite.pivot / sprite.rect.size;
                npc.rectTransform.sizeDelta = sprite.rect.size * ParkPortraitScale;
            }
            if (noticeBubble.gameObject.activeSelf)
            {
                Rect outline = ParkBodyBounds(composition);
                LayoutResidentSpeech(outline, new Vector2(outline.xMin - 12, outline.yMax - 92));
            }
        }

        internal float Stage3BagReferenceRight(Rect viewport)
        {
            // 주택가 첫 집의 기본 대기 프레임을 봉투 창 크기 기준으로 사용한다.
            var house = parkPlayerArt.houses[0];
            float fit = Mathf.Min(viewport.width / 1280, viewport.height / 720);
            float right = house.foot.x + (house.npcOpaque[0].xMax - house.feet[0].x) * house.npcScale;
            return (house.framingOffset.x + right * house.framingScale) * fit;
        }

        internal Rect ParkBodyBounds(RectTransform root)
        {
            // 원본 셀의 넓은 투명 여백을 피하고 인물과 소품을 함께 보호한다.
            return DeliveryUiLayout.Bounds(npc.rectTransform, new Rect(-160, 0, 320, 440), root);
        }

        IEnumerator DeliverPark(DeliveryResult result, string response)
        {
            Phase = DeliveryPresentationPhase.Offering;
            Sound(deliverySound, SoundCue.Handoff);
            var motion = parkPlayerArt.playerHands;
            var bag = envelope.rectTransform;
            bag.SetParent(composition, false);
            bag.anchorMin = bag.anchorMax = Vector2.one * .5f;
            bag.pivot = parkPlayerArt.bagOpaque.center / parkPlayerArt.bag.rect.size;
            bag.sizeDelta = parkPlayerArt.bag.rect.size * (112 / parkPlayerArt.bagOpaque.height);
            bag.localRotation = Quaternion.identity;
            bag.localScale = Vector3.one;
            envelope.sprite = parkPlayerArt.bag;
            envelope.gameObject.SetActive(true);

            Vector2 start = new Vector2(ParkFoot.x - 110, -435);
            Vector2 target = InComposition(npcGrip.position);
            for (int i = 0; i < 4; i++)
            {
                int frame = i;
                yield return Animate(.13f, t =>
                {
                    bag.anchoredPosition = Vector2.Lerp(start, target, (frame + t) / 4);
                    Stage1Hand(motion.handoff, frame, motion.handGripPixels[frame], motion.handoffScale, bag.anchoredPosition);
                });
            }
            Phase = DeliveryPresentationPhase.Receiving;
            bag.SetParent(npcGrip, true);
            EnvelopeOwnedByNpc = true;
            yield return Animate(.16f, _ => { });
            Phase = DeliveryPresentationPhase.Retracting;
            for (int i = 4; i < 8; i++)
            {
                int frame = i;
                yield return Animate(.09f, t => Stage1Hand(motion.handoff, frame, motion.handGripPixels[frame],
                    motion.handoffScale, target + Vector2.down * ((frame - 4 + t) * 100)));
            }
            hands.gameObject.SetActive(false);
            Phase = DeliveryPresentationPhase.Reacting;
            notice.text = DeliveryReadableStyle.DisplayText(response);
            noticeBubble.gameObject.SetActive(true);
            notice.gameObject.SetActive(true);
            yield return Animate(Mathf.Max(.95f, ReactionAudio(result)), _ => { });
            Phase = DeliveryPresentationPhase.Finished;
        }
    }
}
