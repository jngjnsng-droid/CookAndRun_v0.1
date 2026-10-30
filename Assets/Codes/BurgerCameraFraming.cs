using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>Kitchen과 같은 기본 시야를 사용하고 좁은 화면에서는 배경 전체를 보존한다. 여백은 검정으로 표시한다.</summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class BurgerCameraFraming : MonoBehaviour
    {
        [SerializeField] private float referenceOrthographicSize = 5.1f;
        [SerializeField] private float referenceAspect = 16f / 9f;
        private Camera sceneCamera;

        private void OnEnable() { sceneCamera = GetComponent<Camera>(); Refresh(); }
        private void LateUpdate() { Refresh(); }
        private void Refresh()
        {
            if (sceneCamera == null) return;
            sceneCamera.orthographic = true;
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = Color.black;
            sceneCamera.orthographicSize = referenceOrthographicSize *
                Mathf.Max(1, referenceAspect / Mathf.Max(0.001f, sceneCamera.aspect));
        }
    }
}
