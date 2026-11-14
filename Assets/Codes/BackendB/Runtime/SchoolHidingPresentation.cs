using System.Collections;
using UnityEngine;

namespace CookAndRun.Delivery
{
    // 기존 복도 원화의 가운데 문짝을 재사용하는 표시 전용 연출. 플레이어/감지 좌표는 변경하지 않는다.
    internal sealed class SchoolHidingPresentation : MonoBehaviour
    {
        SpriteRenderer leaf,inside,actor;Sprite doorSprite,shadeSprite;Vector3 leafScale;
        public IEnumerator Enter(SpriteRenderer player,Transform door)
        {
            Close();
            var map=FindFirstObjectByType<Stage1CameraFollow>().map;
            var source=map.sprite;var r=source.rect;
            // school_corridor_wide 원화: 문틀 안 문짝(창문 포함). UV는 확대 복도 Mesh와 같은 원본을 가리킨다.
            var crop=new Rect(r.x+r.width*.4735f,r.y+r.height*.214f,r.width*.053f,r.height*.519f);
            doorSprite=Sprite.Create(source.texture,crop,new Vector2(0,0),100);
            shadeSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.zero,1);
            float width=28*.053f,height=map.bounds.size.y*.519f;
            var origin=new Vector3(door.position.x-width*.5f,map.bounds.min.y+map.bounds.size.y*.214f,0);
            inside=Renderer("Doorway shadow",shadeSprite,player.sortingOrder+1);inside.transform.position=origin;
            inside.transform.localScale=new Vector3(width,height,1);inside.color=new Color(.16f,.12f,.09f);
            actor=Renderer("Entering player",player.sprite,player.sortingOrder+2);actor.flipX=player.flipX;
            actor.transform.position=player.transform.position;actor.transform.localScale=player.transform.lossyScale;
            leaf=Renderer("Moving classroom door",doorSprite,player.sortingOrder+3);leaf.transform.position=origin;
            leafScale=new Vector3(width/doorSprite.bounds.size.x,height/doorSprite.bounds.size.y,1);leaf.transform.localScale=leafScale;
            var start=actor.transform.position;var scale=actor.transform.localScale;player.enabled=false;
            float age=0;
            while(age<.48f) {
                age+=CookAndRun.Feedback.GameFeedback.Delta;float t=Mathf.Clamp01(age/.48f);
                float opening=t<.4f?Mathf.Lerp(1,.18f,t/.4f):Mathf.Lerp(.18f,.94f,(t-.4f)/.6f);
                leaf.transform.localScale=new Vector3(leafScale.x*opening,leafScale.y,1);
                actor.transform.position=Vector3.Lerp(start,new Vector3(door.position.x+.15f,start.y+.22f,start.z),Mathf.SmoothStep(0,1,t));
                actor.transform.localScale=scale*Mathf.Lerp(1,.85f,t);
                actor.color=Color.Lerp(Color.white,new Color(.38f,.32f,.23f),t);
                yield return null;
            }
            actor.enabled=false;
        }
        SpriteRenderer Renderer(string name,Sprite sprite,int order) {
            var renderer=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform,false);renderer.sprite=sprite;renderer.sortingOrder=order;return renderer;
        }
        public void Close() {
            foreach(var renderer in new[]{leaf,inside,actor})if(renderer!=null)Destroy(renderer.gameObject);
            if(doorSprite!=null)Destroy(doorSprite);if(shadeSprite!=null)Destroy(shadeSprite);
            leaf=inside=actor=null;
        }
        void OnDestroy(){Close();}
    }
}
