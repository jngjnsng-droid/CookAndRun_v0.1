using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>공통 표시 담당의 장면별 v4 조정값. 주문/재화/시간을 보관하지 않는다. 다른 집은 별도 에셋과 기준점을 연결한다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Delivery First Person Motion Pack")]
    public sealed class DeliveryFirstPersonMotionPack : ScriptableObject
    {
        public TextAsset manifest;
        public string manifestSha256;
        public Sprite[] knock,handoff,place,idle,calmClose,angryClose,bagViews,calmGrip,angryGrip;
        public Rect[] knockOpaque,handoffOpaque,placeOpaque,idleOpaque,calmOpaque,angryOpaque,bagOpaque;
        public Vector2[] idleHeads,calmHeads,angryHeads;
        public Vector2[] knockContactPixels,handGripPixels,placeGripPixels,doorHandlePixels;
        public Material pixelMaterial;
        public bool continuousV41;
        // 표시 담당: 원본 셀을 균일 배율/이동만으로 재생한다. 관절/소매를 따로 늘이지 않는다.
        public bool preservePosePixels;
        public bool doorOpensOutward;
        public DeliveryCutscenePack cutscenePack;
        [Range(.8f,1)] public float openingWidth=.90f;
        public float doorOpenAngle=82,doorPerspective=1100;
        public DeliveryArmRegistration[] knockRegistration,handoffLeftRegistration,handoffRightRegistration;
        // 표시 연결: 각 닫기 시트의 4~7번 원본 셀 좌하 기준 손 접점. NPC별 프로필에서 조정한다.
        public Vector2[] calmInsideGrip={new Vector2(65,224),new Vector2(100,218),new Vector2(118,214),new Vector2(118,214)};
        public Vector2[] angryInsideGrip={new Vector2(64,224),new Vector2(68,218),new Vector2(69,214),new Vector2(67,214)};
        public Vector2 closeShoulderOffset=new Vector2(55,72);
        public float insideGripLimit=-20,insideEdgeInset=4;
        public Vector2 porchPosition=new Vector2(-10,30);
        public float porchPixelScale=.7f,doorPixelScale=1.75f,npcPixelScale=1.95f,supplementNpcScale=1.276f;
        public Vector2 npcFoot=new Vector2(0,-289),doorHinge=new Vector2(-276.5f,-18),knockTarget=new Vector2(-95,0);
        public float knockScale=1.25f,handoffScale=1.25f,placeScale=1.45f;
        public float[] doorRightPixels={342,340,329,293,270,233,193,148};
        public float focalLength=800,eyeHeight=370,wallDepth=1020,lookDownDegrees=14;
        public Vector2 groundPoint=new Vector2(370,880); // x 및 깊이. 문짝 최대 폭 오른쪽의 안전한 접지점이며 화면 좌표가 아니다.
        public Vector3 heldBagPosition=new Vector3(50,-160,560);
        public Vector2 worldBagOffset=new Vector2(.75f,.08f); // 현관 x/플레이어의 실제 발바닥 y 기준 월드 표시 보정(월드 단위).
        public float bagPixelWorldScale=.35f;
        public float[] knockSeconds={.14f,.15f,.15f,.09f,.12f,.09f,.15f,.18f};
        public float[] placeSeconds={.18f,.28f,.35f,.24f,.15f,.20f,.26f,.20f};
        public float[] closeSeconds={.18f,.22f,.18f,.22f,.16f,.24f,.24f,.18f};
        /// <summary>표시/검증용: 같은 시선으로 장면 좌표를 투영한다. 인자는 가상 카메라 기준 픽셀 단위 xyz, pitch는 도 단위. 게임 월드나 시간을 변경하지 않는다.</summary>
        public Vector2 Project(Vector3 point,float pitch,out float scale)
        {
            float angle=pitch*Mathf.Deg2Rad,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            float depth=Mathf.Max(80,point.z*c-point.y*s);scale=focalLength/depth;
            return new Vector2(point.x,point.y*c+point.z*s)*scale;
        }
        /// <summary>표시/검증용: x/깊이가 고정된 지면을 투영한다. 접지 뒤 같은 좌표를 계속 읽어 카메라 복귀 중 미끄러짐을 방지한다.</summary>
        public Vector2 ProjectGround(Vector2 point,float pitch,out float scale)=>Project(new Vector3(point.x,-eyeHeight,point.y),pitch,out scale);
    }
}
