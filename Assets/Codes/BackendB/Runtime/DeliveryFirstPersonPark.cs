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
        Sprite parkReach, parkHold;
        float parkBreath;
        Image parkPoseBlend;
        float parkPoseBlendAge;
        int parkPoseState = -1;
        bool parkReceiving, parkHolding, parkAngry;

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
            parkReach = resident.Pose(15);
            parkHold = resident.Pose(16);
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
            parkBreath = 0;
            parkPoseState = -1;
            if (parkPoseBlend != null) parkPoseBlend.gameObject.SetActive(false);
            npc.color = Color.white;
            parkReceiving = parkHolding = false;
            parkAngry = false;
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
            parkBreath += Time.deltaTime;
            var sprite = parkHolding ? parkResident.Pose(parkAngry ? 18 : 16) :
                parkReceiving ? parkReach : parkResident.ConversationSprite(parkBreath);
            int poseState = parkHolding ? (parkAngry ? 3 : 2) : parkReceiving ? 1 : 0;
            if (parkPoseState >= 0 && parkPoseState != poseState) BeginParkPoseBlend();
            parkPoseState = poseState;
            if (npc.sprite != sprite)
            {
                npc.sprite = sprite;
                npc.rectTransform.pivot = sprite.pivot / sprite.rect.size;
                float height = parkResident.IdleSprite.rect.height / parkResident.IdleSprite.pixelsPerUnit * ParkPortraitScale * 100;
                npc.rectTransform.sizeDelta = sprite.rect.size * (height / sprite.rect.height);
            }
            // 대화 중에는 화면 왼쪽의 플레이어를 보고, 수령 중에는 정면에서 두 손을 내민다.
            float direction = parkReceiving || parkHolding ? 1 : -1;
            float breath = Mathf.Sin(parkBreath * 2.1f);
            npc.rectTransform.localScale = new Vector3(direction * (1 - breath * .002f), 1 + breath * .004f, 1);
            // 포즈와 좌우 반전에 관계없이 두 발의 중심을 같은 자리에 고정한다.
            npc.rectTransform.anchoredPosition = ParkFoot;
            npc.rectTransform.localRotation = Quaternion.identity;
            TickParkPoseBlend();
            if (parkReceiving || parkHolding) {
                // 두 손 사이의 봉투 중심(얼굴 아래)에 이동 봉투를 정렬한다.
                npcGrip.anchorMin = npcGrip.anchorMax = npc.rectTransform.pivot;
                float height = parkResident.IdleSprite.rect.height / parkResident.IdleSprite.pixelsPerUnit * ParkPortraitScale * 100;
                var holdSize = parkHold.rect.size * (height / parkHold.rect.height);
                npcGrip.anchoredPosition = Vector2.Scale(new Vector2(.5f, .31f) - parkHold.pivot / parkHold.rect.size, holdSize);
            }
            if (noticeBubble.gameObject.activeSelf)
            {
                Rect outline = ParkBodyBounds(composition);
                LayoutResidentSpeech(outline, new Vector2(outline.xMin - 12, outline.yMax - 92));
            }
        }

        void ClosePark()
        {
            parkReceiving = parkHolding = false;
            parkPoseState = -1;
            npc.color = Color.white;
            if (parkPoseBlend != null) parkPoseBlend.gameObject.SetActive(false);
            if (npc != null) npc.rectTransform.localRotation = Quaternion.identity;
        }

        void BeginParkPoseBlend()
        {
            if (parkPoseBlend == null) {
                parkPoseBlend = new GameObject("ParkPoseTransition", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                parkPoseBlend.transform.SetParent(composition, false);
                parkPoseBlend.raycastTarget = false;
            }
            var source = npc.rectTransform;
            var target = parkPoseBlend.rectTransform;
            target.SetSiblingIndex(source.GetSiblingIndex());
            target.anchorMin = source.anchorMin; target.anchorMax = source.anchorMax;
            target.pivot = source.pivot; target.sizeDelta = source.sizeDelta;
            target.anchoredPosition = source.anchoredPosition;
            target.localScale = source.localScale; target.localRotation = source.localRotation;
            parkPoseBlend.sprite = npc.sprite;
            parkPoseBlend.color = Color.white;
            parkPoseBlendAge = 0;
            parkPoseBlend.gameObject.SetActive(true);
        }

        void TickParkPoseBlend()
        {
            if (parkPoseBlend == null || !parkPoseBlend.gameObject.activeSelf) return;
            parkPoseBlendAge += Time.deltaTime;
            float blend = Mathf.SmoothStep(0, 1, parkPoseBlendAge / .18f);
            parkPoseBlend.color = new Color(1, 1, 1, 1 - blend);
            npc.color = new Color(1, 1, 1, blend);
            if (parkHolding && EnvelopeOwnedByNpc && Phase == DeliveryPresentationPhase.Receiving) {
                envelope.color = new Color(1, 1, 1, 1 - blend);
                if (blend >= 1) envelope.gameObject.SetActive(false);
            }
            if (blend >= 1) { parkPoseBlend.gameObject.SetActive(false); npc.color = Color.white; }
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
            // 튜토리얼처럼 두 손으로 받으므로 봉투 중심을 두 손 사이에 정렬한다.
            bag.pivot = parkPlayerArt.bagOpaque.center / parkPlayerArt.bag.rect.size;
            bag.sizeDelta = parkPlayerArt.bag.rect.size * (108 / parkPlayerArt.bagOpaque.height);
            bag.localRotation = Quaternion.identity;
            bag.localScale = Vector3.one;
            envelope.sprite = parkPlayerArt.bag;
            envelope.color = Color.white;
            envelope.gameObject.SetActive(true);
            bag.SetAsLastSibling();
            hands.transform.SetAsLastSibling();

            Vector2 start = new Vector2(ParkFoot.x - 110, -435);
            parkReceiving = true;
            TickPark();
            Vector2 target = InComposition(npcGrip.position);
            yield return Animate(.7f, t => {
                    int frame = Mathf.Min(3, (int)(t * 4));
                    var lift = new Vector2(start.x - 35, target.y - 30);
                    bag.anchoredPosition = Vector2.Lerp(Vector2.Lerp(start, lift, t), Vector2.Lerp(lift, target, t), t);
                    Stage1Hand(motion.handoff, frame, motion.handGripPixels[frame], motion.handoffScale, bag.anchoredPosition);
                });
            Phase = DeliveryPresentationPhase.Receiving;
            parkHolding = true;
            TickPark();
            // 편 손에서 잡은 손으로 바뀌어도 접점을 옮기지 않고 잠시 함께 지지한다.
            Vector3 before = bag.position;
            bag.SetParent(npcGrip, true);
            bag.position = before;
            TransferContinuityError = Vector3.Distance(before, bag.position);
            // 같은 위치의 두 손 수령 원화로 이어 받는다. 봉투와 손을 함께 그려 한 손에 붙은 느낌을 없앤다.
            EnvelopeOwnedByNpc = true;
            yield return Animate(.24f, _ => { });
            envelope.gameObject.SetActive(false);
            Phase = DeliveryPresentationPhase.Retracting;
            for (int i = 4; i < 8; i++)
            {
                int frame = i;
                yield return Animate(.11f, t => {
                    bag.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(0, -6, (frame - 4 + t) / 4));
                    Stage1Hand(motion.handoff, frame, motion.handGripPixels[frame], motion.handoffScale,
                        target + new Vector2(-20, -100) * (frame - 4 + t));
                });
            }
            hands.gameObject.SetActive(false);
            Phase = DeliveryPresentationPhase.Reacting;
            parkAngry = !result.Success;
            notice.text = DeliveryReadableStyle.DisplayText(response);
            noticeBubble.gameObject.SetActive(true);
            notice.gameObject.SetActive(true);
            yield return Animate(Mathf.Max(.95f, ReactionAudio(result)), _ => { });
            Phase = DeliveryPresentationPhase.Finished;
        }
    }
}
