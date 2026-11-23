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
        readonly Image guest, legs, hands, envelope;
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
            opening.gameObject.AddComponent<RectMask2D>();
            var interior = Interiors[room-1];
            float width = interior.height * door.width / door.height;
            var crop = new Rect(interior.center.x - width/2, interior.y, width, interior.height);
            Raw(opening, "Inside", hall, UV(crop), Vector2.zero, doorSize).color = new Color(.79f,.76f,.72f);
            var idle=cast.Guest(room,StudioGuestPose.Idle);
            float legPixels=room==2?65:46;
            var feet=Sprite.Create(idle.texture,new Rect(idle.rect.x,idle.rect.y+4,idle.rect.width,legPixels),
                Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            owned.Add(feet);
            float legScale=room==2?(doorSize.y+2)/212:doorSize.y*1.27f/384;
            float legHeight=legPixels*legScale;
            legs=Picture(opening,"Feet",feet,new Vector2(0,(legHeight-doorSize.y)/2),
                new Vector2(feet.rect.width*legScale,legHeight));
            poseWaist = legHeight;
            if (room == 2)
            {
                // 대기 자세의 양옆 손은 걷어내고, 전달 자세 아래에 바지와 신발만 잇는다.
                var waistRect = new Rect(idle.rect.x+146, idle.rect.y+69, 85, 31);
                var waist = Sprite.Create(idle.texture,waistRect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
                owned.Add(waist);
                var offset = new Vector2(146+85*.5f-idle.rect.width*.5f,(legPixels+31)*.5f)*legScale;
                Picture(legs.transform,"Waist",waist,offset,waistRect.size*legScale);
                poseWaist += waistRect.height*legScale;
            }
            legs.gameObject.SetActive(false);
            guest = Picture(opening, "Resident", cast.Guest(room, StudioGuestPose.Idle), Vector2.zero, doorSize);
            SetPose(StudioGuestPose.Idle);
            leaf = Raw(opening,"DoorLeaf",hall,UV(door),Vector2.zero,doorSize).rectTransform;
            leaf.pivot = new Vector2(1,.5f);
            leaf.anchoredPosition = Vector2.right * doorSize.x / 2;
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
            leaf.localScale = new Vector3(Mathf.Lerp(1,.045f,Mathf.SmoothStep(0,1,open)),1,1);
        }

        void SetPose(StudioGuestPose pose)
        {
            var sprite = cast.Guest(room,pose);
            var size = sprite.rect.size;
            if (room == 2)
            {
                // 각 384px 셀의 턱끝 아래만 남긴다. 이동/종횡비/문 여닫기와 무관하게 눈·코·입은 그려질 수 없다.
                float top = pose == StudioGuestPose.Idle ? 216f : 165f;
                var visible = new Rect(sprite.rect.x,sprite.rect.y+4,size.x,top-4);
                sprite = Sprite.Create(sprite.texture,visible,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
                owned.Add(sprite);
                size = visible.size;
            }
            guest.sprite = sprite;
            bool activePose = pose != StudioGuestPose.Idle;
            legs.gameObject.SetActive(activePose);
            float waist = activePose ? poseWaist - 5 : 0;
            float height = room == 2 ? doorSize.y + 2 - waist : doorSize.y * (activePose ? .97f : 1.27f);
            var dimensions = size * (height / size.y);
            guest.rectTransform.sizeDelta = dimensions;
            guest.rectTransform.anchoredPosition = Vector2.up * ((dimensions.y-doorSize.y)*.5f + waist - (room == 2 ? 0 : 5));
        }

        internal void Handoff(float progress)
        {
            if (!reached) { HideSpeech(); SetPose(StudioGuestPose.Reach); reached = true; }
            float rise = Mathf.SmoothStep(0,1,Mathf.Clamp01(progress/.68f));
            float retract = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,1,progress));
            envelope.gameObject.SetActive(true); hands.gameObject.SetActive(true);
            float scale = Mathf.Lerp(1.6f,.88f,rise);
            var target = Vector2.Lerp(new Vector2(0,-382), (room == 2 ? new Vector2(-22,135) : new Vector2(30,-85)),rise);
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
            SetPose(result.Success ? StudioGuestPose.Happy : StudioGuestPose.Displeased);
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
