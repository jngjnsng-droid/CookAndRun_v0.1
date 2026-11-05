using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Presentation
{
    /// <summary>현재 카메라와 Overlay UI를 함께 캡처한다. 임시 렌더 연결은 finally에서 원래 값으로 복구한다.</summary>
    internal static class PauseBackgroundCapture
    {
        internal static Texture2D Capture()
        {
            var camera=Camera.main;
            if(camera==null || !camera.isActiveAndEnabled) camera=Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)
                .Where(c=>c.isActiveAndEnabled&&c.targetTexture==null).OrderBy(c=>c.depth).LastOrDefault();
            if(camera==null)return null;
            int width=Mathf.Max(16,Screen.width),height=Mathf.Max(16,Screen.height);
            var target=RenderTexture.GetTemporary(width,height,24);
            var previousTarget=camera.targetTexture;var previousActive=RenderTexture.active;
            var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
            var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
            var scalers=canvases.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();var enabled=scalers.Select(s=>s!=null&&s.enabled).ToArray();
            var scales=canvases.Select(c=>c.scaleFactor).ToArray();
            var capture=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;
                for(int i=0;i<canvases.Length;i++)
                {
                    if(scalers[i]!=null)scalers[i].enabled=false;
                    canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=1;
                    canvases[i].scaleFactor=scales[i];
                }
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                capture.ReadPixels(new Rect(0,0,width,height),0,0);capture.Apply();return capture;
            }
            catch{Object.Destroy(capture);throw;}
            finally
            {
                for(int i=0;i<canvases.Length;i++)
                {
                    if(canvases[i]==null)continue;
                    canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];canvases[i].scaleFactor=scales[i];
                    if(scalers[i]!=null)scalers[i].enabled=enabled[i];
                }
                camera.targetTexture=previousTarget;RenderTexture.active=previousActive;RenderTexture.ReleaseTemporary(target);
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
