using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>실제 Delivery_Animation_Assets_v3의 표시 전용 연결. 이름뿐인 이전 V3 보완본과 구분하며 주문/소비/정산을 보관하지 않는다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Delivery Animation Asset Pack")]
    public sealed class DeliveryAnimationAssetPack : ScriptableObject
    {
        public string manifestVersion,manifestSha256;
        public TextAsset manifest;
        public Sprite porch,envelope,bellFallback;
        public Sprite[] doors,knock,handoff,npc;
        public string[] doorNames,knockNames,handoffNames,npcNames;
        public Rect openingPixels=new Rect(473,13,704,862);
        public Vector2 hingePixels=new Vector2(455,444),bellPixels=new Vector2(1407,467);
        public Rect envelopeOpaquePixels=new Rect(273,140,818,811);
        public Rect npcBagPixels=new Rect(140,98,66,66);
        public Vector2[] npcHeadPixels;
        public Rect[] npcOpaquePixels;
        public Vector2[] handoffGripPixels={new Vector2(192,136),new Vector2(192,186),new Vector2(192,216),new Vector2(192,236),new Vector2(192,276),new Vector2(192,276),new Vector2(192,230),new Vector2(192,166)};
        public float[] knockSeconds={.12f,.12f,.14f,.08f,.10f,.08f,.14f,.14f};
        public Vector2 porchPosition=new Vector2(-40,0);
        public float porchPixelScale=1600f/1672,doorPixelScale=2.4f,npcPixelScale=2.3f,handPixelScale=1.15f;
        /// <summary>프론트/검증 읽기 전용: 번호는 동봉 manifest의 상태 의미다. 봉투가 몸에 가려진 뒷모습에서도 소유는 유지한다.</summary>
        public bool HasPaintedBag(int frame)=>frame>=4 && frame<=10;
        /// <summary>프론트/검증 읽기 전용: 원본 배경 픽셀을 1280×720 현관 좌표로 옮긴다. 모든 축에 동일 배율을 사용한다.</summary>
        public Vector2 PorchPoint(Vector2 pixels)=>porchPosition+(pixels-porch.rect.size*.5f)*porchPixelScale;
    }
}
