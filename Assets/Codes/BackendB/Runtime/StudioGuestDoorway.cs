using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    // 스튜디오 파노라마의 같은 문·실내를 1인칭으로 확대한다. 원본 좌표는 위에서부터 센 픽셀이다.
    sealed class StudioGuestDoorway
    {
        static readonly Rect[] Doors = {
            new Rect(434, 350, 126, 198), new Rect(1160, 352, 112, 196), new Rect(1951, 351, 134, 197)
        };
        static readonly Rect[] Interiors = {
            new Rect(92, 350, 274, 164), new Rect(780, 349, 314, 167), new Rect(1436, 350, 444, 167)
        };
        readonly List<Sprite> owned = new List<Sprite>();
        readonly int room;
        readonly StudioCast cast;
        readonly RectTransform opening, leaf;
        readonly StudioDoorFrames doorFrames;
        readonly Image guest, legs, hands, envelope;
        readonly DeliveryFirstPersonMotionPack motion;
        readonly Vector2 doorSize;
        readonly Text line;
        readonly RectTransform bubble;
        readonly float floor, poseWaist;
        const float GiantStandingZoom = 2.08f;
        bool reached;

        internal RectTransform Opening => opening;
        internal StudioGuestDoorway(RectTransform desk, int room, Stage1DeliveryController scene)
        {
            this.room = room;
            cast = StudioCast.Load();
            var hall = Resources.Load<Texture2D>("Stage5/StudioHall");
            var door = Doors[room - 1];
            const float zoom = 2.85f;
            floor = -266;
            doorSize = door.size * zoom;
            // 방 번호와 원래 문틀, 카펫을 같은 픽셀 비율로 유지한다. 3번 문 밖은 같은 벽 원화를 반사해 연장한다.
            var center = new Vector2((1086 - door.center.x) * zoom, floor + (door.yMax - 362) * zoom);
            var hallSize = new Vector2(2172, 724) * zoom;
            Raw(desk, "StudioHall", hall, new Rect(0,0,1,1), center, hallSize);
            Raw(desk, "HallEnd", hall, new Rect(1,0,-1,1), center + Vector2.right * hallSize.x, hallSize);
            var doorCenter = new Vector2(0, floor + doorSize.y / 2);
            opening = Node(desk, "Doorway", doorCenter, doorSize);
            opening.gameObject.AddComponent<RectMask2D>();
            var interior = Interiors[room-1];
            float width = interior.height * door.width / door.height;
            var crop = new Rect(interior.center.x - width/2, interior.y, width, interior.height);
            Raw(opening, "Inside", hall, UV(crop), Vector2.zero, doorSize).color = new Color(.79f,.76f,.72f);
            var idle=cast.Guest(room,StudioGuestPose.Idle);
            if (room != 2)
            {
                const int legPixels = 46;
                var feet = Sprite.Create(idle.texture, new Rect(idle.rect.x, idle.rect.y + 4, idle.rect.width, legPixels),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
                owned.Add(feet);
                float legScale = doorSize.y * 1.27f / 384;
                poseWaist = legPixels * legScale;
                legs = Picture(opening, "Feet", feet, new Vector2(0, (poseWaist - doorSize.y) / 2),
                    new Vector2(feet.rect.width * legScale, poseWaist));
                legs.gameObject.SetActive(false);
            }
            guest = Picture(opening, "Resident", cast.Guest(room, StudioGuestPose.Idle), Vector2.zero, doorSize);
            SetPose(StudioGuestPose.Idle);
            leaf = Raw(opening,"DoorLeaf",hall,UV(door),Vector2.zero,doorSize).rectTransform;
            // 기존 문틀은 보존하고 문짝만 두께가 그려진 각도별 원화로 재생한다.
            // 왼쪽 경첩은 고정하고 오른쪽 손잡이와 래치가 관객 쪽으로 나온다.
            doorFrames = new StudioDoorFrames(leaf.GetComponent<RawImage>(), room, doorSize);
            Swing(0);
            // 3번의 동일한 공용 손 시트와 프레임별 접점을 사용한다. 5번 전용 고정 포즈로 대체하지 않는다.
            motion = scene.firstPerson.stage3Art != null ? scene.firstPerson.stage3Art.playerHands : scene.firstPerson.stage1Art.playerHands;
            envelope = Picture(desk,"CarriedBag",scene.view.assetPack.envelope,Vector2.zero,new Vector2(108,110));
            hands = Picture(desk,"CourierHands",motion.handoff[0],Vector2.zero,Vector2.one);
            hands.gameObject.SetActive(false); envelope.gameObject.SetActive(false);
            bubble = Node(desk,"Reaction",new Vector2(0,243),new Vector2(380,84));
            StudioFirstPersonHandOff.DarkPanel(bubble);
            line = StudioFirstPersonHandOff.Caption(bubble,"Line","",Vector2.zero,new Vector2(358,72),21);
            bubble.gameObject.SetActive(false);
        }

        internal void Swing(float open)
        {
            doorFrames.SetOpen(open);
        }

        void SetPose(StudioGuestPose pose)
        {
            // 최홍만은 등장과 수령에 같은 전신을 쓴다. 봉투가 닿은 뒤에만 표정이 바뀐다.
            var sprite = cast.Guest(room, room == 2 && pose == StudioGuestPose.Idle ? StudioGuestPose.Reach : pose);
            guest.sprite = sprite;
            if (room == 2)
            {
                // 같은 전신을 발바닥 기준으로 배치한다. 대기 자세의 얼굴은 실제 문의 마스크 위에 있다.
                var rect = guest.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
                guest.preserveAspect = true;
                PositionGiant(pose == StudioGuestPose.Idle ? GiantStandingZoom : 1);
                return;
            }
            bool activePose = pose != StudioGuestPose.Idle;
            legs.gameObject.SetActive(activePose);
            float waist = activePose ? poseWaist - 5 : 0;
            float height = doorSize.y * (activePose ? .97f : 1.27f);
            var dimensions = sprite.rect.size * (height / sprite.rect.height);
            guest.rectTransform.sizeDelta = dimensions;
            guest.rectTransform.anchoredPosition = Vector2.up * ((dimensions.y-doorSize.y)*.5f + waist - 5);
        }

        // 320×400 셀에서 바닥은 위에서 391px, 머리 위 왼손 손마디는 12px 지점이다.
        // 숙이고 나면 모든 컷에서 같은 문틀·바닥을 짚는다. 반대쪽 빈손에만 봉투가 접근한다.
        void PositionGiant(float zoom)
        {
            float pixelsToDoor = (doorSize.y + 10) / (391 - 12);
            var body = guest.rectTransform;
            body.sizeDelta = guest.sprite.rect.size * pixelsToDoor;
            body.localScale = new Vector3(zoom, zoom, 1);
            // 열린 문짝의 우측 가장자리와 오른쪽 문설주 사이에 쥔 손과 양쪽 눈이 함께 보인다.
            body.anchoredPosition = new Vector2(20, -9 * pixelsToDoor * zoom);
        }

        Vector2 GiantParcelCenter(float retract)
        {
            // 빈 손바닥 위에 올린 뒤, 반응 컷에 그려진 봉투 중심으로 살짝 당긴다 (원화 좌상단 기준).
            var pixel = Vector2.Lerp(new Vector2(174, 264), new Vector2(162, 250), retract);
            var size = guest.rectTransform.sizeDelta * guest.rectTransform.localScale.x;
            return new Vector2(guest.rectTransform.anchoredPosition.x + (pixel.x / 320 - .5f) * size.x,
                floor + guest.rectTransform.anchoredPosition.y + (1 - pixel.y / 400) * size.y);
        }

        internal void Handoff(float progress)
        {
            if (!reached)
            {
                HideSpeech();
                if (room != 2) SetPose(StudioGuestPose.Reach);
                reached = true;
            }
            bool giant = room == 2;
            if (giant)
            {
                // 한 장의 전신만 움직여 큰 손과 얼굴이 겹치거나 배경이 몸에 비치지 않게 한다.
                float bow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .68f, progress));
                PositionGiant(Mathf.Lerp(GiantStandingZoom, 1, bow));
            }
            float contact = giant ? .82f : .68f;
            float rise = Mathf.SmoothStep(0,1,Mathf.InverseLerp(giant ? .23f : 0, contact, progress));
            float retract = Mathf.SmoothStep(0,1,Mathf.InverseLerp(contact,1,progress));
            envelope.gameObject.SetActive(true); hands.gameObject.SetActive(true);
            float scale = Mathf.Lerp(1.6f,room == 2 ? .75f : .88f,rise);
            var target = Vector2.Lerp(new Vector2(0,-382), room == 2 ? GiantParcelCenter(retract) : new Vector2(30,-85),rise);
            envelope.rectTransform.anchoredPosition = target;
            envelope.rectTransform.localScale = Vector3.one * scale;
            // 3번처럼 0~3 내밀기, 4~7 놓기/회수로 이어 재생한다. 큰 NPC가 숙이는 동안은 손을 준비한 채 기다린다.
            float offering = Mathf.InverseLerp(giant ? .23f : 0, contact, progress);
            int frame = progress < contact ? Mathf.Min(3, (int)(offering * 4)) : 4 + Mathf.Min(3, (int)(Mathf.InverseLerp(contact, 1, progress) * 4));
            frame = Mathf.Min(frame, motion.handoff.Length - 1, motion.handGripPixels.Length - 1);
            var sprite = motion.handoff[frame];
            var grip = motion.handGripPixels[frame];
            hands.sprite = sprite;
            var rect = hands.rectTransform;
            rect.pivot = sprite.pivot / sprite.rect.size;
            rect.sizeDelta = sprite.rect.size * motion.handoffScale;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = target - (grip - sprite.pivot) * motion.handoffScale + Vector2.down * (14 + 350 * retract);
        }

        internal void Greet()
        {
            line.text = room switch
            {
                1 => "기자 회견은 잠깐 미루죠.\n버거부터 받을게요.",
                2 => "여기요, 조금만 위로요.\n아, 제가 손을 내릴게요.",
                _ => "사장님, 어디 한번 볼까요?\n봉투 이쪽으로 줘 봐요."
            };
            bubble.gameObject.SetActive(true);
        }

        internal void HideSpeech() => bubble.gameObject.SetActive(false);

        internal void React(DeliveryResult result)
        {
            hands.gameObject.SetActive(false); envelope.gameObject.SetActive(false);
            SetPose(result.Success ? StudioGuestPose.Happy : StudioGuestPose.Displeased);
            if (room == 2) bubble.anchoredPosition = new Vector2(367, 162);
            bool paymentError = result.PaymentPenaltyPercent > 0 && result.FoodMatches;
            line.text = room switch
            {
                1 => result.Success ? "슈트에 딱 하나 빠진 기능이군.\n이 집 재주문 버튼." :
                    paymentError ? "자비스, 영수증 띄워 줘.\n계산이 안 맞는데?" : "자비스, 이게 내 버거야?\n주문 기록 다시 띄워 줘.",
                2 => result.Success ? "딱 맞네요. 어, 발이 먼저!\n또 춤추게 생겼네." :
                    paymentError ? "계산이 한 박자 어긋났네요.\n같이 다시 세 볼까요?" : "잠깐, 제 봉투 맞아요?\n세리머니부터 할 뻔했네.",
                _ => result.Success ? "패티 즙을 빵이 딱 받아 주네.\n사장님, 이거 또 먹겠는데요?" :
                    paymentError ? "사장님, 음식은 맞는데유.\n영수증하고 계산이 달라요." : "사장님, 봉투 한번 봐 봐유.\n제가 적은 거랑 다르잖아요."
            };
            bubble.gameObject.SetActive(true);
        }

        internal void Shut(float progress)
        {
            bubble.gameObject.SetActive(false);
            Swing(1-progress);
        }
        internal void Dispose() { foreach(var sprite in owned) Object.Destroy(sprite); }
        static Rect UV(Rect r) => new Rect(r.x/2172,(724-r.yMax)/724,r.width/2172,r.height/724);
        static RectTransform Node(Transform p,string n,Vector2 pos,Vector2 size) =>
            StudioFirstPersonHandOff.Rect(p,n,pos,size);
        static Image Picture(Transform p,string n,Sprite s,Vector2 pos,Vector2 size) =>
            DeliverySharedArtwork.Picture(p,n,s,pos,size);
        static RawImage Raw(Transform p,string n,Texture texture,Rect uv,Vector2 pos,Vector2 size)
        {
            var image = Node(p,n,pos,size).gameObject.AddComponent<RawImage>();
            image.texture=texture; image.uvRect=uv; image.raycastTarget=false;
            return image;
        }
    }
}
