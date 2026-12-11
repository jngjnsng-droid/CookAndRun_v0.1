using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    public enum DeliveryNpcPoseSet { Receiving, Idle, CalmClose, AngryClose }
    public sealed partial class DeliveryFirstPersonPresentation
    {
        public RectTransform roomRoot,groundAnchor;
        public DeliveryPorchFloor porchFloor;
        public DeliveryContactShadow groundShadow;
        public Image handleGrip;
        public SpriteRenderer worldGroundBag;
        float lookPitch,v4HandScale,idleElapsed,blinkIn;
        Vector2 v4HandPosition;
        int v4HandFrame=-1,idlePose,blinkPose=-1,idleTick=-1;
        bool v4DoorAccepted,v4Failed;
        static readonly float[] IdleSeconds={.55f,.6f,.35f,.65f,.55f,.55f},BlinkSeconds={.05f,.09f,.05f,.1f};
        static readonly int[] IdlePoses={0,1,2,3,7,0},BlinkPoses={4,5,6,0};
        /// <summary>표시/검증 담당 읽기: VisibleNpcFrame 번호를 해석할 실제 시트. 상태/주문 판정은 변경하지 않는다.</summary>
        public DeliveryNpcPoseSet NpcPoseSet {get;private set;}
        /// <summary>표시/검증 읽기: 같은 시선 리그의 내려다보기 각도(도).</summary>
        public float LookPitch=>lookPitch;
        /// <summary>표시/검증 읽기: 접지 후 봉투의 부모는 groundAnchor다. 소비 완료 여부와 구별한다.</summary>
        public bool BagGrounded {get;private set;}
        /// <summary>검증 읽기: 손을 놓기 전 접지한 실제 프레임. 취소/재개 시 표시 검사만 초기화한다.</summary>
        public int GroundContactTick {get;private set;}=-1;
        /// <summary>검증 읽기: 5번 손 놓기를 시작한 실제 프레임.</summary>
        public int GroundReleaseTick {get;private set;}=-1;
        /// <summary>검증 읽기: 접지 부모 전환 전후 모서리 오차(현관 픽셀).</summary>
        public float GroundTransferError {get;private set;}
        /// <summary>검증 읽기: 고정된 지면 좌표를 투영한 값과 현재 봉투 바닥의 오차.</summary>
        public float GroundProjectionError=>!BagGrounded?0:UseTutorialDoorstepPlacement?Vector2.Distance(envelope.rectTransform.anchoredPosition,stage1GroundPoint):Vector2.Distance(InComposition(envelope.rectTransform.position),motionPack.ProjectGround(motionPack.groundPoint,lookPitch,out _));
        /// <summary>표시/검증 읽기: 문 접점에 손을 댄 뒤에만 닫기를 허용한다. 튜토리얼은 손잡이, Stage1은 안쪽 문 가장자리다.</summary>
        public bool DoorHandleContacted {get;private set;}
        /// <summary>이전 v4 전용: 외부 복제 손의 좌표 오차. v4.1에서는 복제 손을 그리지 않아 사용하지 않는다. 0을 팔 연결/가림 통과 근거로 쓰지 않는다.</summary>
        public float DoorHandleError {get;private set;}
        /// <summary>Controller가 저장된 결과를 표시할 때 호출. 표시용 월드 봉투만 복원하며 주문·소비·정산은 호출하지 않는다.</summary>
        public void RestoreCompletedWorldVisual(DeliveryResult result)
        {
            v4DoorAccepted=result!=null && (result.Actions&DeliveryAction.Door)!=0;
            if(worldGroundBag!=null)worldGroundBag.enabled=v4DoorAccepted && !IsOpen;
        }
        void OpenV4(bool available)
        {
            if(motionPack.cutscenePack!=null)ResetCutsceneBell();
            lookPitch=0;BagGrounded=false;GroundContactTick=GroundReleaseTick=-1;GroundTransferError=0;DoorHandleContacted=false;DoorHandleError=0;
            v4HandFrame=-1;handleGrip.gameObject.SetActive(false);groundShadow.gameObject.SetActive(false);
            if(worldGroundBag!=null)worldGroundBag.enabled=false;
            envelope.sprite=animationPack.envelope;OpenV3(available);idleElapsed=0;idlePose=0;blinkPose=-1;blinkIn=3.2f;idleTick=-1;
            if(available)SetSupplementNpc(DeliveryNpcPoseSet.Idle,0);Layout();
        }
        void ResetV4()
        {
            if(motionPack.cutscenePack!=null)ResetCutsceneBell();
            if(registeredArms!=null)registeredArms.enabled=false;
            if(npcDoorReach!=null)npcDoorReach.enabled=false;
            lookPitch=0;v4HandFrame=-1;if(roomRoot!=null)roomRoot.anchoredPosition=Vector2.zero;
            if(porchFloor!=null)porchFloor.SetPitch(0);if(groundShadow!=null)groundShadow.gameObject.SetActive(false);
            if(handleGrip!=null)handleGrip.gameObject.SetActive(false);
            if(worldGroundBag!=null)worldGroundBag.enabled=v4DoorAccepted;
        }
        void SetSupplementNpc(DeliveryNpcPoseSet set,int frame)
        {
            if(Phase==DeliveryPresentationPhase.Turning && (frame==1||frame==3) && (NpcPoseSet!=set||VisibleNpcFrame!=frame))NpcFootstep();
            NpcPoseSet=set;VisibleNpcFrame=frame;
            var sprites=set==DeliveryNpcPoseSet.Idle?motionPack.idle:set==DeliveryNpcPoseSet.AngryClose?motionPack.angryClose:motionPack.calmClose;
            var heads=set==DeliveryNpcPoseSet.Idle?motionPack.idleHeads:set==DeliveryNpcPoseSet.AngryClose?motionPack.angryHeads:motionPack.calmHeads;
            var s=sprites[frame];npc.sprite=s;npc.rectTransform.pivot=s.pivot/s.rect.size;npc.rectTransform.sizeDelta=s.rect.size*motionPack.supplementNpcScale;
            npcHead.anchorMin=npcHead.anchorMax=npc.rectTransform.pivot;npcHead.anchoredPosition=(heads[frame]-s.pivot)*motionPack.supplementNpcScale;
        }
        void TickIdleV4()
        {
            if(idleTick==Time.frameCount || Phase!=DeliveryPresentationPhase.Choosing || !npc.gameObject.activeSelf || Time.deltaTime<=0)return;idleTick=Time.frameCount;
            idleElapsed+=Time.deltaTime;blinkIn-=Time.deltaTime;
            if(blinkPose<0 && blinkIn<=0){blinkPose=0;idleElapsed=0;}
            if(blinkPose>=0){
                if(idleElapsed>=BlinkSeconds[blinkPose]){idleElapsed=0;blinkPose++;if(blinkPose>=4){blinkPose=-1;blinkIn=3.6f;idlePose=0;}}
                SetSupplementNpc(DeliveryNpcPoseSet.Idle,blinkPose<0?0:BlinkPoses[blinkPose]);
            }else{if(idleElapsed>=IdleSeconds[idlePose]){idleElapsed=0;idlePose=(idlePose+1)%IdlePoses.Length;}SetSupplementNpc(DeliveryNpcPoseSet.Idle,IdlePoses[idlePose]);}
        }
        void LayoutViewV4()
        {
            // 벽/문/NPC는 같은 시선의 수직면 리그, 바닥과 접지점은 같은 pitch의 원근 격자를 쓴다.
            roomRoot.anchoredPosition=Vector2.up*(motionPack.focalLength*Mathf.Tan(lookPitch*Mathf.Deg2Rad));
            porchFloor.SetPitch(lookPitch);groundAnchor.anchoredPosition=motionPack.ProjectGround(motionPack.groundPoint,lookPitch,out float scale);groundAnchor.localScale=Vector3.one*scale;
            if(motionPack.continuousV41){handleGrip.gameObject.SetActive(false);LayoutBackgroundV41();}
            else if(handleGrip.gameObject.activeSelf){handleGrip.rectTransform.position=DoorHandleWorld();DoorHandleError=Mathf.Max(DoorHandleError,Vector2.Distance(InComposition(handleGrip.rectTransform.position),InComposition(DoorHandleWorld())));}
        }
        void LayoutHandsV4()
        {
            if(motionPack.cutscenePack!=null&&hands.sprite!=null){LayoutCutsceneHands();return;}
            if(motionPack.continuousV41 && registeredArms!=null && registeredArms.enabled){LayoutRegisteredHandsV41();return;}
            if(hands.sprite==null)return;float scale=composition.localScale.x;var r=hands.rectTransform;
            r.anchorMin=r.anchorMax=Vector2.one*.5f;r.pivot=hands.sprite.pivot/hands.sprite.rect.size;
            r.sizeDelta=hands.sprite.rect.size*(v4HandScale*scale);r.anchoredPosition=v4HandPosition*scale+(motionPack.continuousV41?composition.anchoredPosition:Vector2.zero);r.localScale=Vector3.one;r.localRotation=Quaternion.identity;
        }
        void PoseHandV4(Sprite[] sheet,int frame,float scale,Vector2 grip,Vector2 target)
        {
            cutsceneHandGrip=grip;cutsceneHandTarget=target;
            if(registeredArms!=null)registeredArms.enabled=false;
            v4HandFrame=frame;hands.sprite=sheet[frame];v4HandScale=scale;v4HandPosition=target-(grip-hands.sprite.pivot)*scale;
            hands.gameObject.SetActive(true);rightHand.gameObject.SetActive(false);LayoutHandsV4();
        }
        IEnumerator CallV4(DeliveryAction action)
        {
            if(motionPack.continuousV41){yield return CallV41(action);yield break;}
            Phase=DeliveryPresentationPhase.Calling;
            if(action==DeliveryAction.Bell){
                hands.sprite=animationPack.bellFallback;v4HandFrame=-1;v4HandScale=1.5f;hands.gameObject.SetActive(true);
                var contact=new Vector2(hands.sprite.rect.width*.05f,hands.sprite.rect.height*.95f);
                Vector2 target=motionPack.porchPosition+(animationPack.bellPixels-animationPack.porch.rect.size*.5f)*motionPack.porchPixelScale;
                Vector2 origin=target-(contact-hands.sprite.pivot)*v4HandScale;
                yield return Animate(.25f,t=>{v4HandPosition=origin+Vector2.down*(350*(1-t));LayoutHandsV4();});Sound(bellSound, CookAndRun.Audio.SoundCue.Bell);
                yield return Animate(.14f,t=>{v4HandPosition=origin+Vector2.left*(Mathf.Sin(t*Mathf.PI)*6);LayoutHandsV4();});
                yield return Animate(.25f,t=>{v4HandPosition=origin+Vector2.down*(400*t);LayoutHandsV4();});
            }else{
                Vector2 previous=motionPack.knockTarget+Vector2.down*350;
                float[] drop={140,50,10,0,24,0,65,190};
                for(int frame=0;frame<8;frame++){
                    int f=frame;Vector2 from=previous,to=motionPack.knockTarget+Vector2.down*drop[frame];
                    yield return Animate(motionPack.knockSeconds[frame],t=>{
                        Vector2 contact=Vector2.Lerp(from,to,t);PoseHandV4(motionPack.knock,f,motionPack.knockScale,motionPack.knockContactPixels[f],contact);
                        if(f==3 || f==5)LastKnockContact=contact;
                    });previous=to;if(frame==3 || frame==5)Sound(knockSound, CookAndRun.Audio.SoundCue.KnockTap);
                }
                Vector2 start=v4HandPosition;yield return Animate(.15f,t=>{v4HandPosition=start+Vector2.down*(260*t);LayoutHandsV4();});
            }
            hands.gameObject.SetActive(false);npc.gameObject.SetActive(true);SetSupplementNpc(DeliveryNpcPoseSet.Idle,0);
            for(int i=1;i<=7;i++){SetDoorV3(i);yield return Animate(.075f,t=>{});}Phase=DeliveryPresentationPhase.Choosing;
        }
        IEnumerator HandoffV4()
        {
            if(motionPack.continuousV41){yield return HandoffV41();yield break;}
            Phase=DeliveryPresentationPhase.Offering;SetNpcV3(0);
            Vector2 target=InComposition(npcGrip.position),from=new Vector2(target.x,-280);
            envelope.gameObject.SetActive(true);envelope.rectTransform.anchoredPosition=from;
            Vector2[] positions={from,new Vector2(target.x,-175),new Vector2(target.x,-110),target};float[] durations={.16f,.20f,.25f,.24f};
            for(int pose=0;pose<4;pose++){
                int f=pose;if(pose>0)SetNpcV3(pose);Vector2 start=envelope.rectTransform.anchoredPosition;
                yield return Animate(durations[pose],t=>{envelope.rectTransform.anchoredPosition=Vector2.Lerp(start,positions[f],t);PoseHandV4(motionPack.handoff,f,motionPack.handoffScale,motionPack.handGripPixels[f],envelope.rectTransform.anchoredPosition);});
            }
            yield return Animate(.12f,t=>{});TransferV3();
            for(int pose=4;pose<=7;pose++){
                int f=pose;if(pose==6)Phase=DeliveryPresentationPhase.Retracting;
                float drop=pose==4?0:pose==5?14:pose==6?115:245;
                yield return Animate(pose<6?.14f:.2f,t=>PoseHandV4(motionPack.handoff,f,motionPack.handoffScale,motionPack.handGripPixels[f],target+Vector2.down*(drop+(f>=6?t*70:0))));
            }
            hands.gameObject.SetActive(false);
        }
        void BagViewV4(int frame,Vector3 point)
        {
            var s=DoorstepBagSprite;envelope.sprite=s;var r=envelope.rectTransform;r.pivot=new Vector2(.5f,0);
            r.sizeDelta=s.rect.size*(motionPack.bagOpaque[frame].height*motionPack.bagPixelWorldScale/s.rect.height);
            r.anchoredPosition=motionPack.Project(point,lookPitch,out float scale);r.localScale=Vector3.one*scale;r.localRotation=Quaternion.identity;
        }
        void FixBagToGroundV4()
        {
            LayoutViewV4();var before=new Vector3[4];envelope.rectTransform.GetWorldCorners(before);
            envelope.transform.SetParent(groundAnchor,true);var r=envelope.rectTransform;r.anchorMin=r.anchorMax=Vector2.one*.5f;r.anchoredPosition=Vector2.zero;r.localScale=Vector3.one;
            BringDoorstepBagForward();
            var after=new Vector3[4];r.GetWorldCorners(after);for(int i=0;i<4;i++)GroundTransferError=Mathf.Max(GroundTransferError,Vector2.Distance(InComposition(before[i]),InComposition(after[i])));
            CookAndRun.Feedback.GameFeedback.Contact(envelope);
            BagGrounded=true;GroundContactTick=Time.frameCount;groundShadow.gameObject.SetActive(true);Phase=DeliveryPresentationPhase.GroundContact;
        }
        IEnumerator PlaceV4()
        {
            if(motionPack.preservePosePixels){yield return PlaceRigidV42();yield break;}
            Phase=DeliveryPresentationPhase.Placing;npc.gameObject.SetActive(false);envelope.gameObject.SetActive(true);
            var start=motionPack.heldBagPosition;var end=new Vector3(motionPack.groundPoint.x,-motionPack.eyeHeight,motionPack.groundPoint.y);
            float[] progress={0,.30f,.67f,1};float[] pitches={0,4,10,motionPack.lookDownDegrees};
            Vector3 previous=start;float oldPitch=0;
            for(int pose=0;pose<=3;pose++){
                int f=pose;Vector3 from=previous,to=Vector3.Lerp(start,end,progress[pose]);float p0=oldPitch;
                yield return Animate(motionPack.placeSeconds[pose],t=>{
                    lookPitch=Mathf.Lerp(p0,pitches[f],t);LayoutViewV4();BagViewV4(f,Vector3.Lerp(from,to,t));
                    var b=motionPack.bagOpaque[f];float height=b.height*motionPack.bagPixelWorldScale*envelope.rectTransform.localScale.x;
                    Vector2 grip=envelope.rectTransform.anchoredPosition+Vector2.up*(height*.30f);
                    PoseHandV4(motionPack.place,f,motionPack.placeScale,motionPack.placeGripPixels[f],grip);
                });previous=to;oldPitch=pitches[pose];
            }
            FixBagToGroundV4();yield return Animate(.16f,t=>{});
            Vector2 contact=InComposition(envelope.rectTransform.position)+Vector2.up*(motionPack.bagOpaque[3].height*motionPack.bagPixelWorldScale*groundAnchor.localScale.x*.30f);
            for(int pose=4;pose<=7;pose++){
                int f=pose;if(pose==5){GroundReleaseTick=Time.frameCount;Phase=DeliveryPresentationPhase.Releasing;}if(pose==6)Phase=DeliveryPresentationPhase.Retracting;
                float drop=pose<6?0:pose==6?100:220;
                yield return Animate(motionPack.placeSeconds[pose],t=>PoseHandV4(motionPack.place,f,motionPack.placeScale,motionPack.placeGripPixels[f],contact+Vector2.down*(drop+(f>=6?t*80:0))));
            }
            hands.gameObject.SetActive(false);Phase=DeliveryPresentationPhase.LookingUp;
            yield return Animate(.65f,t=>{lookPitch=motionPack.lookDownDegrees*(1-t);LayoutViewV4();});
        }
        IEnumerator DeliverV4(DeliveryResult result,string response)
        {
            bool doorDelivery=(result.Actions&DeliveryAction.Door)!=0;OpenV4(!doorDelivery);v4DoorAccepted=doorDelivery;v4Failed=!result.Success;Sound(deliverySound, CookAndRun.Audio.SoundCue.Handoff);
            if(doorDelivery)BringDoorstepBagForward();
            if(doorDelivery)yield return PlaceV4();else yield return HandoffV4();
            Phase=DeliveryPresentationPhase.Reacting;if(!doorDelivery)SetNpcV3(result.Success?5:6);
            notice.text=DeliveryReadableStyle.DisplayText((doorDelivery?"":response+"\n")+(result.Success?"배달 완료":"배달 완료 · 요청 확인")+"\n"+string.Join("\n",result.Reasons));
            noticeBubble.gameObject.SetActive(true);LayoutSpeech();yield return Animate(Mathf.Max(1.5f,ReactionAudio(result)),t=>LayoutSpeech());
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            if(!doorDelivery)yield return CloseDoorV4();Phase=DeliveryPresentationPhase.Finished;
        }
        Vector3 DoorHandleWorld()=>door.rectTransform.TransformPoint((motionPack.doorHandlePixels[doorFrame]-door.sprite.pivot)*doorPixelScale);
        void GripDoorV4(int pose)
        {
            var s=(v4Failed?motionPack.angryGrip:motionPack.calmGrip)[pose-4];handleGrip.sprite=s;handleGrip.rectTransform.pivot=s.pivot/s.rect.size;handleGrip.rectTransform.sizeDelta=s.rect.size*motionPack.supplementNpcScale;
            handleGrip.gameObject.SetActive(true);handleGrip.rectTransform.position=DoorHandleWorld();
        }
        bool NpcCoveredByDoorV4()
        {
            // 가득 찬 문짝의 오른쪽 불투명 경계가 NPC 전신 오른쪽 끝을 지나야 한다. 손은 같은 시점에 문 뒤로 정리한다.
            var b=(v4Failed?motionPack.angryOpaque:motionPack.calmOpaque)[VisibleNpcFrame];
            float maxX=InComposition(npc.rectTransform.TransformPoint((new Vector2(b.xMax,b.center.y)-npc.sprite.pivot)*motionPack.supplementNpcScale)).x;
            float leafRight=door.rectTransform.rect.xMax;var sprite=animationPack.doors[doorFrame];
            // 셀의 투명 여백을 제외한 실제 프레임 폭. 메타의 door pivot은 왼쪽 경첩 등록이다.
            leafRight=(motionPack.doorRightPixels[doorFrame]-sprite.pivot.x)*doorPixelScale;
            return InComposition(door.rectTransform.TransformPoint(new Vector2(leafRight,0))).x>=maxX;
        }
        IEnumerator CloseDoorV4()
        {
            if(motionPack.continuousV41){yield return CloseDoorV41();yield break;}
            if(DoorIsClosed)yield break;Phase=DeliveryPresentationPhase.Turning;
            var set=v4Failed?DeliveryNpcPoseSet.AngryClose:DeliveryNpcPoseSet.CalmClose;
            for(int pose=0;pose<=4;pose++){
                SetSupplementNpc(set,pose);if(pose==4){DoorHandleContacted=true;GripDoorV4(4);}yield return Animate(motionPack.closeSeconds[pose],t=>LayoutViewV4());
            }
            Phase=DeliveryPresentationPhase.ClosingDoor;
            for(int frame=6;frame>=0;frame--){
                int pose=frame>=6?5:frame>=4?6:7;SetSupplementNpc(set,pose);SetDoorV3(frame);
                if(!ExitFullyOccluded){GripDoorV4(pose);ExitFullyOccluded=NpcCoveredByDoorV4();}
                if(ExitFullyOccluded){npc.gameObject.SetActive(false);handleGrip.gameObject.SetActive(false);}
                yield return Animate(.14f,t=>LayoutViewV4());
            }
            SetDoorV3(0);npc.gameObject.SetActive(false);handleGrip.gameObject.SetActive(false);envelope.gameObject.SetActive(false);
        }
    }
}
