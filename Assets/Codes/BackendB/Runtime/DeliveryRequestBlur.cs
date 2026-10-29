using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>요청사항 본문만 전용 오프스크린 Canvas로 렌더하여 가우시안 블러.
    /// 카메라/UI는 씬에 저장하고 RenderTexture 자원만 실행 시 할당한다.</summary>
    public sealed class DeliveryRequestBlur : MonoBehaviour
    {
        public Camera requestCamera;
        public Text sourceText;
        public RawImage output;
        public Material blurMaterial;
        RenderTexture source, intermediate, blurred;
        bool dirty;
        public void SetText(string value, Font font)
        {
            sourceText.text = value; sourceText.font = font; dirty = true;
        }
        public void RenderBlur()
        {
            if (!dirty || requestCamera == null || blurMaterial == null) return;
            if (source == null)
            {
                source = new RenderTexture(512, 128, 16); intermediate = new RenderTexture(512, 128, 0); blurred = new RenderTexture(512, 128, 0);
                source.filterMode = intermediate.filterMode = blurred.filterMode = FilterMode.Bilinear;
            }
            // 공통 프리팹의 메인 Canvas 아래에서는 중첩 Canvas가 Overlay 설정/0 배율을 상속한다.
            // 저장된 카메라/원문 Canvas만 렌더하는 동안 독립시키고 즉시 원래 계층으로 복원한다.
            // UI 오브젝트를 새로 만들지 않으며 메인 화면에는 원문을 그리지 않는다.
            var cameraTransform = requestCamera.transform;
            var parent = cameraTransform.parent;
            var position = cameraTransform.localPosition; var rotation = cameraTransform.localRotation; var scale = cameraTransform.localScale;
            try {
                cameraTransform.SetParent(null, true);
                requestCamera.targetTexture = source;
                var canvas = sourceText.canvas;
                canvas.scaleFactor = 1;
                Canvas.ForceUpdateCanvases(); requestCamera.Render();
            } finally {
                requestCamera.targetTexture = null;
                cameraTransform.SetParent(parent, false);
                cameraTransform.localPosition = position; cameraTransform.localRotation = rotation; cameraTransform.localScale = scale;
            }
            for (int i = 0; i < 3; i++)
            {
                blurMaterial.SetVector("_Direction", new Vector4(1, 0, 0, 0)); Graphics.Blit(i == 0 ? source : blurred, intermediate, blurMaterial);
                blurMaterial.SetVector("_Direction", new Vector4(0, 1, 0, 0)); Graphics.Blit(intermediate, blurred, blurMaterial);
            }
            requestCamera.targetTexture = null; output.texture = blurred; dirty = false;
        }
        void LateUpdate() { if (output.gameObject.activeInHierarchy) RenderBlur(); }
        void OnDestroy()
        {
            if (requestCamera != null) requestCamera.targetTexture = null;
            foreach (var texture in new[] { source, intermediate, blurred }) if (texture != null) { texture.Release(); Destroy(texture); }
        }
    }
}
