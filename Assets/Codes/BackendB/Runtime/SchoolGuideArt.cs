using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>학교 안내/응대 표시 담당이 재사용하는 원화 참조. 주문·시간·판정 데이터는 담지 않는다.</summary>
    public sealed class SchoolGuideArt : ScriptableObject
    {
        public Stage1DeliveryArt classroom;
        public Sprite teacher,door,cash;
        [Tooltip("튜토리얼/Stage1 원본 버튼과 키캡을 재사용하는 표시 참조")]
        public Sprite keyF,knock,leave;
        Sprite keyC;
        static SchoolGuideArt cached;
        /// <summary>표시 담당: 기존 포장 안내의 C 키캡 영역만 재사용한다. 반환 Sprite는 이 에셋 소유이며 호출자가 해제하지 않는다.</summary>
        public Sprite KeyC {
            get {
                if(keyC!=null)return keyC;
                var texture=Resources.Load<Texture2D>("Packing/OpenPrompt");
                if(texture==null)return null;
                float sx=texture.width/2173f,sy=texture.height/724f;
                keyC=Sprite.Create(texture,new Rect(219*sx,(724-516)*sy,366*sx,334*sy),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
                keyC.name="SharedPackingKeyC";keyC.hideFlags=HideFlags.HideAndDontSave;return keyC;
            }
        }
        void OnDisable(){if(keyC!=null){if(Application.isPlaying)Destroy(keyC);else DestroyImmediate(keyC);keyC=null;}}
        public static SchoolGuideArt Load()=>cached!=null?cached:cached=Resources.Load<SchoolGuideArt>("SchoolGuideArt");
    }
}
