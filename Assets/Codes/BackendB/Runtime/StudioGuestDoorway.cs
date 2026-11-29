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
        readonly RectMask2D doorMask;
        readonly Image guest, legs, hands, envelope, standingGiant;
        readonly DeliveryFirstPersonMotionPack motion;
        readonly Vector2 doorSize;
        readonly Text line;
        readonly RectTransform bubble;
        readonly float floor, poseWaist;
        bool reached;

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
            doorMask = opening.gameObject.AddComponent<RectMask2D>();
            // 최홍만의 손가락 한 마디가 금색 윗문틀 앞으로 걸쳐 보일 공간.
            if (room == 2) doorMask.padding = new Vector4(0, 0, 0, -16);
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
            if (room == 2)
            {
                // 수령 동작의 첫 프레임은 방금까지 보던 전신 그림과 정확히 이어진다.
                standingGiant = Object.Instantiate(guest, opening);
                standingGiant.name = "StandingPose";
                standingGiant.gameObject.SetActive(false);
            }
            leaf = Raw(opening,"DoorLeaf",hall,UV(door),Vector2.zero,doorSize).rectTransform;
            // 기존 문틀은 보존하고 문짝만 두께가 그려진 각도별 원화로 재생한다.
            // 왼쪽 경첩은 고정하고 오른쪽 손잡이와 래치가 관객 쪽으로 나온다.
            doorFrames = new StudioDoorFrames(leaf.GetComponent<RawImage>(), room, doorSize);
            Swing(0);
            motion = scene.firstPerson.stage1Art.playerHands;
            envelope = Picture(desk,"CarriedBag",scene.view.assetPack.envelope,Vector2.zero,new Vector2(108,110));
            hands = Picture(desk,"CourierHands",motion.handoff[3],Vector2.zero,Vector2.one);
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
            var sprite = cast.Guest(room,pose);
            guest.sprite = sprite;
            if (room == 2)
            {
                // 같은 전신을 발바닥 기준으로 배치한다. 대기 자세의 얼굴은 실제 문의 마스크 위에 있다.
                var rect = guest.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
                guest.preserveAspect = true;
                if (pose == StudioGuestPose.Idle)
                {
                    float scale = doorSize.y / 210f;
                    rect.sizeDelta = sprite.rect.size * scale;
                    rect.anchoredPosition = Vector2.down * (5 * scale);
                }
                else SetBracedBody(sprite, 1);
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
        void SetBracedBody(Sprite sprite, float zoom)
        {
            guest.sprite = sprite;
            float pixelsToDoor = (doorSize.y + 10) / (391 - 12);
            guest.rectTransform.sizeDelta = sprite.rect.size * pixelsToDoor;
            guest.rectTransform.localScale = new Vector3(zoom, zoom, 1);
            guest.rectTransform.anchoredPosition = new Vector2(-8, -9 * pixelsToDoor * zoom);
        }

        // 숙이면서 문밖으로 나오는 어깨·손은 문틀 앞에, 문 안의 배경은 원래 크기로 그린다.
        void SetLeanClearance(float lean)
        {
            float overhang = (guest.rectTransform.rect.width - doorSize.x) * .5f * lean;
            doorMask.padding = new Vector4(-overhang, 0, -overhang, -16);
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
                else leaf.SetSiblingIndex(guest.transform.GetSiblingIndex());
                reached = true;
            }
            bool giant = room == 2;
            if (giant)
            {
                // 발바닥을 기준으로 전신 원화 전체를 같은 비율로 움직인다.
                // 얼굴이 문 위에 있을 때 받는 자세로 전환하고, 봉투가 닿기 전에 문틀을 짚는다.
                float bow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .68f, progress));
                var pose = progress < .12f ? cast.giantBrace : cast.Guest(room, StudioGuestPose.Reach);
                SetBracedBody(pose, Mathf.Lerp(1.82f, 1, bow));
                SetLeanClearance(bow);
                float reveal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .12f, progress));
                standingGiant.gameObject.SetActive(reveal < 1);
                standingGiant.color = new Color(1, 1, 1, 1 - reveal);
                guest.color = new Color(1, 1, 1, reveal);
            }
            float contact = giant ? .82f : .68f;
            float rise = Mathf.SmoothStep(0,1,Mathf.InverseLerp(giant ? .23f : 0, contact, progress));
            float retract = Mathf.SmoothStep(0,1,Mathf.InverseLerp(contact,1,progress));
            envelope.gameObject.SetActive(true); hands.gameObject.SetActive(true);
            float scale = Mathf.Lerp(1.6f,room == 2 ? .75f : .88f,rise);
            var target = Vector2.Lerp(new Vector2(0,-382), room == 2 ? GiantParcelCenter(retract) : new Vector2(30,-85),rise);
            envelope.rectTransform.anchoredPosition = target;
            envelope.rectTransform.localScale = Vector3.one * scale;
            var sprite = motion.handoff[3];
            var grip = motion.handGripPixels[3];
            var rect = hands.rectTransform;
            rect.sizeDelta = sprite.rect.size * scale;
            rect.anchoredPosition = target - (grip - sprite.rect.size*.5f)*scale + Vector2.down*(14+350*retract);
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
            if (standingGiant != null)
            {
                standingGiant.gameObject.SetActive(false);
                guest.color = Color.white;
            }
            SetPose(result.Success ? StudioGuestPose.Happy : StudioGuestPose.Displeased);
            if (room == 2)
            {
                SetLeanClearance(1);
                bubble.anchoredPosition = new Vector2(367, 162);
            }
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
            if (room == 2)
            {
                leaf.SetAsLastSibling();
                SetLeanClearance(1 - Mathf.SmoothStep(0, 1, progress));
            }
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
