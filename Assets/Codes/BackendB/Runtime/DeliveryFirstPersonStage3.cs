using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CookAndRun.Audio;
namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        public Stage3DeliveryArt stage3Art;
        public Image stage3Background;
        public Image stage3LeftDoor;
        /// <summary>검증/프론트 읽기: 각 문 현재 원화 프레임. 0닫힘/7열림, 추가 원근 변형 없음.</summary>
        public int RightDoorFrame {get;private set;}
        /// <summary>프론트/검증 읽기: 16번지 왼쪽 문 원화 인덱스(0닫힘/7열림). 다른 집에서는 0이다.</summary>
        public int LeftDoorFrame {get;private set;}
        /// <summary>프론트/검증 읽기: 양문 닫기 시트 인덱스(0~7차분/8~15화남), 미시작 -1. 표시만 추적하며 봉투 소유권은 바꾸지 않는다.</summary>
        public int DoubleGatePose {get;private set;}=-1;
        public RectTransform stage3NpcClip;
        public Image stage3Bell;
        public Sprite[] stage3BellFrames;
        public Image stage3GateLeft,stage3GateRight;
        int stage3House;
        float stage3Idle;
        bool stage3DoorstepView;
        Rect stage3DoorstepBag;
        DeliveryInsideKnob insideKnob;
        Stage3DeliveryArt.House House3 => stage3Art.houses[stage3House];
        /// <summary>프론트/B: F 진입 직전 실제 집 슬롯(0~4)을 지정. 다른 스테이지는 무시하며 주문/호출 기록은 변경하지 않는다.</summary>
        public void SelectStage3House(int index) {if(stage3Art!=null && index>=0 && index<stage3Art.houses.Length)stage3House=index;}
        void Pose3(int index,Vector2? foot=null)
        {
            var h=House3;var s=h.npc[index];VisibleNpcFrame=index;
            npc.sprite=s;npc.rectTransform.pivot=h.feet[index]/s.rect.size;
            npc.rectTransform.sizeDelta=s.rect.size*h.npcScale;npc.rectTransform.anchoredPosition=foot??h.foot;
            npc.rectTransform.localScale=Vector3.one;
            npcHead.anchorMin=npcHead.anchorMax=npc.rectTransform.pivot;npcHead.anchoredPosition=new Vector2(0,230*h.npcScale);
        }
        void Door3(int frame,bool left=false)
        {
            OpeningSound(frame>0);var h=House3;var image=left?stage3LeftDoor:door;
            var sprites=left?h.leftDoors:h.doors;var hinges=left?h.leftHinges:h.hinges;
            float scale=left?h.leftPoseScales[0]:h.doorScale;
            image.sprite=sprites[frame];image.rectTransform.pivot=hinges[frame]/sprites[frame].rect.size;
            image.rectTransform.sizeDelta=sprites[frame].rect.size*scale;image.rectTransform.localScale=Vector3.one;
            image.rectTransform.anchoredPosition=left?h.leftHinge:h.hinge;
            if(!left && insideKnob!=null) {
                insideKnob.gameObject.SetActive(stage3House!=4 && frame>=4);
                if(stage3House!=4)insideKnob.Register(h.doors[0],h.insideKnobPixels,Contact3(frame),16*scale*Mathf.InverseLerp(3,7,frame));
            }
            if(left)LeftDoorFrame=frame;else RightDoorFrame=frame;
            DoorIsClosed=RightDoorFrame==0 && (stage3House!=4 || LeftDoorFrame==0);
        }
        Vector2 Contact3(int frame,bool left=false)
        {
            var h=House3;return left?h.leftHinge+(h.leftContacts[frame]-h.leftHinges[frame])*h.leftPoseScales[0]:
                h.hinge+(h.doorContacts[frame]-h.hinges[frame])*h.doorScale;
        }
        void Double3(int frame,Vector2 foot)
        {
            var h=House3;var s=h.doubleClose[frame];DoubleGatePose=frame;VisibleNpcFrame=frame;
            npc.sprite=s;npc.rectTransform.pivot=h.doubleFeet[frame]/s.rect.size;
            npc.rectTransform.sizeDelta=s.rect.size*h.doubleScale;npc.rectTransform.anchoredPosition=foot;
            npc.rectTransform.localScale=Vector3.one;npcHead.anchorMin=npcHead.anchorMax=npc.rectTransform.pivot;
            npcHead.anchoredPosition=Vector2.up*(250*h.doubleScale);
        }
        void OpenStage3(bool available)
        {
            RestoreStage3BellHand();Stage3SpokenLine="";Stage3ReadingSeconds=0;
            stage3DoorstepView=false;
            BellPressTick=BellSoundTick=-1;
            var h=House3;overlay.SetActive(true);stage3Background.sprite=h.background;
            if(insideKnob==null) {
                var child=composition.Find("InsideDoorHandle");
                if(child!=null)insideKnob=child.GetComponent<DeliveryInsideKnob>();
                else {
                    insideKnob=new GameObject("InsideDoorHandle",typeof(RectTransform),typeof(CanvasRenderer),typeof(DeliveryInsideKnob)).GetComponent<DeliveryInsideKnob>();
                    insideKnob.transform.SetParent(composition,false);
                    insideKnob.transform.SetSiblingIndex(door.transform.GetSiblingIndex());insideKnob.material=door.material;
                }
            }
            if(stage3Bell!=null){stage3Bell.rectTransform.anchoredPosition=h.bell;stage3Bell.sprite=stage3BellFrames[0];}
            stage3NpcClip.anchoredPosition=h.npcOpening.center;stage3NpcClip.sizeDelta=h.npcOpening.size;
            ((RectTransform)npc.transform.parent).anchoredPosition=-h.npcOpening.center;
            if(stage3GateLeft!=null){stage3GateLeft.transform.parent.gameObject.SetActive(stage3House==4);stage3GateRight.transform.parent.gameObject.SetActive(stage3House==4);}
            stage3LeftDoor.gameObject.SetActive(stage3House==4);
            if(doorProjection!=null)doorProjection.enabled=false;
            DoubleGatePose=-1;LeftDoorFrame=RightDoorFrame=0;
            Phase=DeliveryPresentationPhase.Choosing;DoorHandleContacted=ExitFullyOccluded=false;
            EnvelopeOwnedByNpc=BagGrounded=false;TransferContinuityError=0;stage3Idle=0;
            GroundContactTick=GroundReleaseTick=-1;KnockContacts=BellSoundCount=0;
            hands.gameObject.SetActive(false);rightHand.gameObject.SetActive(false);envelope.gameObject.SetActive(false);
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            envelope.transform.SetParent(composition,false);envelope.rectTransform.localScale=Vector3.one;
            Pose3(0);npc.gameObject.SetActive(available);Door3(available?7:0);if(stage3House==4)Door3(available?7:0,true);TickStage3();DeliveryUiLayout.SyncResidentialHud();
        }
        void TickStage3()
        {
            var area=((RectTransform)overlay.transform).rect;
            float fit=Mathf.Min(area.width/1280,area.height/720);
            composition.localScale=Vector3.one*(fit*House3.framingScale);composition.anchoredPosition=House3.framingOffset*fit;
            if(stage3DoorstepView) {
                // 확대 구도에서도 봉투 밑면과 접지 그림자가 화면 안에 남도록 장면 전체의 시선을 내린다.
                // 봉투만 위로 옮기면 바닥에서 뜨므로 문/보도/봉투의 상대 좌표는 그대로 유지한다.
                float bottom=stage3DoorstepBag.yMin*composition.localScale.y+composition.anchoredPosition.y;
                float safeBottom=area.yMin+24*fit;
                composition.anchoredPosition+=Vector2.up*Mathf.Max(0,safeBottom-bottom);
            }
            if(Phase==DeliveryPresentationPhase.Choosing && npc.gameObject.activeSelf) {
                stage3Idle+=Time.deltaTime;int[] blink={0,1,2,1,0};
                Pose3(stage3Idle%4<.5f?blink[Mathf.Min(4,(int)(stage3Idle%4/.1f))]:0);
            }
            LayoutSpeech();
        }
        /// <summary>프론트 배치/검증 읽기: 현재 원화의 실제 알파 영역에서 얼굴 위쪽 44%를 root 좌표로 반환한다.
        /// 원화 셀 여백과 마스크를 인물 크기로 오인하지 않으며 주문/포즈를 변경하지 않는다.</summary>
        public Rect Stage3FaceBounds(RectTransform root)
        {
            var h=House3;bool doublePose=DoubleGatePose>=0;
            var b=doublePose?h.doubleOpaque[DoubleGatePose]:h.npcOpaque[VisibleNpcFrame];
            var foot=doublePose?h.doubleFeet[DoubleGatePose]:h.feet[VisibleNpcFrame];float scale=doublePose?h.doubleScale:h.npcScale;
            b.yMin+=b.height*.56f;
            return DeliveryUiLayout.Bounds(npc.rectTransform,new Rect((b.min-foot)*scale,b.size*scale),root);
        }
        int stage3BellHandSibling=-1;
        void RestoreStage3BellHand()
        {
            if(stage3BellHandSibling<0)return;
            hands.transform.SetSiblingIndex(stage3BellHandSibling);stage3BellHandSibling=-1;
        }
        /// <summary>프론트/검증 읽기: 공통 벨 원화의 실제 하단 누름 버튼을 합성 좌표로 변환한 점.
        /// 현관이 열린 뒤 읽으며 벨 중앙/전체 이미지 여백을 접점으로 사용하지 않는다. 판정/호출 이력은 변경하지 않는다.</summary>
        public Vector2 Stage3BellContact {
            get {
                var r=stage3Bell.rectTransform;var sprite=stage3Bell.sprite;var drawn=r.rect;
                if(stage3Bell.preserveAspect) {
                    float fit=Mathf.Min(drawn.width/sprite.rect.width,drawn.height/sprite.rect.height);
                    drawn=new Rect(drawn.center-sprite.rect.size*fit*.5f,sprite.rect.size*fit);
                }
                var point=drawn.min+Vector2.Scale(stage3Art.playerHands.cutscenePack.buttonPixel/sprite.rect.size,drawn.size);
                return composition.InverseTransformPoint(r.TransformPoint(point));
            }
        }
        IEnumerator CallStage3(DeliveryAction action)
        {
            Phase=DeliveryPresentationPhase.Calling;var m=stage3Art.playerHands;var h=House3;
            if(action==DeliveryAction.Bell) {
                var pack=m.cutscenePack;var contact=Stage3BellContact;bool pressed=false;
                stage3BellHandSibling=hands.transform.GetSiblingIndex();hands.transform.SetAsLastSibling();
                var far=contact+new Vector2(45,-460);var near=contact+Vector2.down*64;
                for(int i=0;i<4;i++) {
                    int f=i;Vector2 from=i==0?far:i==1?near:contact,to=i==0?near:i==3?far:contact;
                    if(i==3)stage3Bell.sprite=stage3BellFrames[0];
                    yield return Animate(i==0?.24f:i==1?.20f:i==2?.16f:.28f,t=>{
                        Stage1Hand(pack.bellHands,f,pack.bellFingertips[f],pack.bellHandScale,Vector2.Lerp(from,to,t));
                        if(f==1 && t>=1 && !pressed) {
                            pressed=true;stage3Bell.sprite=stage3BellFrames[1];
                            BellPressTick=BellSoundTick=Time.frameCount;BellSoundCount++;Sound(bellSound,SoundCue.Bell);
                        }
                    });
                }
                hands.gameObject.SetActive(false);RestoreStage3BellHand();
            } else {
                Vector2 hit=h.knock;float[] y={-440,-100,-18,0,-25,0,-100,-500};
                for(int i=0;i<8;i++) {
                    int f=i;Vector2 from=hit+Vector2.up*(i==0?-540:y[i-1]),to=hit+Vector2.up*y[i];
                    yield return Animate(m.knockSeconds[i],t=>Stage1Hand(m.knock,f,m.knockContactPixels[f],m.knockScale,Vector2.Lerp(from,to,t)));
                    if(i==3||i==5){KnockContacts++;LastKnockContact=hit;Sound(knockSound,SoundCue.KnockTap);}
                }
            }
            yield return RevealRegisteredEntrance(true,()=>{npc.gameObject.SetActive(true);Pose3(0);},f=>{Door3(f);if(stage3House==4)Door3(f,true);});
        }
        IEnumerator DeliverStage3(DeliveryResult result,string response)
        {
            var h=House3;var m=stage3Art.playerHands;bool ground=(result.Actions&DeliveryAction.Door)!=0;
            Phase=DeliveryPresentationPhase.Offering;Sound(deliverySound,SoundCue.Handoff);
            // 벽 옆 등록점에서 문 쪽으로 옮기고 보도 앞쪽에 내려놓아 깊이를 구분한다.
            Rect b=h.receivedBag;Vector2 target=ground?h.groundBag+new Vector2(-86,-54):h.foot+(b.center-h.feet[19])*h.npcScale;
            // 수령 원화에서 잘라낸 소품은 옆면이 없으므로 바닥에는 기존의 온전한 내려놓기 시트를 쓴다.
            var groundSprite=ground?DoorstepBagSprite:null;
            var visible=ground?new Rect(Vector2.zero,groundSprite.rect.size):stage3Art.bagOpaque;
            Vector2 bagSize=ground?new Vector2(97.5f*visible.width/visible.height,97.5f):b.size*h.npcScale;
            if(ground) {
                stage3DoorstepBag=new Rect(target-bagSize*.5f,bagSize);
                stage3DoorstepView=true;TickStage3();BringDoorstepBagForward();
            }
            var r=envelope.rectTransform;r.pivot=Vector2.one*.5f;r.sizeDelta=bagSize;
            envelope.sprite=ground?groundSprite:stage3Art.bag;
            if(visible.width>0){
                Vector2 size=r.sizeDelta;float a=Mathf.Abs(ground?0:h.receivedBagAngle)*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a);
                Vector2 local=new Vector2((size.x*c-size.y*s)/(c*c-s*s),(size.y*c-size.x*s)/(c*c-s*s));
                r.pivot=visible.center/envelope.sprite.rect.size;r.sizeDelta=Vector2.Scale(envelope.sprite.rect.size,local/visible.size);
            }
            r.localRotation=Quaternion.Euler(0,0,ground?0:h.receivedBagAngle);r.localScale=Vector3.one;envelope.gameObject.SetActive(true);
            if(!ground)Pose3(3);
            Vector2 from=new Vector2(0,-460);
            for(int i=0;i<4;i++) {
                int f=i;Vector2 a=Vector2.Lerp(from,target,i/4f),z=Vector2.Lerp(from,target,(i+1)/4f);
                yield return Animate(.2f,t=>{r.anchoredPosition=Vector2.Lerp(a,z,t);Stage1Hand(ground?m.place:m.handoff,f,ground?m.placeGripPixels[f]:m.handGripPixels[f],ground?m.placeScale:m.handoffScale,r.anchoredPosition);});
            }
            if(!ground){Phase=DeliveryPresentationPhase.Receiving;Pose3(19);envelope.gameObject.SetActive(false);EnvelopeOwnedByNpc=true;SharedSupportSeconds=.16f;}
            else {BagGrounded=true;GroundContactTick=Time.frameCount;ShowPlacedBagShadow(target+Vector2.down*(bagSize.y*.5f),bagSize.x);}
            yield return Animate(.16f,t=>{});
            Phase=DeliveryPresentationPhase.Retracting;
            for(int i=4;i<8;i++) {
                if(ground && i==4)GroundReleaseTick=Time.frameCount;
                int f=i;yield return Animate(.13f,t=>Stage1Hand(ground?m.place:m.handoff,f,ground?m.placeGripPixels[f]:m.handGripPixels[f],ground?m.placeScale:m.handoffScale,target+Vector2.down*((f-4+t)*110)));
            }
            hands.gameObject.SetActive(false);if(!ground){Pose3(4);yield return Animate(.15f,t=>{});Pose3(result.Success?5:6);}
            Phase=DeliveryPresentationPhase.Reacting;
            yield return null;
            BeginStage3Reaction(result);yield return Animate(Stage3ReadingSeconds,t=>LayoutSpeech());
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            if(!ground) {
                if(stage3House==4)yield return CloseBoth3(!result.Success);
                else {
                    bool left=Contact3(7).x>=h.foot.x;int start=left?(result.Success?7:10):(result.Success?13:16);
                    Phase=DeliveryPresentationPhase.Turning;
                    Pose3(start);yield return Animate(.24f,t=>{});
                    Pose3(start+1);yield return Animate(.22f,t=>{});
                    // 화난 셀의 인물은 원본 셀 안에서 옆으로 이동해 있다. 절대 픽셀을 섞지 않고 발 기준 같은 손 접점을 읽는다.
                    var hand=h.foot+(left?h.leftReach-h.feet[8]:h.rightReach-h.feet[14])*h.npcScale;
                    DoorHandleContacted=Vector2.Distance(hand,Contact3(7))<24;
                    yield return Animate(.14f,t=>{});Phase=DeliveryPresentationPhase.ClosingDoor;Pose3(start+2);
                    Door3(6);yield return Animate(.14f,t=>{});
                    // 첫 당김 뒤 손을 놓는다. 남은 회전은 같은 문짝의 관성으로 진행하며 봉투 팔/발은 유지한다.
                    // 12번지는 당김 포즈의 봉투/상체를 유지한다. 준비 자세로 되감으면 빈손과 봉투가 함께 튄다.
                    if(h.address!="12")Pose3(start);
                    for(int f=5;f>=0;f--){Door3(f);yield return Animate(.10f,t=>{});}
                }
                ExitFullyOccluded=DoorIsClosed;if(ExitFullyOccluded)npc.gameObject.SetActive(false);
            }
            Door3(0);if(stage3House==4)Door3(0,true);Phase=DeliveryPresentationPhase.Finished;
        }
        IEnumerator CloseBoth3(bool angry)
        {
            var h=House3;int o=angry?8:0;Phase=DeliveryPresentationPhase.Turning;
            Double3(o,h.foot);yield return Animate(.24f,t=>{});
            Double3(o+1,h.foot);yield return Animate(.38f,t=>{});
            Double3(o+2,h.rightCloseFoot);yield return Animate(.22f,t=>{});
            DoorHandleContacted=Vector2.Distance(h.rightCloseFoot+(h.doubleRightHand-h.doubleFeet[2])*h.doubleScale,Contact3(7))<24;
            Phase=DeliveryPresentationPhase.ClosingDoor;Double3(o+3,h.rightCloseFoot);
            // 오른쪽만 먼저 닫는다. 왼쪽은 7번 열린 포즈로 고정한다.
            for(int f=6;f>=0;f--){Door3(f);yield return Animate(.11f,t=>{});}
            Phase=DeliveryPresentationPhase.Turning;
            yield return Animate(.65f,t=>Double3(o+4,Vector2.Lerp(h.rightCloseFoot,h.leftCloseFoot,t)));
            Double3(o+5,h.leftCloseFoot);yield return Animate(.24f,t=>{});
            Double3(o+6,h.leftCloseFoot);yield return Animate(.22f,t=>{});
            Phase=DeliveryPresentationPhase.ClosingDoor;Double3(o+7,h.leftCloseFoot);
            // 같은 NPC 왼손. 오른팔 봉투 소유권은 수령 이후 끝까지 바꾸지 않는다.
            for(int f=6;f>=0;f--){Door3(f,true);yield return Animate(.11f,t=>{});}
        }
    }
}
