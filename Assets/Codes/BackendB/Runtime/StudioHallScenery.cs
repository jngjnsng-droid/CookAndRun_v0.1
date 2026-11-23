using System.Collections.Generic;
using UnityEngine;

namespace CookAndRun.Delivery
{
    // 문·쇼윈도의 원래 픽셀 비율을 유지하면서 조명, 벽 패널, 카펫 타일로 사이 복도를 연장한다.
    [ExecuteAlways, RequireComponent(typeof(SpriteRenderer))]
    public sealed class StudioHallScenery : MonoBehaviour
    {
        readonly List<Sprite> pieces = new List<Sprite>();
        readonly Dictionary<RectInt, Sprite> tiles = new Dictionary<RectInt, Sprite>();
        GameObject scenery;
        SpriteRenderer source;
        static readonly int[] Cuts = { 73, 744, 1412, 2104 };
        static readonly int[] Extensions = { 496, 720, 804, 152 };
        const int OriginalWidth = 2172, Height = 724, TotalWidth = 4344;

        void OnEnable()
        {
            source = GetComponent<SpriteRenderer>();
            if (source.sprite == null) return;
            scenery = new GameObject("복도 원화 배치") { hideFlags = HideFlags.DontSave };
            scenery.transform.SetParent(transform,false);
            // 부모 바운드는 이동·카메라가 읽는 두 배 길이. 자식 원화는 가로세로 같은 배율이다.
            scenery.transform.localScale = new Vector3(.5f,1,1);
            source.forceRenderingOff = true;
            int cursor=0, start=0;
            for (int i=0;i<Cuts.Length;i++)
            {
                int span=Cuts[i]-start;
                Place(start,0,span,Height,cursor,0);
                cursor+=span;
                int width=Extensions[i];
                Strip(110,0,520,283,cursor,width);
                Strip(85,162,480,118,cursor,width,283);
                Strip(85,195,480,85,cursor,width,401);
                Strip(14,486,56,64,cursor,width);
                Strip(200,550,520,174,cursor,width);
                cursor+=width; start=Cuts[i];
            }
            Place(start,0,OriginalWidth-start,Height,cursor,0);
        }

        void Strip(int x,int y,int tileWidth,int height,int left,int width,int destinationY=-1)
        {
            for (int filled=0;filled<width;filled+=tileWidth)
                Place(x,y,Mathf.Min(tileWidth,width-filled),height,left+filled,destinationY<0?y:destinationY);
        }

        void Place(int x,int y,int w,int h,int left,int top)
        {
            var region=new RectInt(x,y,w,h);
            if (!tiles.TryGetValue(region,out var sprite))
            {
                var original=source.sprite;
                var bounds=original.rect;
                var rect=new Rect(bounds.x+x*bounds.width/OriginalWidth,bounds.y+(Height-y-h)*bounds.height/Height,
                    w*bounds.width/OriginalWidth,h*bounds.height/Height);
                sprite=Sprite.Create(original.texture,rect,Vector2.one*.5f,original.pixelsPerUnit,0,SpriteMeshType.FullRect);
                sprite.hideFlags=HideFlags.DontSave;
                tiles.Add(region,sprite); pieces.Add(sprite);
            }
            var tile=new GameObject("복도 타일",typeof(SpriteRenderer)) { hideFlags=HideFlags.DontSave };
            tile.transform.SetParent(scenery.transform,false);
            var unit=source.sprite.bounds.size;
            tile.transform.localPosition=new Vector3((left+w*.5f-TotalWidth*.5f)*unit.x/OriginalWidth,
                (Height*.5f-top-h*.5f)*unit.y/Height,0);
            var renderer=tile.GetComponent<SpriteRenderer>();
            renderer.sprite=sprite; renderer.sharedMaterial=source.sharedMaterial;
            renderer.sortingLayerID=source.sortingLayerID;renderer.sortingOrder=source.sortingOrder;
        }

        void OnDisable()
        {
            if(source!=null) source.forceRenderingOff=false;
            if(scenery!=null) { scenery.SetActive(false); Release(scenery); }
            foreach(var sprite in pieces) Release(sprite);
            tiles.Clear(); pieces.Clear();
        }
        static void Release(Object value)
        {
            if(Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
