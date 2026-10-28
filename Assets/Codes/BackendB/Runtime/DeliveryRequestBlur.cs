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
            requestCamera.targetTexture = source; Canvas.ForceUpdateCanvases(); requestCamera.Render();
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
