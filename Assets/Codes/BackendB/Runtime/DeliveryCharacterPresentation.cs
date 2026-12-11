using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>배달 전용 시각 표시. 기존 Player/Animator/Collider와 입력은 원래 오브젝트에 유지한다.</summary>
    [ExecuteAlways, DefaultExecutionOrder(21000)]
    public sealed class DeliveryCharacterPresentation : MonoBehaviour
    {
        [Tooltip("기존 이동·애니메이션·고객 반응이 제어하는 원본 Renderer. 기능 연결을 옮기지 않습니다.")]
        public SpriteRenderer source;
        [Tooltip("편집 시점에 저장한 자식 Renderer. UI나 캐릭터를 런타임에 생성하지 않습니다.")]
        public SpriteRenderer display;
        [Tooltip("시각 표시의 균일한 월드 배율. 부모의 기존 비등방 물리 배율은 그대로 보존합니다.")]
        public float uniformWorldScale = 1;
        [Tooltip("기존 발 접지점을 유지하는 월드 Y 오프셋(Unity 단위).")]
        public float footOffset;
        // 표시 담당: 편집 시 원화의 알파 영역/PPU와 주방 카메라로 산출한 프레임별 균일 배율/발 보정.
        // Animator는 source만 변경한다. 물리 루트, 이동 속도, 현관 판정 거리는 변경하지 않는다.
        public Sprite[] calibratedFrames;
        public float[] calibratedScales, calibratedFeet;
        bool originalForceRenderingOff;
        void OnEnable() { if(source!=null) originalForceRenderingOff=source.forceRenderingOff; RefreshPresentation(); }
        void LateUpdate() { RefreshPresentation(); }
        /// <summary>표시/검증 담당: Animator 또는 반응 Sprite 변경 뒤 현재 시각 상태를 복사한다. 판정·거리·이동·재화는 변경하지 않는다.</summary>
        public void RefreshPresentation()
        {
            if(source==null || display==null || display==source) return;
            float scale=uniformWorldScale, feet=footOffset;
            if(calibratedFrames!=null && calibratedScales!=null && calibratedFeet!=null)
                for(int i=0;i<calibratedFrames.Length;i++)
                    if(calibratedFrames[i]==source.sprite && i<calibratedScales.Length && i<calibratedFeet.Length)
                    {scale=calibratedScales[i];feet=calibratedFeet[i];break;}
            // 달리기 원화 자체의 자세 변화를 사용한다. 추가 상하 이동을 겹치지 않아
            // 프레임별 발 보정을 유지하고 달리기 시작/정지 때 높이가 튀지 않게 한다.
            var parent=display.transform.parent.lossyScale;
            display.transform.localScale=new Vector3(scale/Mathf.Max(.0001f,Mathf.Abs(parent.x)),scale/Mathf.Max(.0001f,Mathf.Abs(parent.y)),1);
            display.transform.localPosition=new Vector3(0,feet/Mathf.Max(.0001f,Mathf.Abs(parent.y)),0);
            display.sprite=source.sprite;display.flipX=source.flipX;display.flipY=source.flipY;
            display.color=source.color;display.enabled=source.enabled;
            display.sortingLayerID=source.sortingLayerID;display.sortingOrder=source.sortingOrder;
            display.sharedMaterial=source.sharedMaterial;source.forceRenderingOff=true;
        }
        void OnDisable() { if(source!=null) source.forceRenderingOff=originalForceRenderingOff; if(display!=null) display.enabled=false; }
    }
}
