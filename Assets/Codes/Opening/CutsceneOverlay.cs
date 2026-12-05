using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Opening
{
    internal static class CutsceneOverlay
    {
        internal static Image CreateImage(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>();image.rectTransform.anchorMin=Vector2.zero;
            image.rectTransform.anchorMax=Vector2.one;image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;
            return image;
        }
    }
}
