using UnityEngine;
using UnityEngine.Rendering;

namespace CookAndRun.Stage5
{
    // 카메라 렌더 직전에 현재 출력 비율을 반영한다. 화면 캡처/창 크기 변경에도 같은 월드 크기를 유지한다.
    public sealed class Stage5CameraView : MonoBehaviour
    {
        internal Stage5KitchenPresentation presentation;
        void OnPreCull() { if (presentation != null) presentation.RefreshForRender(); }
        void OnEnable() { RenderPipelineManager.beginCameraRendering += BeforeRender; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= BeforeRender; }
        void BeforeRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera.gameObject == gameObject && presentation != null) presentation.RefreshForRender();
        }
    }
}
