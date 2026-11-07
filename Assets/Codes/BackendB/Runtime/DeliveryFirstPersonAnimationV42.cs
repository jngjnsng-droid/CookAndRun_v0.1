using System.Collections;
using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        IEnumerator PlaceRigidV42()
        {
            Phase=DeliveryPresentationPhase.Placing;npc.gameObject.SetActive(false);envelope.gameObject.SetActive(true);
            Vector3 from=motionPack.heldBagPosition,to=new Vector3(motionPack.groundPoint.x,-motionPack.eyeHeight,motionPack.groundPoint.y);
            Vector2 contact=Vector2.zero,release=Vector2.zero;bool grounded=false,retracting=false;
            yield return Timeline(2.12f,t=>{
                int pose=t<.18f?0:t<.46f?1:t<.81f?2:t<1.24f?3:t<1.40f?4:t<1.72f?5:t<1.94f?6:7;
                if(!grounded){
                    float u=Mathf.SmoothStep(0,1,t/1.05f);lookPitch=motionPack.lookDownDegrees*u;LayoutViewV4();
                    int bagFrame=Mathf.Min(3,pose);BagViewV4(bagFrame,Vector3.Lerp(from,to,u));
                    float height=motionPack.bagOpaque[bagFrame].height*motionPack.bagPixelWorldScale*envelope.rectTransform.localScale.x;
                    contact=envelope.rectTransform.anchoredPosition+Vector2.up*(height*.30f);
                    if(t>=1.05f){FixBagToGroundV4();grounded=true;}
                }
                if(t>=1.40f&&GroundReleaseTick<0){GroundReleaseTick=Time.frameCount;Phase=DeliveryPresentationPhase.Releasing;}
                Vector2 anchor=contact;
                if(t>=1.56f){if(!retracting){release=anchor;retracting=true;}Phase=DeliveryPresentationPhase.Retracting;anchor=Vector2.Lerp(release,release+Vector2.down*430,Mathf.SmoothStep(0,1,(t-1.56f)/.56f));}
                PoseHandV4(motionPack.place,pose,motionPack.placeScale,motionPack.placeGripPixels[pose],anchor);
            });
            hands.gameObject.SetActive(false);Phase=DeliveryPresentationPhase.LookingUp;
            yield return Timeline(.65f,t=>{lookPitch=motionPack.lookDownDegrees*(1-Mathf.SmoothStep(0,1,t/.65f));LayoutViewV4();});
        }
        // 기존 8포즈가 가진 손 크기/팔 길이를 그대로 사용한다. 봉투 쪽 접점으로 셀 전체만 이동한다.
        IEnumerator HandoffRigidV42()
        {
            Phase=DeliveryPresentationPhase.Offering;SetNpcV3(0);envelope.gameObject.SetActive(true);SharedSupportSeconds=0;
            Vector2 target=InComposition(npcGrip.position);float[] times={0,.22f,.47f,.80f};
            var points=new[]{new Vector2(target.x,-280),new Vector2(target.x,-185),new Vector2(target.x,-100),target};
            Vector2 anchor=points[0],release=target;bool transferred=false,retracting=false;
            yield return Timeline(1.90f,t=>{
                if(!transferred){SetNpcV3(t<.22f?0:t<.47f?1:t<.73f?2:3);anchor=t<.80f?Curve(t,times,points):target;envelope.rectTransform.anchoredPosition=anchor;}
                if(t>=.96f&&!transferred){TransferV3();transferred=true;}
                if(transferred&&t<1.12f)SharedSupportSeconds=t-.96f;
                int pose=t<.15f?0:t<.36f?1:t<.65f?2:t<1.12f?3:t<1.25f?4:t<1.52f?5:t<1.74f?6:7;
                if(transferred&&t>=1.12f&&!retracting)anchor=target+Vector2.down*(34*Mathf.SmoothStep(0,1,(t-1.12f)/.26f));
                if(t>=1.38f){if(!retracting){release=anchor;retracting=true;}Phase=DeliveryPresentationPhase.Retracting;anchor=Vector2.Lerp(release,release+Vector2.down*470,Mathf.SmoothStep(0,1,(t-1.38f)/.52f));}
                PoseHandV4(motionPack.handoff,pose,motionPack.handoffScale,motionPack.handGripPixels[pose],anchor);
            });
            hands.gameObject.SetActive(false);
        }
    }
}
