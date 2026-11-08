using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        public Image cutsceneBell;
        public Vector2 cutsceneHingeBottom;
        public float cutsceneHingeSpan;
        Vector2 cutsceneHandGrip,cutsceneHandTarget;
        public int CutsceneDoorPose {get;private set;}
        public int BellPressTick {get;private set;}=-1;
        public int BellSoundTick {get;private set;}=-1;
        public int BellSoundCount {get;private set;}
        void ResetCutsceneBell(){if(cutsceneBell!=null)cutsceneBell.sprite=motionPack.cutscenePack.bellStates[0];}
        void LayoutCutsceneHands()
        {
            var area=((RectTransform)overlay.transform).rect;float fit=Mathf.Min(area.width/1280,area.height/720),s=composition.localScale.x;
            var r=hands.rectTransform;r.anchorMin=r.anchorMax=Vector2.one*.5f;r.pivot=hands.sprite.pivot/hands.sprite.rect.size;r.sizeDelta=hands.sprite.rect.size*(v4HandScale*fit);r.localScale=Vector3.one;r.localRotation=Quaternion.identity;
            r.anchoredPosition=cutsceneHandTarget*s-(cutsceneHandGrip-hands.sprite.pivot)*(v4HandScale*fit)+composition.anchoredPosition;
        }
        void SetCutsceneDoor(int index)
        {
            OpeningSound(index>0);var pack=motionPack.cutscenePack;index=Mathf.Clamp(index,0,4);CutsceneDoorPose=index;doorFrame=Mathf.RoundToInt(index*7/4f);DoorIsClosed=index==0;
            doorProjection.enabled=false;doorProjection.SetAngle(index*motionPack.doorOpenAngle/4);
            var sprite=pack.doorSequence[index];float scale=cutsceneHingeSpan/Vector2.Distance(pack.doorHingeTop[index],pack.doorHingeBottom[index]);door.sprite=sprite;
            var r=door.rectTransform;r.anchorMin=r.anchorMax=Vector2.one*.5f;r.pivot=pack.doorHingeBottom[index]/sprite.rect.size;r.sizeDelta=sprite.rect.size*scale;r.anchoredPosition=cutsceneHingeBottom;r.localScale=Vector3.one;r.localRotation=Quaternion.identity;
        }
        IEnumerator DoorCutscene(bool opening)
        {
            for(int i=0;i<5;i++){SetCutsceneDoor(opening?i:4-i);yield return Timeline(i==4?.15f:.12f,t=>{});}
        }
        IEnumerator BellCutscene()
        {
            var pack=motionPack.cutscenePack;BellPressTick=BellSoundTick=-1;BellSoundCount=0;
            Vector2 target=roomRoot.InverseTransformPoint(cutsceneBell.rectTransform.TransformPoint((pack.buttonPixel-cutsceneBell.sprite.pivot)*pack.bellPixelScale));
            // 벨은 roomRoot, 손은 고정 화면 레이어이므로 같은 composition 좌표로 연결한다.
            target+=roomRoot.anchoredPosition;
            for(int pose=0;pose<4;pose++){
                int frame=pose;Vector2 from=pose==0?target+new Vector2(120,-440):cutsceneHandTarget,to=pose==0?target+new Vector2(35,-65):pose==1?target+new Vector2(7,-7):pose==2?target:target+new Vector2(100,-470);
                if(pose==3)ResetCutsceneBell();
                yield return Timeline(pose==0?.20f:pose==1?.20f:pose==2?.16f:.28f,t=>{
                    float duration=frame<2?.20f:frame==2?.16f:.28f;
                    Vector2 point=Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,t/duration));
                    if(frame==2)point=target;
                    PoseHandV4(pack.bellHands,frame,pack.bellHandScale,pack.bellFingertips[frame],point);
                    if(frame==2&&BellPressTick<0){cutsceneBell.sprite=pack.bellStates[1];BellPressTick=BellSoundTick=Time.frameCount;BellSoundCount++;Sound(bellSound, CookAndRun.Audio.SoundCue.Bell);}
                });
            }
            hands.gameObject.SetActive(false);yield return Timeline(.12f,t=>{});npc.gameObject.SetActive(true);SetSupplementNpc(DeliveryNpcPoseSet.Idle,0);yield return DoorCutscene(true);Phase=DeliveryPresentationPhase.Choosing;
        }
        IEnumerator CloseCutsceneDoor()
        {
            if(DoorIsClosed)yield break;handleGrip.gameObject.SetActive(false);npcDoorReach.enabled=false;Phase=DeliveryPresentationPhase.Turning;
            var set=v4Failed?DeliveryNpcPoseSet.AngryClose:DeliveryNpcPoseSet.CalmClose;
            for(int pose=0;pose<=4;pose++){SetSupplementNpc(set,pose);if(pose==4)DoorHandleContacted=true;yield return Timeline(motionPack.closeSeconds[pose],t=>{});}
            Phase=DeliveryPresentationPhase.ClosingDoor;
            for(int i=4;i>=0;i--){SetSupplementNpc(set,i==4?4:i==3?5:i==2?6:7);SetCutsceneDoor(i);if(i==0){ExitFullyOccluded=true;npc.gameObject.SetActive(false);}yield return Timeline(.14f,t=>{});}
            envelope.gameObject.SetActive(false);SetCutsceneDoor(0);
        }
    }
}
