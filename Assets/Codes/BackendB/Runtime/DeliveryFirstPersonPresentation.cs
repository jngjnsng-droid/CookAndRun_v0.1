using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    public enum DeliveryPresentationPhase { Closed, Choosing, Calling, Offering, Receiving, Retracting, Reacting, Turning, WalkingInside, ClosingDoor, Finished, Placing, GroundContact, Releasing, LookingUp }
    /// <summary>튜토리얼 표시 담당. 기존 세션이 수락한 결과만 재생한다. 소비·판정·정산을 호출하지 않는다.</summary>
    public sealed partial class DeliveryFirstPersonPresentation : MonoBehaviour
    {
        public DeliveryAnimationAssetPack animationPack;
        public DeliveryFirstPersonMotionPack motionPack;
        public GameObject overlay;
        public RectTransform composition, armViewport, npcGrip, npcHead, speechTail;
        public Image door, npc, hands, envelope, rightHand;
        public Sprite[] doorFrames, npcFrames, handFrames;
        public Sprite[] leftArmFrames, rightArmFrames;
        public Vector2 envelopeSize=new Vector2(190,215);
        public Text notice;
        public Image noticeBubble;
        public Button returnButton;
        public AudioSource audioSource;
        public AudioClip knockSound, bellSound, deliverySound;
        public float[] doorBottomOffsets={0,23,23,24};
        public Vector2 doorHinge=new Vector2(-233,-242), npcStanding=new Vector2(0,-198);
        public float doorPixelScale=.893f, npcPixelScale=1.1f;
        /// <summary>Controller/검증 담당 읽기 전용. 표시 여부이며 주문 상태를 바꾸지 않는다.</summary>
        public bool IsOpen => overlay!=null && overlay.activeSelf;
        // 학교 경고가 실제 1인칭 화면의 진입·종료 경계에서 기준값을 읽거나 재생을 정리한다.
        internal event Action<bool> OpenChanged;
        /// <summary>Controller/검증 담당 읽기 전용. 정상 화면 복귀는 Finished 및 DoorIsClosed 확인 뒤 실행한다.</summary>
        public DeliveryPresentationPhase Phase {get;private set;}
        public bool DoorIsClosed {get;private set;}=true;
        public bool EnvelopeOwnedByNpc {get;private set;}
        public int VisibleNpcFrame {get;private set;}
        /// <summary>검증 담당 읽기 전용. 봉투 전환 모서리 오차. 새 팩은 1280×720 현관 픽셀, 이전 표시는 월드 단위다. 주문 상태와 무관하다.</summary>
        public float TransferContinuityError {get;private set;}
        float idleAt,armScale=.8f,armX=-85,armDrop;
        int idleFrame;
        int doorFrame;
        bool gripping;
        float releaseDrop;

        internal void ReserveBagPreviewSpace(System.Collections.Generic.List<Rect> obstacles, RectTransform root)
        {
            if (!IsOpen) return;
            if (IsParkView)
            {
                if (DeliveryUiLayout.Visible(npc.rectTransform))
                    DeliveryUiLayout.ReserveBounds(obstacles, ParkBodyBounds(root));
                return;
            }

            if (stage3Art != null)
            {
                DeliveryUiLayout.ReserveBounds(obstacles, DeliveryUiLayout.Bounds(composition, House3.opening, root));
                if (stage3LeftDoor != null && DeliveryUiLayout.Visible(stage3LeftDoor.rectTransform))
                    DeliveryUiLayout.ReserveBounds(obstacles, DeliveryUiLayout.ImageBounds(stage3LeftDoor, root));
            }
            else if (stage1Art != null)
                DeliveryUiLayout.ReserveBounds(obstacles, DeliveryUiLayout.Bounds(composition, stage1Art.doorway, root));

            if (DeliveryUiLayout.Visible(door.rectTransform))
            {
                var cutscene = stage1Art == null && stage3Art == null ? motionPack?.cutscenePack : null;
                if (cutscene != null)
                {
                    // 전경 문틀과 현재 문짝의 실제 영역을 함께 비워 둔다.
                    if (frontFrame != null && DeliveryUiLayout.Visible(frontFrame.rectTransform))
                        DeliveryUiLayout.ReserveBounds(obstacles, DeliveryUiLayout.Bounds(frontFrame.rectTransform, frontFrame.FrameBounds, root));
                    var leaf = door.rectTransform;
                    Rect opaque = cutscene.doorOpaque[CutsceneDoorPose];
                    float scale = leaf.rect.width / door.sprite.rect.width;
                    DeliveryUiLayout.ReserveBounds(obstacles,
                        DeliveryUiLayout.Bounds(leaf, new Rect(leaf.rect.min + opaque.min * scale, opaque.size * scale), root));
                }
                else DeliveryUiLayout.ReserveBounds(obstacles, DeliveryUiLayout.ImageBounds(door, root));
            }
            if (DeliveryUiLayout.Visible(npc.rectTransform))
                DeliveryUiLayout.ReserveBounds(obstacles, stage3Art != null ? Stage3BodyBounds(root) : DeliveryUiLayout.ImageBounds(npc, root));
        }

        /// <summary>Controller가 F/재개 시 호출. available은 기존 고객 등장 여부. 표시만 초기화하고 호출 기록은 보존한다.</summary>
        public void Open(bool available)
        {
            if(groundShadow!=null)groundShadow.gameObject.SetActive(false);
            bool wasOpen=IsOpen;
            overlay.SetActive(true);
            if(!wasOpen)OpenChanged?.Invoke(true);
            if(IsParkView){OpenPark();return;}
            if(stage3Art!=null){OpenStage3(available);return;}
            if(stage1Art!=null){OpenStage1(available);return;}
            if(motionPack!=null){OpenV4(available);return;}
            if(animationPack!=null){OpenV3(available);return;}
            DeliveryReadableStyle.TextStyle(notice);
            overlay.SetActive(true);Phase=DeliveryPresentationPhase.Choosing;EnvelopeOwnedByNpc=false;TransferContinuityError=0;
            envelope.transform.SetParent(composition,false);envelope.rectTransform.anchorMin=envelope.rectTransform.anchorMax=Vector2.one*.5f;
            envelope.rectTransform.pivot=Vector2.one*.5f;envelope.rectTransform.sizeDelta=envelopeSize;
            envelope.rectTransform.localScale=Vector3.one;envelope.rectTransform.localRotation=Quaternion.identity;envelope.gameObject.SetActive(false);
            notice.text="";noticeBubble.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            gripping=false;releaseDrop=0;hands.gameObject.SetActive(false);if(rightHand!=null)rightHand.gameObject.SetActive(false);npc.gameObject.SetActive(available);npc.rectTransform.anchoredPosition=npcStanding;npc.rectTransform.localScale=Vector3.one;
            SetNpc(0);SetDoor(available?3:0);armDrop=0;idleAt=0;Layout();
        }
        /// <summary>Controller가 취소/중단/복귀 시 호출. 표시만 닫는다. 이동 복원은 Controller 담당이며 확정 주문을 되돌리지 않는다.</summary>
        public void Close()
        {
            bool wasOpen=IsOpen;
            if (IsParkView) ClosePark();
            if(groundShadow!=null)groundShadow.gameObject.SetActive(false);
            if(stage3Art!=null)RestoreStage3BellHand();
            CookAndRun.Audio.GameAudio.StopVoice(this);
            if(motionPack!=null)ResetV4();
            if(animationPack!=null)ResetV3();
            overlay.SetActive(false);hands.gameObject.SetActive(false);envelope.gameObject.SetActive(false);noticeBubble.gameObject.SetActive(false);
            if(wasOpen)OpenChanged?.Invoke(false);
            DeliveryUiLayout.SyncResidentialHud();
            gripping=false;if(rightHand!=null)rightHand.gameObject.SetActive(false);
            if(speechTail!=null)speechTail.gameObject.SetActive(false);Phase=DeliveryPresentationPhase.Closed;if(audioSource!=null)audioSource.Stop();
        }
        void ShowPlacedBagShadow(Vector2 floorContact,float bagWidth)
        {
            if(groundShadow==null)
                groundShadow=new GameObject("봉투 바닥 접지 그림자",typeof(RectTransform),typeof(DeliveryContactShadow)).GetComponent<DeliveryContactShadow>();
            var rect=groundShadow.rectTransform;
            rect.SetParent(composition,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
            rect.anchoredPosition=floorContact+new Vector2(3,-2);
            rect.sizeDelta=new Vector2(bagWidth*1.12f,14);
            rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
            rect.SetAsLastSibling();
            rect.SetSiblingIndex(envelope.transform.GetSiblingIndex());
            groundShadow.color=new Color(.12f,.08f,.04f,.65f);
            groundShadow.raycastTarget=false;groundShadow.gameObject.SetActive(true);
        }
        /// <summary>Controller가 닫힘 완료 후 호출. passed는 실제 결과. 기존 ReturnToShop 요청 버튼만 표시한다.</summary>
        public void ShowReturn(bool passed) {returnButton.gameObject.SetActive(true);returnButton.GetComponentInChildren<Text>().text=passed?"스테이지 선택하기":"주방에서 다시 준비하기";}
        void SetNpc(int frame)
        {
            if(animationPack!=null){SetNpcV3(frame);return;}
            if(Phase==DeliveryPresentationPhase.WalkingInside && VisibleNpcFrame!=frame)NpcFootstep();
            VisibleNpcFrame=frame;npc.sprite=npcFrames[frame];npc.rectTransform.sizeDelta=npc.sprite.rect.size*npcPixelScale;
            float foot=npc.sprite.pivot.x/npc.sprite.rect.width;npc.rectTransform.pivot=new Vector2(foot,0);
            npcHead.anchorMin=npcHead.anchorMax=npcGrip.anchorMin=npcGrip.anchorMax=new Vector2(foot,0);
            npcHead.anchoredPosition=new Vector2(npc.rectTransform.sizeDelta.x*.42f,npc.rectTransform.sizeDelta.y*.96f);
            npcGrip.anchoredPosition=new Vector2((frame==6?15:frame==7||frame==8?28:0)*npcPixelScale/1.1f,134*npcPixelScale/1.1f);
        }
        void SetDoor(int frame)
        {
            if(animationPack!=null){SetDoorV3(frame);return;}
            OpeningSound(frame>0);
            var s=doorFrames[frame];door.sprite=s;door.rectTransform.pivot=new Vector2(s.pivot.x/s.rect.width,s.pivot.y/s.rect.height);
            float scale=doorPixelScale*doorFrames[0].rect.height/s.rect.height;
            door.rectTransform.sizeDelta=s.rect.size*scale;door.rectTransform.anchoredPosition=doorHinge;DoorIsClosed=frame==0;doorFrame=frame;
        }
        void Arms(int pose,float scale,float x,float drop=0) {hands.sprite=handFrames[pose];hands.gameObject.SetActive(true);armScale=scale;armX=x;armDrop=drop;LayoutArms();}
        void LayoutArms()
        {
            if(motionPack!=null){LayoutHandsV4();return;}
            if(animationPack!=null){LayoutHandsV3();return;}
            if(gripping && rightHand!=null) {LayoutGrippingArms();return;}
            if(hands.sprite==null)return;float scale=composition.localScale.x;
            hands.rectTransform.sizeDelta=hands.sprite.rect.size*(armScale*scale);hands.rectTransform.localScale=Vector3.one;hands.rectTransform.localRotation=Quaternion.identity;
            hands.rectTransform.anchoredPosition=new Vector2(armX*scale,(-6-armDrop)*scale);
        }
        // 프론트 표시 전용: 봉투 옆면의 두 접점에서 팔 위치를 계산한다. 그림 크기/비율은 균일 배율로 보존한다.
        void LayoutGrippingArms()
        {
            float scale=composition.localScale.x;
            Vector2 center=InComposition(envelope.rectTransform.position);
            float width=envelope.rectTransform.rect.width*envelope.rectTransform.lossyScale.x/composition.lossyScale.x;
            for(int side=0;side<2;side++) {
                var image=side==0?hands:rightHand;var rect=image.rectTransform;
                rect.anchorMin=rect.anchorMax=Vector2.one*.5f;
                rect.pivot=new Vector2(side==0?.78f:.22f,.81f);
                rect.sizeDelta=image.sprite.rect.size*(.94f*scale);rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
                rect.anchoredPosition=(center+new Vector2((side==0?-1:1)*width*.46f,18-releaseDrop))*scale;
            }
        }
        void GripPose(int pose)
        {
            gripping=true;hands.sprite=leftArmFrames[pose];rightHand.sprite=rightArmFrames[pose];
            hands.gameObject.SetActive(true);rightHand.gameObject.SetActive(true);LayoutGrippingArms();
        }
        void Sound(AudioClip clip, CookAndRun.Audio.SoundCue fallback) {
            if(audioSource!=null && clip!=null) { audioSource.mute=Application.isBatchMode;audioSource.PlayOneShot(clip); }
            else CookAndRun.Audio.GameAudio.Play(fallback);
        }
        bool skipAnimation;
        bool SkipAnimationRequested()
        {
            if (Time.timeScale > 0 && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                skipAnimation = true;
            return skipAnimation;
        }
        IEnumerator Animate(float seconds,Action<float> sample)
        {
            float elapsed=0;
            while(elapsed<seconds && !SkipAnimationRequested())
            {
                if(Time.deltaTime>0){sample(Mathf.SmoothStep(0,1,elapsed/seconds));elapsed+=Time.deltaTime;}
                yield return null;
            }
            while(Time.deltaTime<=0)yield return null;
            sample(1); // 마지막 자세/문 상태를 적용하고 기존 정산 흐름으로 반환한다.
        }
        Vector2 InComposition(Vector3 world) => composition.InverseTransformPoint(world);
        /// <summary>Controller가 호출 기록을 승인한 후 호출. scaled 초를 사용하므로 명시적 일시정지 중 멈춘다. 반환 후 직접 전달을 허용한다.</summary>
        public IEnumerator Call(DeliveryAction action)
        {
            if(stage3Art!=null){yield return CallStage3(action);yield break;}
            skipAnimation=false;
            if(stage1Art!=null){yield return CallStage1(action);yield break;}
            if(motionPack!=null){yield return CallV4(action);yield break;}
            if(animationPack!=null){yield return CallV3(action);yield break;}
            Phase=DeliveryPresentationPhase.Calling;gripping=false;bool bell=action==DeliveryAction.Bell;int pose=bell?2:1;float x=bell?520:-190,reachScale=bell?1.6f:1.35f;
            hands.rectTransform.anchorMin=hands.rectTransform.anchorMax=new Vector2(.5f,0);hands.rectTransform.pivot=new Vector2(.5f,0);
            yield return Animate(.32f,t=>Arms(pose,Mathf.Lerp(.8f,reachScale,t),Mathf.Lerp(0,x,t),Mathf.Lerp(360,0,t)));
            if(bell)Sound(bellSound,CookAndRun.Audio.SoundCue.Bell);
            for(int i=0;i<(bell?1:2);i++) {
                if(!bell)Sound(knockSound,CookAndRun.Audio.SoundCue.KnockTap);
                yield return Animate(.24f,t=>Arms(pose,reachScale-Mathf.Sin(t*Mathf.PI)*.035f,x));
            }
            yield return Animate(.3f,t=>Arms(pose,reachScale,x,t*500));hands.gameObject.SetActive(false);npc.gameObject.SetActive(true);SetNpc(0);
            for(int i=1;i<=3;i++){SetDoor(i);yield return Animate(.13f,t=>{});}Phase=DeliveryPresentationPhase.Choosing;
        }
        /// <summary>Controller 전용. TryDeliverAccepted가 수락한 저장 결과와 응답을 받는다. 거부된 요청에는 호출하지 않는다.
        /// 수령/팔 회수/실내 보행/완전 닫힘을 마친 뒤 반환한다. 재생 도중 데이터 소비/정산은 하지 않는다.</summary>
        public IEnumerator Deliver(DeliveryResult result,string response, CookAndRun.Audio.NpcVoice voice=CookAndRun.Audio.NpcVoice.Female)
        {
            // 프론트/B: 실제 NPC 음색을 전달. 문 앞 배달은 음성을 생략. 기존 결과를 읽기만 한다.
            skipAnimation=false;
            reactionVoice=voice;
            yield return DeliverSequence(result,response);
            if(!IsParkView && (result.Actions&DeliveryAction.Door)==0 && DoorIsClosed) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.DoorClose);
        }
        CookAndRun.Audio.NpcVoice reactionVoice;
        float ReactionAudio(DeliveryResult result)
        {
            float seconds=CookAndRun.Audio.GameAudio.PlayDelivery(result,result.Success,
                (result.Actions&DeliveryAction.Door)!=0?CookAndRun.Audio.NpcVoice.None:reactionVoice,this);
            if(seconds>0)CookAndRun.Feedback.GameFeedback.Celebrate(npc.gameObject.activeInHierarchy?npcHead:notice.rectTransform,result.Success,!npc.gameObject.activeInHierarchy,npc.gameObject.activeInHierarchy?new Vector2(-40,-10):Vector2.zero);
            return seconds;
        }
        void OpeningSound(bool opening)
        {
            if(opening&&DoorIsClosed&&Phase==DeliveryPresentationPhase.Calling)
                CookAndRun.Audio.GameAudio.PlayThrottled(CookAndRun.Audio.SoundCue.DoorOpen,.3f);
        }
        void NpcFootstep() { CookAndRun.Audio.GameAudio.PlayThrottled(CookAndRun.Audio.SoundCue.NpcStep,.22f); }
        IEnumerator DeliverSequence(DeliveryResult result,string response)
        {
            if(IsParkView){yield return DeliverPark(result,response);yield break;}
            if(stage3Art!=null){yield return DeliverStage3(result,response);yield break;}
            if(stage1Art!=null){yield return DeliverStage1(result,response);yield break;}
            if(motionPack!=null){yield return DeliverV4(result,response);yield break;}
            if(animationPack!=null){yield return DeliverV3(result,response);yield break;}
            bool atDoor=(result.Actions&DeliveryAction.Door)!=0;Open(!atDoor);Phase=DeliveryPresentationPhase.Offering;
            envelope.gameObject.SetActive(true);Sound(deliverySound, CookAndRun.Audio.SoundCue.Handoff);
            Vector2 from=new Vector2(-120,-270),target=atDoor?new Vector2(-120,-306):InComposition(npcGrip.position);
            envelope.rectTransform.anchoredPosition=from+Vector2.down*90;envelope.rectTransform.localScale=Vector3.one;
            GripPose(0);
            yield return Animate(.3f,t=>{envelope.rectTransform.anchoredPosition=from+Vector2.down*(90*(1-t));LayoutGrippingArms();});if(!atDoor)SetNpc(2);
            // 팔과 봉투는 같은 접점에서 함께 전진한다. 수령 직전까지 플레이어 소유이며 크기를 갑자기 바꾸지 않는다.
            GripPose(3);
            yield return Animate(.55f,t=>{envelope.rectTransform.anchoredPosition=Vector2.Lerp(from,target,t);LayoutGrippingArms();});
            if(!atDoor) {
                Phase=DeliveryPresentationPhase.Receiving;SetNpc(3);
                // 같은 봉투를 월드 위치/배율 보존으로 이관한다. 봉투를 숨기거나 봉투 포함 NPC를 겹치지 않는다.
                var before=new Vector3[4];envelope.rectTransform.GetWorldCorners(before);
                Vector3 position=envelope.rectTransform.position;Quaternion rotation=envelope.rectTransform.rotation;
                envelope.transform.SetParent(npcGrip,true);envelope.rectTransform.position=position;envelope.rectTransform.rotation=rotation;EnvelopeOwnedByNpc=true;
                var after=new Vector3[4];envelope.rectTransform.GetWorldCorners(after);
                for(int i=0;i<4;i++)TransferContinuityError=Mathf.Max(TransferContinuityError,Vector3.Distance(before[i],after[i]));
                yield return Animate(.18f,t=>{});
            }
            Phase=DeliveryPresentationPhase.Retracting;GripPose(5);yield return Animate(.4f,t=>{releaseDrop=t*270;LayoutGrippingArms();});hands.gameObject.SetActive(false);rightHand.gameObject.SetActive(false);gripping=false;
            Phase=DeliveryPresentationPhase.Reacting;if(!atDoor)SetNpc(result.Success?4:5);
            notice.text=DeliveryReadableStyle.DisplayText((atDoor?"":response+"\n")+(result.Success?"배달 완료":"배달 완료 · 요청 확인")+"\n"+string.Join("\n",result.Reasons));
            noticeBubble.gameObject.SetActive(true);LayoutSpeech();yield return Animate(Mathf.Max(1.6f,ReactionAudio(result)),t=>LayoutSpeech());
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            if(!atDoor) {
                Phase=DeliveryPresentationPhase.Turning;foreach(int i in new[]{6,7,8}){SetNpc(i);yield return Animate(.15f,t=>{});}
                envelope.gameObject.SetActive(false);Phase=DeliveryPresentationPhase.WalkingInside;
                Vector2 start=npc.rectTransform.anchoredPosition,end=start+new Vector2(-470,160);
                yield return Animate(1.05f,t=>{SetNpc((int)(t*8)%2==0?9:10);npc.rectTransform.anchoredPosition=Vector2.Lerp(start,end,t)+Vector2.up*Mathf.Sin(t*Mathf.PI*8)*2;npc.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,.82f,t);});
                // 전신이 개구부 왼쪽 경계 뒤에 완전히 가려진 뒤 정리하고 문을 닫는다.
                npc.gameObject.SetActive(false);yield return CloseDoor();
            }
            Phase=DeliveryPresentationPhase.Finished;
        }
        /// <summary>Controller가 표시 종료 직전 닫힘 누락을 복구할 때 호출한다. scaled 초로 실제 닫힘을 끝낸 뒤 고객을 가린다. 소비/정산 없음.</summary>
        public IEnumerator CloseDoor()
        {
            if(stage1Art!=null){yield return CloseStage1Door();yield break;}
            if(motionPack!=null){yield return CloseDoorV4();yield break;}
            if(animationPack!=null){yield return CloseDoorV3();yield break;}
            Phase=DeliveryPresentationPhase.ClosingDoor;
            for(int i=Mathf.Min(2,doorFrame-1);i>=0;i--){SetDoor(i);yield return Animate(.16f,t=>{});}
            SetDoor(0);npc.gameObject.SetActive(false);envelope.gameObject.SetActive(false);
        }
        void LayoutSpeech()
        {
            if(!noticeBubble.gameObject.activeSelf)return;notice.gameObject.SetActive(true);
            if(stage3Art!=null){LayoutStage3Speech();return;}
            Vector2 head=npc.gameObject.activeSelf?InComposition(npcHead.position):new Vector2(-85,-205);
            float maxWidth=animationPack!=null?Mathf.Clamp(625-head.x-24,280,455):455;
            float width=Mathf.Clamp(notice.preferredWidth+32,180,maxWidth);notice.rectTransform.sizeDelta=new Vector2(width-38,110);
            float height=Mathf.Clamp(notice.preferredHeight+28,64,180);Vector2 position=head+new Vector2(width*.5f+35,height*.5f+20);
            // Stage1 문 앞 배달 안내는 커진 바닥 봉투를 가리지 않도록 화면 중앙 위에 둔다.
            if(stage1Art!=null && !npc.gameObject.activeSelf)position=new Vector2(0,70);
            var area=((RectTransform)overlay.transform).rect;float scale=Mathf.Max(.01f,composition.localScale.x);Vector2 half=area.size/(2*scale);
            Vector2 bounds=animationPack!=null?Vector2.Min(half,new Vector2(640,360)):half;
            float top=animationPack!=null?Mathf.Min(350,half.y-110/scale):half.y-110/scale;
            position.x=Mathf.Clamp(position.x,-bounds.x+width*.5f+14,bounds.x-width*.5f-14);
            position.y=Mathf.Clamp(position.y,-bounds.y+height*.5f+20,top-height*.5f);
            if(position.x+width*.5f>half.x-235/scale && position.y+height*.5f>half.y-140/scale)
                position.y=Mathf.Min(position.y,half.y-150/scale-height*.5f);
            noticeBubble.rectTransform.sizeDelta=new Vector2(width,height);noticeBubble.rectTransform.anchoredPosition=position;
            notice.rectTransform.anchoredPosition=position;notice.rectTransform.sizeDelta=new Vector2(width-34,height-26);
            if(npc.gameObject.activeSelf) {
                speechTail.gameObject.SetActive(true);Vector2 edge=new Vector2(Mathf.Clamp(head.x,position.x-width*.5f+15,position.x+width*.5f-15),position.y-height*.5f+4),direction=head-edge;
                speechTail.anchoredPosition=edge;speechTail.pivot=new Vector2(.5f,1);speechTail.sizeDelta=new Vector2(20,Mathf.Clamp(direction.magnitude,12,100));
                speechTail.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg+90);
            } else speechTail.gameObject.SetActive(false);
        }
        void Layout()
        {
            if(stage1Art!=null){LayoutStage1();return;}
            var area=((RectTransform)overlay.transform).rect;float scale=Mathf.Min(area.width/1280f,area.height/720f);composition.localScale=Vector3.one*scale;
            float fit=scale;var cut=motionPack!=null?motionPack.cutscenePack:null;if(cut!=null){scale*=cut.framingScale;composition.localScale=Vector3.one*scale;}
            bool full=motionPack!=null && motionPack.continuousV41;
            if(full)composition.anchoredPosition=new Vector2(0,-Mathf.Max(0,(area.height-720*scale)*.5f));
            if(cut!=null)composition.anchoredPosition=new Vector2(0,-Mathf.Max(0,(area.height-720*fit)*.5f)+cut.framingY*fit);
            // 레터박스가 있는 비율에서도 팔은 실제 현관 뷰포트 아래에서 이어진다. 잘린 소매가 검은 여백에 뜨지 않는다.
            armViewport.anchorMin=armViewport.anchorMax=Vector2.one*.5f;armViewport.anchoredPosition=full?Vector2.zero:composition.anchoredPosition;armViewport.sizeDelta=full?area.size:new Vector2(1280,720)*scale;
            if(motionPack!=null)LayoutViewV4();LayoutArms();LayoutSpeech();
        }
        void LateUpdate() {if(!IsOpen)return;if(IsParkView){TickPark();return;}if(stage3Art!=null){TickStage3();return;}if(stage1Art!=null){TickStage1();return;}if(motionPack!=null)TickIdleV4();Layout();if(animationPack==null && Phase==DeliveryPresentationPhase.Choosing && npc.gameObject.activeSelf && Time.time>=idleAt){SetNpc(idleFrame++%2);idleAt=Time.time+.7f;}}
        void OnDisable(){if(overlay!=null)Close();}
    }
}
