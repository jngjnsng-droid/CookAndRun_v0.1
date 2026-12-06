using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>3번 현관 주문창의 배달 조건만 읽을 수 없도록 렌더한다. 주문/판정은 변경하지 않는다.</summary>
    public sealed class DeliveryConditionBlur : MonoBehaviour
    {
        RenderTexture texture;
        /// <summary>주문창 담당이 조건 아이콘/문구 배치 후 한 번 호출한다. 원본은 숨기고 동일 영역의 블러만 표시한다. 창 폐기 때 GPU 자원을 해제한다.</summary>
        public static void Apply(RectTransform source)
        {
            var host=new GameObject("DeliveryConditionsBlur",typeof(RectTransform),typeof(RawImage),typeof(DeliveryConditionBlur));
            var rect=(RectTransform)host.transform;rect.SetParent(source.parent,false);
            rect.anchorMin=source.anchorMin;rect.anchorMax=source.anchorMax;rect.pivot=source.pivot;
            rect.anchoredPosition=source.anchoredPosition;rect.sizeDelta=source.sizeDelta;
            var owner=host.GetComponent<DeliveryConditionBlur>();
            var cameraObject=new GameObject("Condition snapshot camera",typeof(Camera));
            var canvasObject=new GameObject("Condition snapshot canvas",typeof(RectTransform),typeof(Canvas));
            RenderTexture raw=null,temp=null;Material material=null;
            try {
                var camera=cameraObject.GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;
                camera.transform.position=new Vector3(10000,10000,-10);camera.orthographicSize=source.rect.height*.5f;
                camera.nearClipPlane=.1f;camera.farClipPlane=20;camera.cullingMask=1<<31;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(1,.98f,.90f);
                var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                var root=(RectTransform)canvas.transform;root.sizeDelta=source.rect.size;root.position=new Vector3(10000,10000,0);
                var clone=Instantiate(source,root,false);clone.anchorMin=clone.anchorMax=clone.pivot=Vector2.one*.5f;clone.anchoredPosition=Vector2.zero;
                foreach(var child in canvasObject.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
                int w=Mathf.CeilToInt(source.rect.width),h=Mathf.CeilToInt(source.rect.height);
                raw=new RenderTexture(w,h,16);temp=new RenderTexture(w,h,0);owner.texture=new RenderTexture(w,h,0);
                owner.texture.filterMode=FilterMode.Bilinear;camera.targetTexture=raw;
                Canvas.ForceUpdateCanvases();camera.Render();camera.targetTexture=null;
                material=new Material(Shader.Find("Hidden/CookAndRun/RequestGaussianBlur"));
                for(int i=0;i<3;i++) {
                    material.SetVector("_Direction",new Vector4(1,0,0,0));Graphics.Blit(i==0?raw:owner.texture,temp,material);
                    material.SetVector("_Direction",new Vector4(0,1,0,0));Graphics.Blit(temp,owner.texture,material);
                }
                host.GetComponent<RawImage>().texture=owner.texture;
                host.GetComponent<RawImage>().raycastTarget=false;
                source.gameObject.SetActive(false);
            } finally {
                cameraObject.SetActive(false);canvasObject.SetActive(false);
                Destroy(cameraObject);Destroy(canvasObject);if(material!=null)Destroy(material);
                foreach(var rt in new[]{raw,temp})if(rt!=null){rt.Release();Destroy(rt);}
            }
        }
        void OnDestroy(){if(texture!=null){texture.Release();Destroy(texture);}}
    }
}
