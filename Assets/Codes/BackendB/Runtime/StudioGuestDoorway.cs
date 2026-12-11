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
        readonly float poseWaist;
        readonly RawImage choi, carriedParcel, lastExpression;
        readonly RectTransform doorHand;
        const int BowEnd = 73, Holding = 74, Smile = 75, Upset = 76;
        internal const float ChoiHandoffDuration = 3.06f;
        const float RelaxExpressionSeconds = .12f;
        internal const float ChoiStandDuration = RelaxExpressionSeconds + 1.55f;
        const float ContactTime = 2.22f;
        bool reached;

        readonly StudioMiniatureCity miniature;
        internal RectTransform Opening => miniature != null ? miniature.Actor : opening;

        internal void ReserveBagPreviewSpace(List<Rect> obstacles, RectTransform root)
        {
            if (miniature != null)
            {
                // 제3대기실은 접근 연출을 마치면 문틀이 화면 밖으로 확대된다. 384px 대기 셀의 인물 외곽만 예약한다.
                var actor = miniature.Actor;
                var cell = actor.rect;
                var body = new Rect(cell.xMin + cell.width * 138 / 384, cell.yMin + cell.height * 4 / 384,
                    cell.width * 116 / 384, cell.height * 220 / 384);
                DeliveryUiLayout.ReserveBounds(obstacles, DeliveryUiLayout.Bounds(actor, body, root));
            }
            else DeliveryUiLayout.Reserve(obstacles, opening, root, 24); // 열린 문짝이 왼쪽 문틀 바깥으로 나오는 폭까지 확보한다.
            DeliveryUiLayout.Reserve(obstacles, bubble, root);
        }

        internal void TickGuest(float dt) => miniature?.Tick(dt);

        internal bool AdvanceOpening(float seconds)
        {
            Swing(Mathf.InverseLerp(.18f, .78f, seconds));
            return miniature != null ? miniature.AdvanceOpening(seconds) : seconds >= .78f;
        }

        internal void Retreat(float progress) => miniature?.Frame(1 - Mathf.Clamp01(progress));
        internal StudioGuestDoorway(RectTransform desk, int room, Stage1DeliveryController scene)
        {
            this.room = room;
            cast = StudioCast.Load();
            var hall = Resources.Load<Texture2D>("Stage5/StudioHall");
            var door = Doors[room - 1];
            const float zoom = 2.85f;
            const float floor = -266;
            doorSize = door.size * zoom;
            // 방 번호, 문틀과 바닥은 복도 원화의 픽셀 비율을 유지한다.
            var center = new Vector2((1086 - door.center.x) * zoom, floor + (door.yMax - 362) * zoom);
            var hallSize = new Vector2(2172, 724) * zoom;
            var corridor = Raw(desk, "StudioHall", hall, new Rect(0,0,1,1), center, hallSize);
            if (room == 3) ExtendThirdRoomWall(corridor);
            else Raw(desk, "HallEnd", hall, new Rect(1,0,-1,1), center + Vector2.right * hallSize.x, hallSize);
            var doorCenter = new Vector2(0, floor + doorSize.y / 2);
            opening = Node(desk, "Doorway", doorCenter, doorSize);
            opening.gameObject.AddComponent<RectMask2D>();
            var interior = Interiors[room-1];
            float width = interior.height * door.width / door.height;
            var crop = new Rect(interior.center.x - width/2, interior.y, width, interior.height);
            var inside = Raw(opening, "Inside", hall, UV(crop), Vector2.zero, doorSize);
            inside.color = new Color(.79f,.76f,.72f);
            Sprite parcel = scene.view.assetPack.envelope;
            if (room == 3)
                miniature = new StudioMiniatureCity(opening, inside, corridor.rectTransform, door, owned);
            else if (room != 2)
            {
                var idle = cast.Guest(room, StudioGuestPose.Idle);
                const int legPixels = 46;
                var feet = Sprite.Create(idle.texture, new Rect(idle.rect.x, idle.rect.y + 4, idle.rect.width, legPixels),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
                owned.Add(feet);
                float legScale = doorSize.y * 1.27f / 384;
                poseWaist = legPixels * legScale;
                legs = Picture(opening, "Feet", feet, new Vector2(0, (poseWaist - doorSize.y) / 2),
                    new Vector2(feet.rect.width * legScale, poseWaist));
                legs.gameObject.SetActive(false);
                guest = Picture(opening, "Resident", idle, Vector2.zero, doorSize);
                SetPose(StudioGuestPose.Idle);
            }
            else
            {
                var sheet = Resources.Load<Texture2D>("Stage5/ChoiDeliveryPoses");
                choi = Raw(opening, "Resident", sheet, ChoiCell(0), Vector2.zero, doorSize);
                // 봉투와 앞쪽 손가락만 담은 120×164 영역은 전신 셀의 좌상단 (104,140)에 등록된다.
                float pixel = doorSize.y / 392;
                carriedParcel = Raw(choi.rectTransform, "HeldParcel", Resources.Load<Texture2D>("Stage5/ChoiCarriedParcel"),
                    ChoiCell(BowEnd), new Vector2(52, -26) * pixel, new Vector2(120, 164) * pixel);
                // 정자세 원화에서 분리한 빈팔. 소매 끝을 회전축으로 삼고 문 안쪽에서 손잡이를 당긴다.
                var arm = Resources.Load<Texture2D>("Stage5/ChoiDoorPull");
                doorHand = Raw(choi.rectTransform, "DoorHand", arm, new Rect(0, 0, 1, 1),
                    new Vector2(-129.74f, 133.35f) * pixel, new Vector2(arm.width, arm.height) * pixel).rectTransform;
                doorHand.pivot = new Vector2(51.26f / arm.width, 1 - 9.65f / arm.height);
                doorHand.gameObject.SetActive(false);
                lastExpression = Raw(choi.rectTransform, "LastExpression", sheet, ChoiCell(Holding), Vector2.zero, doorSize);
                carriedParcel.gameObject.SetActive(false);
                lastExpression.gameObject.SetActive(false);
                // 77번 셀 왼쪽 위에는 손에 얹힌 것과 같은 봉투 원화가 있다.
                parcel = Sprite.Create(sheet, new Rect(5 * 224, 392 - 76, 78, 76),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
                owned.Add(parcel);
            }
            leaf = Raw(opening,"DoorLeaf",hall,UV(door),Vector2.zero,doorSize).rectTransform;
            // 기존 문틀은 보존하고 문짝만 두께가 그려진 각도별 원화로 재생한다.
            // 왼쪽 경첩은 고정하고 오른쪽 손잡이와 래치가 관객 쪽으로 나온다.
            doorFrames = new StudioDoorFrames(leaf.GetComponent<RawImage>(), room, doorSize);
            Swing(0);
            // 3번의 동일한 공용 손 시트와 프레임별 접점을 사용한다. 5번 전용 고정 포즈로 대체하지 않는다.
            motion = scene.firstPerson.stage3Art != null ? scene.firstPerson.stage3Art.playerHands : scene.firstPerson.stage1Art.playerHands;
            envelope = Picture(desk,"CarriedBag",parcel,Vector2.zero,new Vector2(108,110));
            hands = Picture(desk,"CourierHands",motion.handoff[0],Vector2.zero,Vector2.one);
            hands.gameObject.SetActive(false); envelope.gameObject.SetActive(false);
            // 숙인 얼굴이 문 윗부분까지 올라오는 2번 방은 말풍선을 문틀 위에 둔다.
            float speechHeight = room == 2 ? 62 : 84;
            bubble = Node(desk,"Reaction",new Vector2(0,room == 2 ? 325 : room == 3 ? 275 : 243),new Vector2(380,speechHeight));
            StudioFirstPersonHandOff.DarkPanel(bubble);
            line = StudioFirstPersonHandOff.Caption(bubble,"Line","",Vector2.zero,new Vector2(358,room == 2 ? 54 : 72),21);
            bubble.gameObject.SetActive(false);
        }

        static void ExtendThirdRoomWall(RawImage corridor)
        {
            // 러너의 금색 테두리가 꺾이기 직전에 빈 벽을 연장하고, 원래 모서리는 마지막에 한 번만 붙인다.
            const int joinX = 2132, stripPixels = 28, stripCount = 4;
            var hall = corridor.rectTransform;
            float width = corridor.texture.width;
            float scale = hall.rect.width / width;
            float x = hall.rect.xMin + joinX * scale;
            var size = new Vector2(stripPixels * scale, hall.rect.height);
            for (int i = 0; i < stripCount; i++)
            {
                var uv = i % 2 == 0 ? new Rect(joinX / width, 0, -stripPixels / width, 1)
                    : new Rect((joinX - stripPixels) / width, 0, stripPixels / width, 1);
                Raw(hall, "EndWallStrip" + i, corridor.texture, uv, new Vector2(x + size.x / 2, 0), size);
                x += size.x;
            }
            var capUv = new Rect(joinX / width, 0, (width - joinX) / width, 1);
            var capSize = new Vector2((width - joinX) * scale, hall.rect.height);
            Raw(hall, "EndWallCap", corridor.texture, capUv, new Vector2(x + capSize.x / 2, 0), capSize);
        }

        internal void Swing(float open)
        {
            doorFrames.SetOpen(open);
        }

        void SetPose(StudioGuestPose pose)
        {
            var sprite = cast.Guest(room, pose);
            guest.sprite = sprite;
            bool activePose = pose != StudioGuestPose.Idle;
            legs.gameObject.SetActive(activePose);
            float waist = activePose ? poseWaist - 5 : 0;
            float height = doorSize.y * (activePose ? .97f : 1.27f);
            var dimensions = sprite.rect.size * (height / sprite.rect.height);
            guest.rectTransform.sizeDelta = dimensions;
            guest.rectTransform.anchoredPosition = Vector2.up * ((dimensions.y-doorSize.y)*.5f + waist - 5);
        }

        // 224×392 픽셀 셀 전체를 같은 문턱에 등록한다. 자세가 바뀌어도 발과 문틀의 좌표계는 같다.
        static Rect ChoiCell(int index) => new Rect(index % 8 / 8f, (9 - index / 8) / 10f, 1f / 8, 1f / 10);

        internal void ResetChoiHandoff()
        {
            if (choi == null) return;
            choi.uvRect = ChoiCell(0);
            reached = false;
            envelope.gameObject.SetActive(false);
            hands.gameObject.SetActive(false);
        }

        internal void Handoff(float progress)
        {
            if (!reached)
            {
                HideSpeech();
                if (room == 1) SetPose(StudioGuestPose.Reach);
                reached = true;
            }
            float contact = .68f, start = 0;
            if (choi != null)
            {
                float elapsed = progress * ChoiHandoffDuration;
                contact = ContactTime / ChoiHandoffDuration;
                start = .55f / ChoiHandoffDuration;
                choi.uvRect = ChoiCell(progress >= contact ? Holding : Mathf.Min(BowEnd, Mathf.RoundToInt(elapsed * 50)));
            }
            if (miniature != null)
            {
                miniature.Offer(progress);
                contact = .5f / 1.08f; // 수령 시트의 네 번째 셀부터 봉투가 손에 그려져 있다.
            }
            float offering = Mathf.InverseLerp(start, contact, progress);
            float rise = Mathf.SmoothStep(0, 1, offering);
            float retract = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(contact, 1, progress));
            Vector2 target;
            if (choi != null)
            {
                // 검토본의 손바닥과 봉투 중심을 문 기준 픽셀 좌표로 맞춘다.
                float pixel = doorSize.y / 392;
                target = opening.anchoredPosition + Vector2.Lerp(new Vector2(-7, -321), new Vector2(41, -62), rise) * pixel;
                envelope.rectTransform.sizeDelta = new Vector2(78, 76) * pixel;
                envelope.gameObject.SetActive(progress > start && progress < contact);
                hands.gameObject.SetActive(progress > start && progress < 1);
            }
            else
            {
                var gripTarget = new Vector2(30, -85);
                if (miniature != null)
                {
                    var resident = miniature.Actor;
                    // 수령 시트의 두 손 사이로 봉투가 닿도록 카메라 좌표로 변환한다.
                    var handContact = new Vector2(-2, 65) * (resident.rect.height / 384f);
                    gripTarget = (Vector2)opening.parent.InverseTransformPoint(resident.TransformPoint(handContact));
                }
                target = Vector2.Lerp(new Vector2(0,-382), gripTarget, rise);
                envelope.gameObject.SetActive(miniature == null || progress < contact);
                hands.gameObject.SetActive(true);
                envelope.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, .88f, rise);
            }
            envelope.rectTransform.anchoredPosition = target;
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
                _ => "저 잘 보이시죠?"
            };
            bubble.gameObject.SetActive(true);
        }

        internal void HideSpeech() => bubble.gameObject.SetActive(false);

        internal void React(DeliveryResult result)
        {
            hands.gameObject.SetActive(false); envelope.gameObject.SetActive(false);
            if (choi != null) choi.uvRect = ChoiCell(result.Success ? Smile : Upset);
            else if (miniature != null) miniature.React(result.Success);
            else SetPose(result.Success ? StudioGuestPose.Happy : StudioGuestPose.Displeased);
            bool paymentError = result.PaymentPenaltyPercent > 0 && result.FoodMatches;
            line.text = room switch
            {
                1 => result.Success ? "슈트에 딱 하나 빠진 기능이군.\n이 집 재주문 버튼." :
                    paymentError ? "자비스, 영수증 띄워 줘.\n계산이 안 맞는데?" : "자비스, 이게 내 버거야?\n주문 기록 다시 띄워 줘.",
                2 => result.Success ? "딱 맞네요. 어, 발이 먼저!\n또 춤추게 생겼네." :
                    paymentError ? "계산이 한 박자 어긋났네요.\n같이 다시 세 볼까요?" : "잠깐, 제 봉투 맞아요?\n세리머니부터 할 뻔했네.",
                _ => result.Success ? "딱 제 거네요! 감독님,\n한입만 먹고 갈게요!" : "잠깐만요! 제가 주문한 거랑\n다른데요?"
            };
            bubble.gameObject.SetActive(true);
        }

        internal void StandWithParcel(float elapsed)
        {
            if (!carriedParcel.gameObject.activeSelf)
            {
                HideSpeech();
                lastExpression.uvRect = choi.uvRect;
                lastExpression.gameObject.SetActive(true);
                carriedParcel.gameObject.SetActive(true);
            }
            if (lastExpression.gameObject.activeSelf)
            {
                float fade = Mathf.SmoothStep(1, 0, Mathf.Clamp01(elapsed / RelaxExpressionSeconds));
                lastExpression.color = new Color(1, 1, 1, fade);
                if (fade <= 0) lastExpression.gameObject.SetActive(false);
            }
            float rise = Mathf.InverseLerp(RelaxExpressionSeconds, ChoiStandDuration, elapsed);
            int frame = Mathf.RoundToInt((1 - rise) * BowEnd);
            // 검토본의 발이 고정된 자세를 역순으로 재생한다. 봉투도 같은 프레임의 손바닥을 따라간다.
            choi.uvRect = carriedParcel.uvRect = ChoiCell(frame);
        }

        internal void Shut(float progress)
        {
            bubble.gameObject.SetActive(false);
            Swing(1-progress);
        }

        internal void PullWithFreeHand(float reach, float closing)
        {
            doorHand.gameObject.SetActive(true);
            float angle = Mathf.SmoothStep(0, 23, reach) + Mathf.SmoothStep(0, 11, Mathf.InverseLerp(0, .42f, closing));
            doorHand.localRotation = Quaternion.Euler(0, 0, angle);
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
