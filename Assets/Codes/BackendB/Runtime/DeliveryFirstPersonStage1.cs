using System.Collections;
using CookAndRun.Audio;
using UnityEngine;

namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        /// <summary>프론트: Stage1 전용 원화 팩. null이면 기존 튜토리얼 표시를 그대로 사용한다.</summary>
        public Stage1DeliveryArt stage1Art;
        int stage1Customer;
        bool stage1Failed;
        float stage1IdleTime;
        Sprite stage1LeftGrip,stage1RightGrip,stage1CarriedBag;
        int stage1BagCustomer=-1;
        Rect stage1BagPixels;
        Stage1DeliveryArt.Customer Stage1Customer => stage1Art.customers[stage1Customer];
        /// <summary>프론트/B: 현관 진입 전에 101~105호에 해당하는 고정 주민 인덱스(0~4)를 설정한다.
        /// 잘못된 값은 NPC를 숨기며 주문·정산은 변경하지 않는다.</summary>
        public void SelectStage1Customer(int index) { stage1Customer=index; }
        bool HasStage1Customer => stage1Art!=null && stage1Customer>=0 && stage1Customer<stage1Art.customers.Length;
        /// <summary>검증/프론트 읽기: 현재 표시 인물. 실제 현관 기준이며 선택 영수증과 무관하다.</summary>
        public int Stage1CustomerIndex => stage1Customer;
        /// <summary>현관 Controller가 배달 후 주민 반응을 표시할 때 호출한다. 빈 문장은 숨긴다. 등장/대기 중에는 숨김을 유지하며 주문/시간/판정은 변경하지 않는다.</summary>
        public void ShowStage1ResidentHint(string line)
        {
            if(stage1Art==null)return;
            bool visible=!string.IsNullOrWhiteSpace(line);
            noticeBubble.gameObject.SetActive(visible);notice.gameObject.SetActive(visible);speechTail.gameObject.SetActive(visible);
            if(!visible)return;
            DeliveryReadableStyle.TextStyle(notice,20);notice.text=line;
            notice.resizeTextForBestFit=false;notice.horizontalOverflow=HorizontalWrapMode.Wrap;
            notice.verticalOverflow=VerticalWrapMode.Truncate;LayoutSpeech();
        }

        void OpenStage1(bool available)
        {
            if(UseTutorialDoorstepPlacement){OpenSchool(available);return;}
            overlay.SetActive(true);BagGrounded=false;GroundContactTick=GroundReleaseTick=-1;
            Phase=DeliveryPresentationPhase.Choosing;EnvelopeOwnedByNpc=false;TransferContinuityError=0;
            DoorHandleContacted=false;ExitFullyOccluded=false;stage1Failed=false;stage1IdleTime=0;
            KnockContacts=0;BellSoundCount=0;BellPressTick=BellSoundTick=-1;
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            hands.gameObject.SetActive(false);rightHand.gameObject.SetActive(false);envelope.gameObject.SetActive(false);
            rightHand.transform.SetParent(composition,false);npc.color=Color.white;
            envelope.transform.SetParent(composition,false);envelope.rectTransform.localScale=Vector3.one;
            npc.rectTransform.localScale=Vector3.one;npc.rectTransform.anchoredPosition=stage1Art.npcFoot;
            npc.gameObject.SetActive(available && HasStage1Customer);
            if(HasStage1Customer)Stage1Pose(0);
            Stage1Door(available && HasStage1Customer?7:0);LayoutStage1();
        }
        void Stage1Pose(int index)
        {
            if(!HasStage1Customer)return;
            VisibleNpcFrame=index;NpcPoseSet=index<2?DeliveryNpcPoseSet.Idle:index>=12?DeliveryNpcPoseSet.AngryClose:index>=7?DeliveryNpcPoseSet.CalmClose:DeliveryNpcPoseSet.Receiving;
            var art=Stage1Customer;var s=art.poses[index];var bounds=art.opaque[index];
            // 정면 수령과 측면 문 닫기 시트의 서로 다른 해상도를 전신 높이로 정규화한다.
            float scale=stage1Art.npcHeight/bounds.height;
            npc.sprite=s;npc.rectTransform.pivot=new Vector2(bounds.center.x,bounds.yMin)/s.rect.size;
            npc.rectTransform.sizeDelta=s.rect.size*scale;
            if (UseTutorialDoorstepPlacement)
                npc.rectTransform.localScale = new Vector3(index >= 8 ? -1 : 1, 1, 1);
            npcHead.anchorMin=npcHead.anchorMax=npc.rectTransform.pivot;
            npcHead.anchoredPosition=new Vector2(0,bounds.height*.80f*scale);
        }
        void Stage1Door(int index)
        {
            OpeningSound(index>0);doorFrame=index;DoorIsClosed=index==0;
            var s=stage1Art.doors[index];var closed=stage1Art.doorOpaque[0];var opening=stage1Art.doorway;
            bool classroom = UseTutorialDoorstepPlacement;
            door.rectTransform.localScale = new Vector3(classroom ? -1 : 1, 1, 1);
            var hinge = stage1Art.doorHinges[index];
            if (classroom) hinge.y = stage1Art.doorHinges[0].y;
            door.sprite=s;door.rectTransform.pivot=hinge/s.rect.size;
            door.rectTransform.sizeDelta=Vector2.Scale(s.rect.size,new Vector2(opening.width/closed.width,
                opening.height/(!classroom && stage1Art.normalizeDoorHeight?stage1Art.doorOpaque[index].height:closed.height)));
            door.rectTransform.anchoredPosition=new Vector2(classroom ? opening.xMin : opening.xMax,opening.center.y);
        }
        void Stage1Hand(Sprite[] frames,int index,Vector2 contact,float scale,Vector2 target)
        {
            v3HandFrame=index;var s=frames[index];hands.sprite=s;hands.gameObject.SetActive(true);
            var r=hands.rectTransform;r.pivot=s.pivot/s.rect.size;r.sizeDelta=s.rect.size*scale;
            r.anchoredPosition=target-(contact-s.pivot)*scale;r.localScale=Vector3.one;
        }
        // 인접 원화는 동일한 손 접점으로 정렬해 짧게 전환한다. 팔/소매를 변형하지 않는다.
        void Stage1HandTransition(Sprite[] frames,Vector2[] grips,int previous,int next,float scale,Vector2 target,float blend)
        {
            Stage1Hand(frames,next,grips[next],scale,target);
            float mix=Mathf.SmoothStep(0,1,blend);
            hands.color=new Color(1,1,1,mix);
            rightHand.gameObject.SetActive(mix<1);
            if(mix>=1)return;
            var sprite=frames[previous];var r=rightHand.rectTransform;
            rightHand.sprite=sprite;rightHand.color=new Color(1,1,1,1-mix);
            r.pivot=sprite.pivot/sprite.rect.size;r.sizeDelta=sprite.rect.size*scale;
            r.anchoredPosition=target-(grips[previous]-sprite.pivot)*scale;r.localScale=Vector3.one;
        }
        void Stage1Envelope(Rect footprint,Rect? opaquePixels=null)
        {
            var opaque=opaquePixels??(envelope.sprite==stage1CarriedBag?new Rect(Vector2.zero,stage1CarriedBag.rect.size):stage1Art.bagOpaque);
            if(opaque.width<=0 || opaque.height<=0)opaque=new Rect(Vector2.zero,envelope.sprite.rect.size);
            var scale=footprint.size/opaque.size;
            envelope.rectTransform.sizeDelta=envelope.sprite.rect.size*scale;
            envelope.rectTransform.anchoredPosition=footprint.center+(envelope.sprite.rect.size*.5f-opaque.center)*scale;
        }
        void PrepareStage1HandoffArt()
        {
            // 동일한 양손 원화의 좌우 영역만 분리한다. 손 모양/팔 길이/픽셀 크기는 인계 중 바꾸지 않는다.
            if(stage1LeftGrip==null) {
                var source=stage1Art.playerHands.handoff[3];
                var region=source.rect;
                float halfWidth=region.width*.5f;
                stage1LeftGrip=Sprite.Create(source.texture,new Rect(region.x,region.y,halfWidth,region.height),Vector2.one*.5f,source.pixelsPerUnit,0,SpriteMeshType.FullRect);
                stage1RightGrip=Sprite.Create(source.texture,new Rect(region.x+halfWidth,region.y,halfWidth,region.height),Vector2.one*.5f,source.pixelsPerUnit,0,SpriteMeshType.FullRect);
                stage1LeftGrip.name="Stage1 held left hand";stage1RightGrip.name="Stage1 held right hand";
            }
            if(stage1CarriedBag!=null && stage1BagCustomer==stage1Customer)return;
            if(stage1CarriedBag!=null)Destroy(stage1CarriedBag);
            var pose=Stage1Customer.poses[3];
            var bag=Stage1Customer.receivedBag;
            stage1BagPixels=Rect.MinMaxRect(Mathf.Floor(bag.xMin),Mathf.Floor(bag.yMin),Mathf.Ceil(bag.xMax),Mathf.Ceil(bag.yMax));
            // NPC 수령 원화와 같은 텍스처/픽셀을 처음부터 사용한다. 인계 시 다른 봉투 에셋으로 교체하지 않는다.
            var bagRegion=new Rect(pose.rect.position+stage1BagPixels.position,stage1BagPixels.size);
            stage1CarriedBag=Sprite.Create(pose.texture,bagRegion,Vector2.one*.5f,pose.pixelsPerUnit,0,SpriteMeshType.FullRect);
            stage1CarriedBag.name="Stage1 carried bag "+stage1Customer;
            stage1BagCustomer=stage1Customer;
        }
        void Stage1HeldHands(Vector2 center,float scale,float spread)
        {
            v3HandFrame=3;
            var grip=stage1Art.playerHands.handGripPixels[3];
            PlaceStage1Hand(hands,stage1LeftGrip,grip,center+Vector2.left*spread,scale);
            PlaceStage1Hand(rightHand,stage1RightGrip,grip-Vector2.right*stage1LeftGrip.rect.width,center+Vector2.right*spread,scale);
        }
        static void PlaceStage1Hand(UnityEngine.UI.Image image,Sprite sprite,Vector2 grip,Vector2 target,float scale)
        {
            image.sprite=sprite;image.color=Color.white;image.gameObject.SetActive(true);
            var rect=image.rectTransform;
            rect.anchorMin=rect.anchorMax=Vector2.one*.5f;
            rect.pivot=sprite.pivot/sprite.rect.size;rect.sizeDelta=sprite.rect.size*scale;
            rect.localScale=Vector3.one;rect.anchoredPosition=target-(grip-sprite.pivot)*scale;
        }
        void MeasureStage1BagTransfer()
        {
            var actual=new Vector3[4];envelope.rectTransform.GetWorldCorners(actual);
            var rect=npc.rectTransform;
            var pixels=Stage1Customer.poses[3].rect.size;
            Vector2[] corners={stage1BagPixels.min,new Vector2(stage1BagPixels.xMin,stage1BagPixels.yMax),stage1BagPixels.max,new Vector2(stage1BagPixels.xMax,stage1BagPixels.yMin)};
            for(int i=0;i<corners.Length;i++) {
                Vector2 point=(corners[i]-rect.pivot*pixels)*(rect.rect.size/pixels);
                var expected=rect.TransformPoint(point);
                float error=Vector3.Distance(actual[i],expected)/Mathf.Max(.0001f,composition.lossyScale.x);
                TransferContinuityError=Mathf.Max(TransferContinuityError,error);
            }
        }
        void OnDestroy()
        {
            if(stage1LeftGrip!=null)Destroy(stage1LeftGrip);
            if(stage1RightGrip!=null)Destroy(stage1RightGrip);
            if(stage1CarriedBag!=null)Destroy(stage1CarriedBag);
        }
        void LayoutStage1()
        {
            if(UseTutorialDoorstepPlacement){LayoutSchool();return;}
            var area=((RectTransform)overlay.transform).rect;
            composition.localScale=Vector3.one*Mathf.Min(area.width/1280f,area.height/720f);
            composition.anchoredPosition=Vector2.zero;
            LayoutSpeech();
        }
        void TickStage1()
        {
            if(UseTutorialDoorstepPlacement){TickSchool();return;}
            if(Phase==DeliveryPresentationPhase.Choosing && npc.gameObject.activeSelf) {
                stage1IdleTime+=Time.deltaTime;Stage1Pose(stage1IdleTime%3.8f>3.64f?1:0);
            }
            LayoutStage1();
        }
        IEnumerator CallStage1(DeliveryAction action)
        {
            if(UseTutorialDoorstepPlacement){yield return CallSchool(action);yield break;}
            Phase=DeliveryPresentationPhase.Calling;var m=stage1Art.playerHands;
            if(action==DeliveryAction.Bell) {
                var pack=m.cutscenePack;
                for(int f=0;f<4;f++) {
                    int pose=f;Vector2 target=stage1Art.bellPoint;
                    Vector2 from=f==0?target+new Vector2(100,-460):f==1?target+new Vector2(20,-90):target;
                    Vector2 to=f==0?target+new Vector2(20,-90):f==3?target+new Vector2(100,-460):target;
                    if(f==2){BellPressTick=BellSoundTick=Time.frameCount;BellSoundCount++;Sound(bellSound,SoundCue.Bell);}
                    yield return Animate(f==2?.16f:.24f,t=>Stage1Hand(pack.bellHands,pose,pack.bellFingertips[pose],pack.bellHandScale,Vector2.Lerp(from,to,t)));
                }
            } else {
                var hit=new Vector2(-75,8);float[] y={-440,-120,-18,0,-25,0,-110,-500};
                for(int f=0;f<8;f++) {
                    int pose=f;Vector2 from=hit+Vector2.up*(f==0?-540:y[f-1]),to=hit+Vector2.up*y[f];
                    yield return Animate(m.knockSeconds[f],t=>Stage1Hand(m.knock,pose,m.knockContactPixels[pose],m.knockScale,Vector2.Lerp(from,to,t)));
                    if(f==3||f==5){KnockContacts++;LastKnockContact=hit;Sound(knockSound,SoundCue.KnockTap);}
                }
            }
            yield return RevealRegisteredEntrance(HasStage1Customer,()=>{npc.gameObject.SetActive(true);Stage1Pose(0);},Stage1Door);
        }
        // 공통 현관 호출: 손을 내린 뒤 같은 대기와 8포즈 재생을 사용한다. Choosing 이후 직접 전달 버튼이 열린다.
        IEnumerator RevealRegisteredEntrance(bool hasResident,System.Action reveal,System.Action<int> setDoor)
        {
            hands.gameObject.SetActive(false);yield return Animate(.16f,t=>{});
            if(hasResident) {
                reveal();
                for(int i=1;i<=7;i++){setDoor(i);yield return Animate(.10f,t=>{});}
            }
            Phase=DeliveryPresentationPhase.Choosing;
        }
        Rect Stage1BagBounds()
        {
            var art=Stage1Customer;var b=stage1BagPixels;var body=art.opaque[3];float s=stage1Art.npcHeight/body.height;
            Vector2 lower=stage1Art.npcFoot+(b.min-new Vector2(body.center.x,body.yMin))*s;
            return new Rect(lower,b.size*s);
        }
        IEnumerator DeliverStage1(DeliveryResult result,string response)
        {
            if(UseTutorialDoorstepPlacement){yield return DeliverSchool(result,response);yield break;}
            bool atDoor=(result.Actions&DeliveryAction.Door)!=0;
            OpenStage1(!atDoor);Phase=DeliveryPresentationPhase.Offering;stage1Failed=!result.Success;
            Sound(deliverySound,SoundCue.Handoff);var m=stage1Art.playerHands;
            if(!atDoor)PrepareStage1HandoffArt();
            var groundSprite=atDoor?DoorstepBagSprite:null;
            var groundPixels=atDoor?new Rect(Vector2.zero,groundSprite.rect.size):default;
            Rect bag=atDoor?new Rect(stage1Art.doorway.xMax+18,-326,114*groundPixels.width/groundPixels.height,114):Stage1BagBounds();
            var er=envelope.rectTransform;
            // 문 앞에는 손님 손에 가려진 수령 그림의 잘라낸 봉투 대신, 옆면/밑면이 온전한 기존 내려놓기 원화를 사용한다.
            envelope.sprite=atDoor?groundSprite:stage1CarriedBag;
            envelope.color=Color.white;envelope.preserveAspect=false;er.pivot=Vector2.one*.5f;
            er.localScale=Vector3.one;envelope.gameObject.SetActive(true);
            // 현관/벽 이미지보다 앞에서 봉투를 그리고 손만 그 위에 지지한다.
            BringDoorstepBagForward();
            var frames=atDoor?m.place:m.handoff;var grips=atDoor?m.placeGripPixels:m.handGripPixels;
            float handScale=atDoor?m.placeScale:m.handoffScale;
            Vector2 target=bag.center,from=new Vector2(0,-420);
            // 한 경로로 들어 올린 뒤 전진/내려놓는다. 프레임마다 가감속을 다시 시작하지 않는다.
            Vector2 lift=atDoor?new Vector2(target.x*.6f,-155):new Vector2(target.x*.4f,-190);
            yield return Animate(1.04f,progress=>{
                if(!atDoor)Stage1Pose(progress<.55f?0:2);
                Vector2 point=Vector2.Lerp(Vector2.Lerp(from,lift,progress),Vector2.Lerp(lift,target,progress),progress);
                Stage1Envelope(new Rect(point-bag.size*.5f,bag.size),atDoor?(Rect?)groundPixels:null);
                // 잡고 있는 동안은 같은 원화를 같은 접점으로 이동한다. 프레임별 손목/소매 위치가 튀지 않는다.
                if(atDoor)Stage1Hand(frames,3,grips[3],handScale,point);
                else Stage1HeldHands(point,handScale,0);
            });
            if(atDoor)rightHand.gameObject.SetActive(false);hands.color=Color.white;
            if(!atDoor) {
                Phase=DeliveryPresentationPhase.Receiving;Stage1Pose(3);EnvelopeOwnedByNpc=true;
                // 수령 원화의 같은 픽셀 영역에서 지지한 뒤 소유권만 넘긴다.
                MeasureStage1BagTransfer();
                SharedSupportSeconds=.28f;
                yield return Animate(.28f,t=>{});
                envelope.gameObject.SetActive(false);
            } else {
                Phase=DeliveryPresentationPhase.GroundContact;BagGrounded=true;GroundContactTick=Time.frameCount;
                ShowPlacedBagShadow(new Vector2(bag.center.x,bag.yMin),bag.width);
                // 봉투를 먼저 접지시키고 잠시 지지한 뒤 손만 놓는다.
                yield return Animate(.22f,t=>{});GroundReleaseTick=Time.frameCount;
            }
            Phase=DeliveryPresentationPhase.Retracting;
            // 봉투는 받는 사람/바닥에 고정하고, 손가락을 편 뒤 팔을 회수한다.
            if(atDoor) {
                yield return Animate(.24f,t=>Stage1HandTransition(frames,grips,3,5,handScale,target,t));
                rightHand.gameObject.SetActive(false);hands.color=Color.white;
                yield return Animate(.72f,progress=>{
                    Vector2 point=target+new Vector2(50,-440)*progress*progress;
                    Stage1Hand(frames,5,grips[5],handScale,point);
                });
            } else {
                yield return Animate(.28f,t=>Stage1HeldHands(target,handScale,30*t));
                yield return Animate(.9f,t=>Stage1HeldHands(target+Vector2.down*(560*t*t),handScale,30+35*t));
            }
            hands.gameObject.SetActive(false);rightHand.gameObject.SetActive(false);hands.color=Color.white;
            if(!atDoor){Stage1Pose(4);yield return Animate(.12f,t=>{});Stage1Pose(result.Success?5:6);}
            Phase=DeliveryPresentationPhase.Reacting;
            ShowStage1ResidentHint(response);
            yield return Animate(Mathf.Max(Mathf.Clamp(response.Length*.045f,2.1f,2.6f),ReactionAudio(result)),t=>LayoutSpeech());
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            if(!atDoor)yield return CloseStage1Door();
            Phase=DeliveryPresentationPhase.Finished;
        }
        IEnumerator CloseStage1Door()
        {
            if(DoorIsClosed)yield break;
            Phase=DeliveryPresentationPhase.Turning;
            if(!stage1Failed){Stage1Pose(7);yield return Animate(.22f,t=>{});}
            Stage1Pose(stage1Failed?12:8);yield return Animate(.24f,t=>{});
            Stage1Pose(stage1Failed?13:9);DoorHandleContacted=true;yield return Animate(.16f,t=>{});
            Phase=DeliveryPresentationPhase.ClosingDoor;
            for(int f=7;f>=0;f--) {
                Stage1Pose(stage1Failed?(f>4?14:15):(f>4?10:11));Stage1Door(f);
                if(f==0){ExitFullyOccluded=true;npc.gameObject.SetActive(false);}
                yield return Animate(.10f,t=>{});
            }
            envelope.gameObject.SetActive(false);
        }
    }
}
