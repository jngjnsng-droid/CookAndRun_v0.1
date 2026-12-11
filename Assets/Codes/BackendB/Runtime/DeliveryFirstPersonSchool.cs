using System.Collections;
using CookAndRun.Audio;
using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        Vector2 stage1GroundPoint;
        /// <summary>학교 Controller가 Start에 설정하는 표시 옵션. 학교만 기존 튜토리얼 기반 문·봉투 연출을 사용한다.
        /// 다른 스테이지의 연출/주문/판정/소비는 변경하지 않는다.</summary>
        public bool UseTutorialDoorstepPlacement {get;set;}
        void OpenSchool(bool available,bool resetCall=true)
        {
            overlay.SetActive(true);BagGrounded=false;GroundContactTick=GroundReleaseTick=-1;
            lookPitch=0;GroundTransferError=0;
            Phase=DeliveryPresentationPhase.Choosing;EnvelopeOwnedByNpc=false;TransferContinuityError=0;
            DoorHandleContacted=false;ExitFullyOccluded=false;stage1Failed=false;stage1IdleTime=0;
            if(resetCall){KnockContacts=0;BellSoundCount=0;BellPressTick=BellSoundTick=-1;}
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            hands.gameObject.SetActive(false);rightHand.gameObject.SetActive(false);envelope.gameObject.SetActive(false);
            envelope.transform.SetParent(composition,false);envelope.rectTransform.localScale=Vector3.one;
            npc.rectTransform.localScale=Vector3.one;npc.rectTransform.anchoredPosition=stage1Art.npcFoot;
            npc.gameObject.SetActive(available && HasStage1Customer);
            if(HasStage1Customer)Stage1Pose(0);
            // 학교도 기존 현관 연출을 사용한다. 학생은 문 뒤에서 나오고 문짝에 가려진 채 복귀한다.
            composition.Find("ApartmentEntrance").GetComponent<UnityEngine.UI.Image>().sprite=stage1Art.background;
            var clip=(RectTransform)composition.Find("DoorwayNpcClip");clip.sizeDelta=stage1Art.doorway.size;clip.anchoredPosition=stage1Art.doorway.center;
            ((RectTransform)clip.Find("ActorCoordinates")).anchoredPosition=-stage1Art.doorway.center;
            door.gameObject.SetActive(true);Stage1Door(available && HasStage1Customer?7:0);
            LayoutSchool();
        }
        void LayoutSchool()
        {
            var area=((RectTransform)overlay.transform).rect;
            float scale=Mathf.Min(area.width/1280f,area.height/720f),down=UseTutorialDoorstepPlacement?lookPitch/14f:0;
            // 학교 원화를 그대로 두고 시선만 아래로 옮긴다. 문/봉투는 같은 좌표계여서 접지 후 미끄러지지 않는다.
            composition.localScale=Vector3.one*scale*(1+.25f*down);
            composition.anchoredPosition=Vector2.up*(80*down*scale);
            LayoutSpeech();
        }
        void TickSchool()
        {
            if(Phase==DeliveryPresentationPhase.Choosing && npc.gameObject.activeSelf) {
                stage1IdleTime+=Time.deltaTime;Stage1Pose(stage1IdleTime%3.8f>3.64f?1:0);
            }
            LayoutSchool();
        }
        /// <summary>학교 표시 담당: 승인된 노크만 재생하며 문·학생·판정·봉투 소비는 변경하지 않는다.</summary>
        public IEnumerator KnockAtClosedDoor()
        {
            if(stage1Art!=null)yield return CallSchool(DeliveryAction.Knock,false);
        }
        IEnumerator CallSchool(DeliveryAction action,bool openDoor=true)
        {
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
            } else if(action==DeliveryAction.Knock) {
                var hit=new Vector2(-75,8);float[] y={-440,-120,-18,0,-25,0,-110,-500};
                for(int f=0;f<8;f++) {
                    int pose=f;Vector2 from=hit+Vector2.up*(f==0?-540:y[f-1]),to=hit+Vector2.up*y[f];
                    yield return Animate(m.knockSeconds[f],t=>Stage1Hand(m.knock,pose,m.knockContactPixels[pose],m.knockScale,Vector2.Lerp(from,to,t)));
                    if(f==3||f==5){KnockContacts++;LastKnockContact=hit;Sound(knockSound,SoundCue.KnockTap);}
                }
            }
            hands.gameObject.SetActive(false);yield return Animate(.16f,t=>{});
            // Stage1 Controller는 주문 없는 호수에도 기존 주민 외형을 지정한다.
            if(openDoor && HasStage1Customer) {
                Stage1Pose(0);
                for (int i = 1; i <= 7; i++)
                {
                    Stage1Door(i);
                    if (i == 3) npc.gameObject.SetActive(true);
                    yield return Animate(.075f,t=>{});
                }
            }
            Phase=DeliveryPresentationPhase.Choosing;
        }
        Rect SchoolBagBounds()
        {
            var art=Stage1Customer;var b=art.receivedBag;var body=art.opaque[3];float s=stage1Art.npcHeight/body.height;
            Vector2 lower=stage1Art.npcFoot+(b.min-new Vector2(body.center.x,body.yMin))*s;
            return new Rect(lower,b.size*s);
        }
        IEnumerator DeliverSchool(DeliveryResult result,string response)
        {
            bool atDoor=(result.Actions&DeliveryAction.Door)!=0;
            OpenSchool(!atDoor,false);Phase=DeliveryPresentationPhase.Offering;stage1Failed=!result.Success;
            Sound(deliverySound,SoundCue.Handoff);var m=stage1Art.playerHands;
            if(atDoor)BringDoorstepBagForward();
            if(atDoor && UseTutorialDoorstepPlacement)yield return PlaceAtSchoolDoor();
            else {
            Rect bag=atDoor?new Rect(stage1Art.doorway.xMax+12,-284,142,152):SchoolBagBounds();
            if(atDoor)stage1GroundPoint=bag.center;
            var er=envelope.rectTransform;envelope.sprite=stage1Art.bag;er.pivot=Vector2.one*.5f;
            er.sizeDelta=bag.size;er.localScale=Vector3.one;envelope.gameObject.SetActive(true);
            Vector2 target=bag.center,from=new Vector2(0,-410);
            for(int f=0;f<4;f++) {
                int pose=f;Vector2 start=Vector2.Lerp(from,target,f/4f),end=Vector2.Lerp(from,target,(f+1)/4f);
                if(!atDoor)Stage1Pose(f<2?0:2);
                yield return Animate(.20f,t=>{er.anchoredPosition=Vector2.Lerp(start,end,t);Stage1Hand(m.handoff,pose,m.handGripPixels[pose],m.handoffScale,er.anchoredPosition);});
            }
            if(!atDoor) {
                Phase=DeliveryPresentationPhase.Receiving;Stage1Pose(3);EnvelopeOwnedByNpc=true;
                // 그려진 봉투로 소유권 표시를 넘기는 이 프레임에 별도 봉투를 숨긴다. 소비/정산은 Controller에서 이미 끝났다.
                envelope.gameObject.SetActive(false);SharedSupportSeconds=.16f;
                yield return Animate(.16f,t=>{});
            } else {Phase=DeliveryPresentationPhase.GroundContact;BagGrounded=true;GroundContactTick=Time.frameCount;}
            Phase=DeliveryPresentationPhase.Retracting;
            for(int f=4;f<8;f++) {
                int pose=f;Vector2 start=target+Vector2.down*((f-4)*110),end=target+Vector2.down*((f-3)*110);
                yield return Animate(.14f,t=>Stage1Hand(m.handoff,pose,m.handGripPixels[pose],m.handoffScale,Vector2.Lerp(start,end,t)));
            }
            hands.gameObject.SetActive(false);
            if(!atDoor){Stage1Pose(4);yield return Animate(.12f,t=>{});Stage1Pose(result.Success?5:6);}
            }
            Phase=DeliveryPresentationPhase.Reacting;
            notice.text=DeliveryReadableStyle.DisplayText((atDoor?"":response+"\n")+(result.Success?"배달 완료":"배달 완료 · 요청 확인")+"\n"+string.Join("\n",result.Reasons));
            noticeBubble.gameObject.SetActive(true);yield return Animate(Mathf.Max(1.6f,ReactionAudio(result)),t=>LayoutSpeech());
            noticeBubble.gameObject.SetActive(false);notice.gameObject.SetActive(false);speechTail.gameObject.SetActive(false);
            if(!atDoor)yield return CloseSchoolDoor();
            Phase=DeliveryPresentationPhase.Finished;
        }
        IEnumerator PlaceAtSchoolDoor()
        {
            var m=stage1Art.playerHands;var er=envelope.rectTransform;
            npc.gameObject.SetActive(false);envelope.gameObject.SetActive(true);Phase=DeliveryPresentationPhase.Placing;
            // 문턱/걸레받이 높이가 아닌 앞쪽 타일에 둔다. 기울어진 밑면의 높은 쪽도 벽 아래로 내려온다.
            stage1GroundPoint=new Vector2(stage1Art.doorway.xMax+83,stage1Art.doorway.yMin-40);
            Vector2 from=new Vector2(30,-290),contact=Vector2.zero,release=Vector2.zero;bool retracting=false;
            yield return Timeline(2.12f,t=>{
                int pose=t<.18f?0:t<.46f?1:t<.81f?2:t<1.24f?3:t<1.40f?4:t<1.72f?5:t<1.94f?6:7;
                if(!BagGrounded) {
                    float u=Mathf.SmoothStep(0,1,t/1.05f),height=Mathf.Lerp(222,152,u);
                    lookPitch=14*u;LayoutSchool();
                    var sprite=DoorstepBagSprite;var bounds=new Rect(Vector2.zero,sprite.rect.size);
                    envelope.sprite=sprite;er.pivot=new Vector2(bounds.center.x,bounds.yMin)/sprite.rect.size;
                    er.sizeDelta=sprite.rect.size*(height/bounds.height);er.localScale=Vector3.one;
                    er.anchoredPosition=Vector2.Lerp(from,stage1GroundPoint,u);
                    contact=er.anchoredPosition+Vector2.up*(height*.8f);
                    if(t>=1.05f){
                        BagGrounded=true;GroundContactTick=Time.frameCount;Phase=DeliveryPresentationPhase.GroundContact;
                        ShowSlopedPlacedBagShadow(stage1GroundPoint,bounds.width*height/bounds.height,height);
                    }
                }
                if(t>=1.40f && GroundReleaseTick<0){GroundReleaseTick=Time.frameCount;Phase=DeliveryPresentationPhase.Releasing;}
                Vector2 anchor=contact;
                if(t>=1.56f){if(!retracting){release=anchor;retracting=true;}Phase=DeliveryPresentationPhase.Retracting;anchor=Vector2.Lerp(release,release+Vector2.down*430,Mathf.SmoothStep(0,1,(t-1.56f)/.56f));}
                Stage1Hand(m.place,pose,m.placeGripPixels[pose],m.placeScale/(1+.25f*lookPitch/14f),anchor);
            });
            hands.gameObject.SetActive(false);Phase=DeliveryPresentationPhase.LookingUp;
            yield return Timeline(.65f,t=>{lookPitch=14*(1-Mathf.SmoothStep(0,1,t/.65f));LayoutSchool();});
        }
        IEnumerator CloseSchoolDoor()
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
