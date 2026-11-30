using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>기존 영수증 프리팹과 편집 도구에 저장된 가림 이미지·카메라 참조.</summary>
    public sealed class DeliveryRequestBlur : MonoBehaviour
    {
        public Camera requestCamera;
        public Text sourceText;
        public RawImage output;
        public Material blurMaterial;
    }
}
