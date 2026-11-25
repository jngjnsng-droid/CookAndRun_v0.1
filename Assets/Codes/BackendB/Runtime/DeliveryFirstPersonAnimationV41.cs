using System;
using System.Collections;
using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        public RectTransform fullBackground;
        public DeliveryPorchBackdrop backdrop,frontFrame;
        public DeliveryDoorProjection doorProjection;
        public DeliveryRegisteredArms registeredArms;
        public DeliveryNpcDoorReach npcDoorReach;
        DeliveryArmRegistration registeredLeft,registeredRight;bool registeredPair;
        /// <summary>표시/검증 읽기: 실제 연속 문 회전각(도). 고정 경첩과 일정한 물리 높이를 유지한다.</summary>
        public float DoorAngle=>doorProjection!=null?doorProjection.Angle:0;
        /// <summary>검증 읽기: 한 번의 노크 호출에서 실제 접촉 이벤트 수. 오디오/판정 횟수와 구별한다.</summary>
        public int KnockContacts {get;private set;}
        /// <summary>검증 읽기: NPC 수령 뒤에도 플레이어가 잠깐 같은 접점을 지탱한 구간의 종료 시간(표시 초).</summary>
        public float SharedSupportSeconds {get;private set;}
        void LayoutBackgroundV41()
        {
            var area=((RectTransform)overlay.transform).rect;float s=composition.localScale.x;
            fullBackground.anchorMin=fullBackground.anchorMax=Vector2.one*.5f;fullBackground.anchoredPosition=Vector2.zero;fullBackground.sizeDelta=area.size;
            foreach(var r in new[]{backdrop.rectTransform,porchFloor.rectTransform}){
                r.anchorMin=r.anchorMax=Vector2.one*.5f;r.pivot=(composition.anchoredPosition-area.min)/area.size;r.anchoredPosition=composition.anchoredPosition;r.sizeDelta=area.size/s;r.localScale=Vector3.one*s;
            }
            backdrop.SetPan(roomRoot.anchoredPosition.y);
        }
        void SetDoorAngleV41(float angle)
        {
            if(motionPack.cutscenePack!=null){SetCutsceneDoor(Mathf.RoundToInt(Mathf.Clamp01(angle/motionPack.doorOpenAngle)*4));return;}
            OpeningSound(angle>=.001f);angle=Mathf.Clamp(angle,0,motionPack.doorOpenAngle);doorFrame=Mathf.Clamp(Mathf.RoundToInt(angle/motionPack.doorOpenAngle*7),0,7);DoorIsClosed=angle<.001f;
            door.sprite=animationPack.doors[0];doorProjection.SetAngle(angle);
        }
        void LayoutRegisteredHandsV41()
        {
            float s=composition.localScale.x;var r=hands.rectTransform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=new Vector2(1280,720)*s;r.anchoredPosition=composition.anchoredPosition;r.localScale=Vector3.one;r.localRotation=Quaternion.identity;
            if(registeredPair)registeredArms.BindPair(motionPack.handoffLeftRegistration[v4HandFrame],motionPack.handoffRightRegistration[v4HandFrame],registeredLeft,registeredRight,s);
            else registeredArms.Bind(motionPack.knockRegistration[v4HandFrame],registeredLeft,s);
        }
        static DeliveryArmRegistration KnockTargetRig(Vector2 contact,float width)=>new DeliveryArmRegistration(contact,contact+new Vector2(45,-90),new Vector2(255,-445),width,52,130);
        static DeliveryArmRegistration DeliveryTargetRig(Vector2 fist,bool right)=>new DeliveryArmRegistration(fist,fist+new Vector2(right?17:-17,-52),new Vector2(right?260:-260,-450),94,47,115);
        void RegisterKnock(int frame,Vector2 contact,float width)
        {
            if(motionPack.preservePosePixels){PoseHandV4(motionPack.knock,frame,motionPack.knockScale,motionPack.knockContactPixels[frame],contact);return;}
            v4HandFrame=frame;hands.sprite=motionPack.knock[frame];registeredPair=false;registeredLeft=KnockTargetRig(contact,width);registeredArms.enabled=true;hands.gameObject.SetActive(true);rightHand.gameObject.SetActive(false);LayoutRegisteredHandsV41();
        }
        void RegisterDelivery(int frame,Vector2 left,Vector2 right)
        {
            v4HandFrame=frame;hands.sprite=motionPack.handoff[frame];registeredPair=true;registeredLeft=DeliveryTargetRig(left,false);registeredRight=DeliveryTargetRig(right,true);registeredArms.enabled=true;hands.gameObject.SetActive(true);rightHand.gameObject.SetActive(false);LayoutRegisteredHandsV41();
        }
        static Vector2 Curve(float t,float[] times,Vector2[] points,int contact0=-1,int contact1=-1)
        {
            if(t<=times[0])return points[0];int i=0;while(i<times.Length-2 && t>times[i+1])i++;float d=times[i+1]-times[i],u=Mathf.Clamp01((t-times[i])/d),u2=u*u,u3=u2*u;
            Vector2 a=i==0?Vector2.zero:(points[i+1]-points[i-1])/(times[i+1]-times[i-1]);
            Vector2 b=i+1==times.Length-1?Vector2.zero:(points[i+2]-points[i])/(times[i+2]-times[i]);
            if(i==contact0 || i==contact1)a=Vector2.zero;if(i+1==contact0 || i+1==contact1)b=Vector2.zero;
            return (2*u3-3*u2+1)*points[i]+(u3-2*u2+u)*d*a+(-2*u3+3*u2)*points[i+1]+(u3-u2)*d*b;
        }
        IEnumerator Timeline(float seconds,Action<float> sample)
        {
            float time=0;sample(0);while(time<seconds && !SkipAnimationRequested()){yield return null;if(Time.deltaTime>0){time=Mathf.Min(seconds,time+Time.deltaTime);sample(time);}}
            while(Time.deltaTime<=0)yield return null;
            if(time<seconds)sample(seconds);
        }
        IEnumerator CallV41(DeliveryAction action)
        {
            Phase=DeliveryPresentationPhase.Calling;KnockContacts=0;
            if(action==DeliveryAction.Bell){
                if(motionPack.cutscenePack!=null){yield return BellCutscene();yield break;}
                registeredArms.enabled=false;v4HandFrame=-1;v4HandScale=1.5f;hands.sprite=animationPack.bellFallback;hands.gameObject.SetActive(true);
                Vector2 contact=new Vector2(hands.sprite.rect.width*.05f,hands.sprite.rect.height*.95f),target=backdrop.Point(animationPack.bellPixels),origin=target-(contact-hands.sprite.pivot)*v4HandScale;
                yield return Timeline(.64f,t=>{float offset=t<.25f?350*(1-Mathf.SmoothStep(0,1,t/.25f)):t<.39f?0:400*Mathf.SmoothStep(0,1,(t-.39f)/.25f);v4HandPosition=origin+Vector2.down*offset;LayoutHandsV4();});Sound(bellSound, CookAndRun.Audio.SoundCue.Bell);
            }else{
                float[] times={0,.18f,.32f,.44f,.56f,.68f,.82f,1.02f,1.18f};Vector2 hit=motionPack.knockTarget;
                var points=new[]{hit+new Vector2(210,-500),hit+new Vector2(60,-140),hit+new Vector2(5,-14),hit,hit+new Vector2(12,-23),hit,hit+new Vector2(65,-100),hit+new Vector2(220,-360),hit+new Vector2(280,-650)};
                float[] widths={95,102,110,104,108,104,98,92,90};
                yield return Timeline(times[8],t=>{
                    int segment=0;while(segment<7 && t>times[segment+1])segment++;float u=Mathf.Clamp01((t-times[segment])/(times[segment+1]-times[segment]));int pose=Mathf.Min(7,u<.5f?segment:segment+1);
                    Vector2 p=Curve(t,times,points,3,5);RegisterKnock(pose,p,Mathf.Lerp(widths[segment],widths[segment+1],u));
                    if(KnockContacts==0 && t>=times[3]){KnockContacts=1;LastKnockContact=hit;Sound(knockSound, CookAndRun.Audio.SoundCue.KnockTap);}if(KnockContacts==1 && t>=times[5]){KnockContacts=2;LastKnockContact=hit;Sound(knockSound, CookAndRun.Audio.SoundCue.KnockTap);}
                });
            }
            hands.gameObject.SetActive(false);registeredArms.enabled=false;npc.gameObject.SetActive(true);SetSupplementNpc(DeliveryNpcPoseSet.Idle,0);
            if(motionPack.cutscenePack!=null)yield return DoorCutscene(true);else yield return Timeline(.55f,t=>SetDoorAngleV41(motionPack.doorOpenAngle*Mathf.SmoothStep(0,1,t/.55f)));Phase=DeliveryPresentationPhase.Choosing;
        }
        IEnumerator HandoffV41()
        {
            if(motionPack.preservePosePixels){yield return HandoffRigidV42();yield break;}
            Phase=DeliveryPresentationPhase.Offering;SetNpcV3(0);envelope.gameObject.SetActive(true);SharedSupportSeconds=0;
            Vector2 target=InComposition(npcGrip.position);float[] times={0,.22f,.47f,.80f};var points=new[]{new Vector2(target.x,-280),new Vector2(target.x,-185),new Vector2(target.x,-100),target};
            float half=animationPack.npcBagPixels.width*npcPixelScale*.55f;Vector2 left=Vector2.zero,right=Vector2.zero,leftRelease=Vector2.zero,rightRelease=Vector2.zero;bool transferred=false,releasing=false;
            yield return Timeline(1.90f,t=>{
                if(!transferred){int npcFrame=t<.22f?0:t<.47f?1:t<.73f?2:3;SetNpcV3(npcFrame);Vector2 bag=t<.80f?Curve(t,times,points):target;envelope.rectTransform.anchoredPosition=bag;
                    left=bag+new Vector2(-half,-43);right=bag+new Vector2(half,-43);
                }
                if(t>=.96f && !transferred){TransferV3();transferred=true;}
                if(transferred && t<1.12f)SharedSupportSeconds=t-.96f;
                int pose=t<.15f?0:t<.36f?1:t<.65f?2:t<1.12f?3:t<1.25f?4:t<1.38f?5:t<1.64f?6:7;
                if(t>=1.38f){if(!releasing){leftRelease=left;rightRelease=right;releasing=true;}Phase=DeliveryPresentationPhase.Retracting;float u=Mathf.SmoothStep(0,1,(t-1.38f)/.52f);left=Vector2.Lerp(leftRelease,new Vector2(-215,-620),u);right=Vector2.Lerp(rightRelease,new Vector2(215,-620),u);}
                RegisterDelivery(pose,left,right);
            });
            hands.gameObject.SetActive(false);registeredArms.enabled=false;
        }
        bool NpcCoveredV41()
        {
            if(motionPack.cutscenePack!=null)return CutsceneDoorPose==0;
            var bounds=(v4Failed?motionPack.angryOpaque:motionPack.calmOpaque)[VisibleNpcFrame];var points=new[]{bounds.min,new Vector2(bounds.xMin,bounds.yMax),bounds.max,new Vector2(bounds.xMax,bounds.yMin)};
            foreach(var p in points){Vector2 point=roomRoot.InverseTransformPoint(npc.rectTransform.TransformPoint((p-npc.sprite.pivot)*motionPack.supplementNpcScale));if(!doorProjection.Covers(point))return false;}return true;
        }
        void AttachInsideDoorV41(int pose)
        {
            if(motionPack.preservePosePixels){npcDoorReach.enabled=false;return;}
            Vector2 source=(v4Failed?motionPack.angryInsideGrip:motionPack.calmInsideGrip)[Mathf.Clamp(pose-4,0,3)];
            float handleHeight=(motionPack.doorHandlePixels[0].y-doorProjection.closedPixels.yMin)*doorProjection.size.y/doorProjection.closedPixels.height;
            Vector2 target=doorProjection.Project(new Vector2(doorProjection.size.x,handleHeight))+Vector2.right*motionPack.insideEdgeInset;
            // 손을 놓은 뒤에는 팔을 문 바깥까지 늘이지 않는다. 먼저 팔이 문 뒤로 들어가며 가려진다.
            target.x=Mathf.Min(target.x,motionPack.npcFoot.x+motionPack.insideGripLimit);
            Vector2 local=npc.rectTransform.InverseTransformPoint(roomRoot.TransformPoint(target));
            npcDoorReach.enabled=true;npcDoorReach.Attach(source,source+motionPack.closeShoulderOffset,local,motionPack.supplementNpcScale);
        }
        IEnumerator CloseDoorV41()
        {
            if(motionPack.cutscenePack!=null){yield return CloseCutsceneDoor();yield break;}
            if(DoorIsClosed)yield break;handleGrip.gameObject.SetActive(false);Phase=DeliveryPresentationPhase.Turning;var set=v4Failed?DeliveryNpcPoseSet.AngryClose:DeliveryNpcPoseSet.CalmClose;
            for(int pose=0;pose<=4;pose++){SetSupplementNpc(set,pose);if(pose==4){DoorHandleContacted=true;AttachInsideDoorV41(pose);}yield return Animate(motionPack.closeSeconds[pose],t=>{});}
            Phase=DeliveryPresentationPhase.ClosingDoor;
            yield return Timeline(.98f,t=>{
                float u=t/.98f;SetSupplementNpc(set,u<.30f?5:u<.65f?6:7);SetDoorAngleV41(motionPack.doorOpenAngle*(1-Mathf.SmoothStep(0,1,u)));
                AttachInsideDoorV41(VisibleNpcFrame);
                // 원래 NPC의 몸→팔→손만 실내 쪽에 그린다. 외부 손잡이 위의 복제 손은 그리지 않는다.
                ExitFullyOccluded=NpcCoveredV41();if(ExitFullyOccluded)npc.gameObject.SetActive(false);
            });
            SetDoorAngleV41(0);ExitFullyOccluded=NpcCoveredV41();npc.gameObject.SetActive(false);handleGrip.gameObject.SetActive(false);envelope.gameObject.SetActive(false);
        }
    }
}
