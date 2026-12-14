using System.Collections;
using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        Vector2 v3HandPosition;
        float v3HandScale;
        bool v3FollowingEnvelope;
        int v3HandFrame=-1;
        /// <summary>표시/검증 읽기 전용: 실제 manifest 프레임 번호. 벨의 기존 보완 손은 -1이다.</summary>
        public int VisibleHandFrame=>motionPack!=null?v4HandFrame:v3HandFrame;
        /// <summary>표시/검증 읽기 전용: 문 manifest의 현재 프레임(0 닫힘, 7 열림).</summary>
        public int VisibleDoorFrame=>doorFrame;
        /// <summary>표시/검증 읽기 전용: 별도 봉투 대신 NPC에 그려진 봉투가 보이는지 읽는다.</summary>
        public bool NpcBagVisible=>npc.gameObject.activeSelf && (stage1Art!=null && VisibleNpcFrame>=3 || motionPack!=null && (NpcPoseSet==DeliveryNpcPoseSet.CalmClose || NpcPoseSet==DeliveryNpcPoseSet.AngryClose) || animationPack!=null && NpcPoseSet==DeliveryNpcPoseSet.Receiving && animationPack.HasPaintedBag(VisibleNpcFrame));
        /// <summary>표시/검증 읽기 전용: 마지막 보행 후 불투명 신체가 실제 문틀 마스크 밖에 들어간 상태.</summary>
        public bool ExitFullyOccluded {get;private set;}
        /// <summary>검증 읽기 전용: 종료된 보행 포즈 수. 주문 진행 수가 아니다.</summary>
        public int CompletedWalkSteps {get;private set;}
        /// <summary>검증 읽기 전용: 마지막 노크 주먹 접점(1280×720 현관 좌표). 주문 상태를 바꾸지 않는다.</summary>
        public Vector2 LastKnockContact {get;private set;}
        Vector2 V3BagOffset => (animationPack.npcBagPixels.center-animationPack.npc[4].pivot)*npcPixelScale;
        void OpenV3(bool available)
        {
            overlay.SetActive(true);Phase=DeliveryPresentationPhase.Choosing;EnvelopeOwnedByNpc=false;TransferContinuityError=0;ExitFullyOccluded=false;CompletedWalkSteps=0;
            DeliveryReadableStyle.TextStyle(notice);notice.text="";notice.gameObject.SetActive(false);noticeBubble.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            envelope.transform.SetParent(composition,false);var r=envelope.rectTransform;r.anchorMin=r.anchorMax=Vector2.one*.5f;
            envelope.sprite=animationPack.envelope;
            r.pivot=animationPack.envelope.pivot/animationPack.envelope.rect.size;r.localScale=Vector3.one;r.localRotation=Quaternion.identity;
            r.sizeDelta=animationPack.envelope.rect.size*(animationPack.npcBagPixels.width*npcPixelScale/animationPack.envelopeOpaquePixels.width);
            envelope.gameObject.SetActive(false);hands.gameObject.SetActive(false);if(rightHand!=null)rightHand.gameObject.SetActive(false);
            v3FollowingEnvelope=false;v3HandFrame=-1;
            npc.rectTransform.anchoredPosition=npcStanding;npc.rectTransform.localScale=Vector3.one;npc.gameObject.SetActive(available);
            SetNpcV3(0);SetDoorV3(available?7:0);Layout();
        }
        void ResetV3(){v3FollowingEnvelope=false;v3HandFrame=-1;if(rightHand!=null)rightHand.gameObject.SetActive(false);}
        void SetNpcV3(int frame)
        {
            NpcPoseSet=DeliveryNpcPoseSet.Receiving;
            VisibleNpcFrame=frame;var s=animationPack.npc[frame];npc.sprite=s;
            npc.rectTransform.sizeDelta=s.rect.size*npcPixelScale;npc.rectTransform.pivot=s.pivot/s.rect.size;
            npcHead.anchorMin=npcHead.anchorMax=npcGrip.anchorMin=npcGrip.anchorMax=npc.rectTransform.pivot;
            npcHead.anchoredPosition=(animationPack.npcHeadPixels[frame]-s.pivot)*npcPixelScale;
            npcGrip.anchoredPosition=V3BagOffset;
        }
        void SetDoorV3(int frame)
        {
            if(motionPack!=null && motionPack.continuousV41 && doorProjection!=null){SetDoorAngleV41(frame*motionPack.doorOpenAngle/7);return;}
            OpeningSound(frame>0);doorFrame=frame;DoorIsClosed=frame==0;door.sprite=animationPack.doors[frame];
            door.rectTransform.pivot=door.sprite.pivot/door.sprite.rect.size;
            door.rectTransform.sizeDelta=door.sprite.rect.size*doorPixelScale;
            door.rectTransform.anchoredPosition=doorHinge;
        }
        void HandV3(int frame,bool followEnvelope=true)
        {
            v3HandFrame=frame;hands.sprite=animationPack.handoff[frame];v3HandScale=animationPack.handPixelScale;v3FollowingEnvelope=followEnvelope;
            hands.gameObject.SetActive(true);if(rightHand!=null)rightHand.gameObject.SetActive(false);LayoutHandsV3();
        }
        void LayoutHandsV3()
        {
            if(hands.sprite==null)return;
            float canvasScale=composition.localScale.x;var r=hands.rectTransform;
            r.anchorMin=r.anchorMax=Vector2.one*.5f;r.pivot=hands.sprite.pivot/hands.sprite.rect.size;
            r.sizeDelta=hands.sprite.rect.size*(v3HandScale*canvasScale);r.localScale=Vector3.one;r.localRotation=Quaternion.identity;
            if(v3FollowingEnvelope && v3HandFrame>=0) {
                Vector2 grip=(animationPack.handoffGripPixels[v3HandFrame]-hands.sprite.pivot)*v3HandScale;
                v3HandPosition=InComposition(envelope.rectTransform.position)-grip;
            }
            r.anchoredPosition=v3HandPosition*canvasScale;
        }
        IEnumerator CallV3(DeliveryAction action)
        {
            Phase=DeliveryPresentationPhase.Calling;v3FollowingEnvelope=false;
            if(action==DeliveryAction.Bell) {
                // 새 팩에는 벨 시트가 없다. 기존에 승인한 맨손 포인팅 Sprite만 벨에 재사용한다.
                v3HandFrame=-1;hands.sprite=animationPack.bellFallback;v3HandScale=1.5f;hands.gameObject.SetActive(true);
                Vector2 finger=new Vector2(hands.sprite.rect.width*.05f,hands.sprite.rect.height*.95f);
                Vector2 target=animationPack.PorchPoint(animationPack.bellPixels)-(finger-hands.sprite.pivot)*v3HandScale;
                yield return Animate(.25f,t=>{v3HandPosition=Vector2.Lerp(target+Vector2.down*350,target,t);LayoutHandsV3();});
                Sound(bellSound, CookAndRun.Audio.SoundCue.Bell);yield return Animate(.14f,t=>{v3HandPosition=target+Vector2.left*(Mathf.Sin(t*Mathf.PI)*7);LayoutHandsV3();});
                yield return Animate(.25f,t=>{v3HandPosition=target+Vector2.down*(t*400);LayoutHandsV3();});
            } else {
                v3HandScale=1.15f;hands.gameObject.SetActive(true);
                float[] x={100,108,112,98,114,96,108,114};
                for(int frame=0;frame<8;frame++) {
                    int current=frame;v3HandFrame=frame;hands.sprite=animationPack.knock[frame];
                    Vector2 from=frame==0?new Vector2(x[frame],-500):v3HandPosition,to=new Vector2(x[frame],-355-(frame==7?60:0));
                    if(frame==3 || frame==5)Sound(knockSound, CookAndRun.Audio.SoundCue.KnockTap);
                    yield return Animate(animationPack.knockSeconds[frame],t=>{
                        v3HandPosition=Vector2.Lerp(from,to,t);LayoutHandsV3();
                        if(current==3 || current==5)LastKnockContact=v3HandPosition+(new Vector2(85,267)-hands.sprite.pivot)*v3HandScale;
                    });
                }
                yield return Animate(.12f,t=>{v3HandPosition.y=Mathf.Lerp(-415,-650,t);LayoutHandsV3();});
            }
            hands.gameObject.SetActive(false);npc.gameObject.SetActive(true);SetNpcV3(0);
            for(int i=1;i<=7;i++){SetDoorV3(i);yield return Animate(.075f,t=>{});}Phase=DeliveryPresentationPhase.Choosing;
        }
        IEnumerator OfferV3(int pose,Vector2 target,float duration,float scale)
        {
            Vector2 from=envelope.rectTransform.anchoredPosition;float oldScale=envelope.rectTransform.localScale.x;
            HandV3(pose);
            yield return Animate(duration,t=>{envelope.rectTransform.anchoredPosition=Vector2.Lerp(from,target,t);envelope.rectTransform.localScale=Vector3.one*Mathf.Lerp(oldScale,scale,t);LayoutHandsV3();});
        }
        Vector2[] SeparateBagCornersV3()
        {
            var p=animationPack;float factor=envelope.rectTransform.rect.width/p.envelope.rect.width;
            Rect b=p.envelopeOpaquePixels;Vector2 pivot=p.envelope.pivot;
            var points=new[]{new Vector2(b.xMin,b.yMin),new Vector2(b.xMin,b.yMax),new Vector2(b.xMax,b.yMax),new Vector2(b.xMax,b.yMin)};
            for(int i=0;i<4;i++)points[i]=InComposition(envelope.rectTransform.TransformPoint((points[i]-pivot)*factor));return points;
        }
        void TransferV3()
        {
            // 손 인계에는 Contact를 호출하지 않는다. 이 효과는 비활성화 후에도 봉투 복제본을
            // 0.18초간 비균일하게 눌러 표시하여 NPC 원화 위에 다른 크기의 봉투를 겹쳤다.
            var before=SeparateBagCornersV3();
            SetNpcV3(4);
            var b=animationPack.npcBagPixels;var sprite=npc.sprite;
            var after=new[]{b.min,new Vector2(b.xMin,b.yMax),b.max,new Vector2(b.xMax,b.yMin)};
            Vector2 pixelsToRect=npc.rectTransform.rect.size/sprite.rect.size;
            for(int i=0;i<after.Length;i++)
                after[i]=InComposition(npc.rectTransform.TransformPoint(Vector2.Scale(after[i]-sprite.pivot,pixelsToRect)));
            for(int i=0;i<4;i++)TransferContinuityError=Mathf.Max(TransferContinuityError,Vector2.Distance(before[i],after[i]));
            // 수령 포즈의 피벗/앵커를 먼저 확정한 다음 부모를 바꾼다. 현재 월드 위치/회전/배율 보존.
            envelope.transform.SetParent(npcGrip,true);EnvelopeOwnedByNpc=true;
            // ready_to_grip(3) → hold_bag(4): 별도 Sprite도 NPC 수령 셀의 같은 봉투 픽셀을 참조한다.
            // 같은 위치/배율에서 원화의 손가락 가림으로 인계하며 한 프레임에 하나만 표시한다. 소비/판정은 하지 않는다.
            envelope.gameObject.SetActive(false);Phase=DeliveryPresentationPhase.Receiving;
        }
        IEnumerator DeliverV3(DeliveryResult result,string response)
        {
            bool atDoor=(result.Actions&DeliveryAction.Door)!=0;OpenV3(!atDoor);Phase=DeliveryPresentationPhase.Offering;Sound(deliverySound, CookAndRun.Audio.SoundCue.Handoff);
            if(atDoor)BringDoorstepBagForward();
            Vector2 target=atDoor?new Vector2(0,-300):InComposition(npcGrip.position);float x=target.x;
            envelope.gameObject.SetActive(true);envelope.rectTransform.anchoredPosition=new Vector2(x,-430);envelope.rectTransform.localScale=Vector3.one*1.10f;
            yield return OfferV3(0,new Vector2(x,-278),.16f,1.10f);
            if(!atDoor)SetNpcV3(1);yield return OfferV3(1,new Vector2(x,-220),.20f,1.07f);
            if(!atDoor)SetNpcV3(2);yield return OfferV3(2,new Vector2(x,-186),.25f,1.02f);
            if(!atDoor)SetNpcV3(3);yield return OfferV3(3,target,atDoor?.35f:.18f,1);
            yield return Animate(.12f,t=>{});
            if(!atDoor)TransferV3();
            // 4/5의 손가락 펼침을 봉투 접점에 맞춘 뒤 회수한다. 양팔이 들어 있는 셀을 한 번만 그린다.
            for(int frame=4;frame<=7;frame++) {
                if(frame==6)Phase=DeliveryPresentationPhase.Retracting;
                HandV3(frame,false);
                Vector2 grip=(animationPack.handoffGripPixels[frame]-hands.sprite.pivot)*v3HandScale;
                Vector2 origin=target-grip;origin.y=Mathf.Min(origin.y,-390);
                Vector2 from=origin+Vector2.down*(frame>=6?(frame-6)*110:0),to=origin+Vector2.down*(frame>=6?(frame-5)*110:0);
                yield return Animate(frame<6?.12f:.18f,t=>{v3HandPosition=Vector2.Lerp(from,to,t);LayoutHandsV3();});
            }
            yield return Animate(.12f,t=>{v3HandPosition.y-=Time.deltaTime*1400;LayoutHandsV3();});hands.gameObject.SetActive(false);
            Phase=DeliveryPresentationPhase.Reacting;if(!atDoor)SetNpcV3(result.Success?5:6);
            notice.text=DeliveryReadableStyle.DisplayText((atDoor?"":response+"\n")+(result.Success?"배달 완료":"배달 완료 · 요청 확인")+"\n"+string.Join("\n",result.Reasons));
            noticeBubble.gameObject.SetActive(true);LayoutSpeech();yield return Animate(Mathf.Max(1.5f,ReactionAudio(result)),t=>LayoutSpeech());
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            if(!atDoor) {
                Phase=DeliveryPresentationPhase.Turning;
                for(int frame=8;frame<=11;frame++){SetNpcV3(frame);yield return Animate(.13f,t=>{});}
                Phase=DeliveryPresentationPhase.WalkingInside;Vector2 start=npc.rectTransform.anchoredPosition;
                for(int step=0;step<12;step++) {
                    int current=step;SetNpcV3(12+step%4);
                    yield return Animate(.14f,t=>{
                        float progress=(current+t)/12f;
                        npc.rectTransform.anchoredPosition=start+new Vector2(415*progress,240*progress)+Vector2.up*(current%2==0?Mathf.Sin(t*Mathf.PI)*2:0);
                        npc.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,.68f,progress);
                    });CompletedWalkSteps++;NpcFootstep();
                }
                var bounds=animationPack.npcOpaquePixels[VisibleNpcFrame];var sprite=npc.sprite;
                Vector2 left=((RectTransform)npc.transform.parent).InverseTransformPoint(npc.rectTransform.TransformPoint((new Vector2(bounds.xMin,bounds.center.y)-sprite.pivot)*npcPixelScale));
                ExitFullyOccluded=left.x>=((RectTransform)npc.transform.parent).rect.xMax;
                npc.gameObject.SetActive(false);yield return CloseDoorV3();
            }
            Phase=DeliveryPresentationPhase.Finished;
        }
        IEnumerator CloseDoorV3()
        {
            Phase=DeliveryPresentationPhase.ClosingDoor;
            for(int i=doorFrame;i>=0;i--){SetDoorV3(i);yield return Animate(.075f,t=>{});}
            SetDoorV3(0);npc.gameObject.SetActive(false);envelope.gameObject.SetActive(false);
        }
    }
}
