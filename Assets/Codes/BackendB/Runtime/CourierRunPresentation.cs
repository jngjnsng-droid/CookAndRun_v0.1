using CookAndRun.Progression;
using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>1~4번 달리기는 결승과 같은 표시 크기·발 기준·프레임 선택을 사용하고 원래 의상 텍스처만 입힌다.</summary>
    [DefaultExecutionOrder(23000)]
    public sealed class CourierRunPresentation : MonoBehaviour
    {
        Animator animator;SpriteRenderer source, original, visual;
        Sprite[] frames;Texture2D clothing;
        float distance,height,feet,logicalSpeed;bool captured,showing,originalHidden;
        /// <summary>PlayerMovement가 매 입력 갱신 뒤 전달하는 배율 적용 전 이동 속도(유닛/초). 0 미만은 0으로 처리하며 반환값은 없다. 표시 박자만 바꾸고 물리는 변경하지 않는다.</summary>
        public void SetMovementSpeed(float unitsPerSecond){logicalSpeed=Mathf.Max(0,unitsPerSecond);}
        /// <summary>프론트/검증 담당 읽기: 현재 원래 의상을 공통 결승 달리기로 표시하는지 여부. 상태를 변경하지 않는다.</summary>
        public bool IsUsingRunFrames => showing && visual!=null && visual.enabled;
        /// <summary>프론트/검증 담당 읽기: 공통 달리기 표시자. 최초 달리기 전에는 null이며 Sprite/위치 확인용으로만 사용한다.</summary>
        public SpriteRenderer RunRenderer => visual;
        static readonly int Speed=Animator.StringToHash("SpeedY");
        void Awake(){animator=GetComponent<Animator>();source=GetComponent<SpriteRenderer>();}
        void LateUpdate()
        {
            var flow=GameplayLoadingBridge.BusinessFlow;
            bool final=flow!=null && flow.Session.ChapterNumber==5;
            var presentation=GetComponent<DeliveryCharacterPresentation>();
            original=presentation!=null && presentation.display!=null?presentation.display:source;
            if(original==null || original.sprite==null || animator==null)return;
            if(!captured && !final)
            {
                bool calibrated=presentation!=null && presentation.calibratedFrames?.Length>0 &&
                    presentation.calibratedScales?.Length>0 && presentation.calibratedFeet?.Length>0;
                var sprite=calibrated?presentation.calibratedFrames[0]:original.sprite;
                var opaque=CourierRunFrames.VisibleBounds(sprite);
                float scale=calibrated?presentation.calibratedScales[0]:Mathf.Abs(original.transform.lossyScale.y);
                height=opaque.height/sprite.pixelsPerUnit*scale;
                feet=calibrated?presentation.calibratedFeet[0]+(opaque.yMin-sprite.rect.y-sprite.pivot.y)/sprite.pixelsPerUnit*scale:
                    original.transform.TransformPoint(new Vector3(0,(opaque.yMin-sprite.rect.y-sprite.pivot.y)/sprite.pixelsPerUnit,0)).y-transform.position.y;
                captured=height>0;
            }
            bool active=flow!=null && CourierRunFrames.CanAdvance(flow.Session,flow.IsSwitchingScene,flow.IsSystemMenuOpen,flow.IsClockSuspended);
            bool moving=source.enabled && animator.GetBool("isWalking");
            bool requestedRun=moving && animator.GetFloat(Speed)>.75f;
            if(!final && captured)distance=CourierRunFrames.AdvanceDistance(distance,logicalSpeed,Time.deltaTime,moving,active);
            // 결승처럼 걷기→달리기에도 보폭 위상을 이어 쓰며, 정지 메뉴에서는 마지막 달리기 컷을 유지한다.
            bool running=!final && captured && source.enabled && (requestedRun || (!active && showing));
            if(requestedRun && !final && (frames==null || clothing!=source.sprite.texture))Prepare(source.sprite.texture);
            if(!running || frames==null)
            {
                if(showing){original.forceRenderingOff=originalHidden;showing=false;}
                if(visual!=null)visual.enabled=false;
                return;
            }
            if(!showing){originalHidden=original.forceRenderingOff;showing=true;}
            original.forceRenderingOff=true;
            visual.sprite=frames[CourierRunFrames.Frame(distance)];
            visual.transform.position=new Vector3(transform.position.x,transform.position.y+feet,source.transform.position.z);
            var parent=visual.transform.parent.lossyScale;
            visual.transform.localScale=new Vector3(height/Mathf.Abs(parent.x),height/Mathf.Abs(parent.y),1);
            visual.flipX=source.flipX;visual.color=source.color;visual.enabled=true;
            visual.sharedMaterial=source.sharedMaterial;visual.sortingLayerID=source.sortingLayerID;visual.sortingOrder=source.sortingOrder;
            // 도둑 추격의 가방 제거 셰이더도 실제 표시 중인 공통 달리기 컷을 읽는다.
            if(visual.sharedMaterial!=null && visual.sharedMaterial.HasProperty("_FrameRect"))
            {
                var rect=visual.sprite.textureRect;var texture=visual.sprite.texture;
                visual.sharedMaterial.SetVector("_FrameRect",new Vector4(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height));
            }
        }
        void Prepare(Texture2D texture)
        {
            Release();clothing=texture;
            var geometry=Resources.Load<Texture2D>("Stage5/ProtagonistRunV3");
            frames=CourierRunFrames.Build(geometry,texture,1,0,"Courier");
            if(frames==null)return;
            if(visual==null)
            {
                var go=new GameObject("Courier Run Visual",typeof(SpriteRenderer));go.transform.SetParent(transform,false);
                visual=go.GetComponent<SpriteRenderer>();
            }
        }
        void Release(){if(frames!=null)foreach(var frame in frames)if(frame!=null)Destroy(frame);frames=null;}
        void OnDisable(){if(showing && original!=null)original.forceRenderingOff=originalHidden;showing=false;if(visual!=null)visual.enabled=false;}
        void OnDestroy(){Release();if(visual!=null)Destroy(visual.gameObject);}
    }
}
