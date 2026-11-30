using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>학교 씬 편집 전용. 기존 원화의 문/게시판 폭을 보존하고 빈 벽 구간의 배치만 늘린다.</summary>
    public static class SchoolCorridorLayout
    {
        const string Root="Assets/Sprites/Stage2/SchoolV1/";
        const float OriginalWidth=28,Width=44,Spacing=7.5f;
        internal const float CameraHalfHeight=5.4f;
        static readonly float[] OriginalCenters={.079f,.29f,.5f,.71f,.92f};
        [MenuItem("CookAndRun/개발 도구/2 학교/기존 학교 복도 확장")]
        public static void ApplyExpandedCorridor()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Stage2_Delivery.unity");
            var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
            var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
            Apply(Object.FindFirstObjectByType<Stage1CameraFollow>().map,c,school);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("SCHOOL_CORRIDOR_EXPANDED");
        }
        // 재생성 도구도 동일한 배치를 적용한다. 원본 PNG/문 크기/다른 스테이지는 수정하지 않는다.
        internal static void Apply(SpriteRenderer map,Stage1DeliveryController c,SchoolDeliveryController school)
        {
            if(map==null || c==null || school==null || c.doors.Length!=5)throw new InvalidOperationException("학교 참조 누락");
            var mesh=BuildMesh(map.sprite);
            var stored=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"SchoolCorridorExpanded.asset");
            if(stored==null){stored=mesh;AssetDatabase.CreateAsset(stored,Root+"SchoolCorridorExpanded.asset");}
            else {EditorUtility.CopySerialized(mesh,stored);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(stored);}
            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"SchoolCorridorExpanded.mat");
            var shader = Shader.Find("CookAndRun/School Corridor Light");
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,Root+"SchoolCorridorExpanded.mat");}
            else material.shader = shader;
            material.mainTexture=map.sprite.texture;material.color=map.color;EditorUtility.SetDirty(material);
            var display=map.transform.Find("Expanded Corridor Artwork");
            if(display==null) {
                display=new GameObject("Expanded Corridor Artwork",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                display.SetParent(map.transform,false);
            }
            display.GetComponent<MeshFilter>().sharedMesh=stored;
            var renderer=display.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.sortingLayerID=map.sortingLayerID;renderer.sortingOrder=map.sortingOrder;
            // 카메라는 기존 SpriteRenderer의 확장된 bounds를 읽고, 실제 표시는 구간별 Mesh가 담당한다.
            map.transform.localScale=new Vector3(Width/map.sprite.bounds.size.x,map.transform.localScale.y,1);
            map.enabled=false;
            GameObject.Find("Floor").GetComponent<BoxCollider2D>().size=new Vector2(Width,.3f);
            foreach(var wall in Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None).Where(w=>w.name=="Boundary"))
                wall.transform.position=new Vector3(Mathf.Sign(wall.transform.position.x)*(Width/2-.3f),wall.transform.position.y,wall.transform.position.z);
            for(int i=0;i<5;i++) {
                float x=(i-2)*Spacing,oldX=c.doors[i].position.x;
                c.doors[i].position=new Vector3(x,c.doors[i].position.y,c.doors[i].position.z);
                var sign=GameObject.Find("ClassroomSign"+(101+i));
                if(sign!=null) {
                    // 루트 WorldSpace Canvas는 위치를 anchoredPosition에 직렬화한다.
                    var rect=sign.GetComponent<RectTransform>();
                    rect.anchoredPosition=new Vector2(x,rect.anchoredPosition.y);EditorUtility.SetDirty(rect);
                }
                var legacy=GameObject.Find((101+i)+"호 표시");
                if(legacy!=null)legacy.transform.position=new Vector3(x,legacy.transform.position.y,legacy.transform.position.z);
                c.doorBags[i].transform.position+=Vector3.right*(x-oldX);
            }
            // 첫 교실과 시작점의 거리는 보존하고, 문 바깥쪽에도 실제로 걸어갈 공간을 둔다.
            c.player.position=new Vector3(-2*Spacing-1.25f,c.player.position.y,c.player.position.z);
            school.patrolLeft=-Width/2+1;school.patrolRight=Width/2-1;school.patrolStart=8;
            school.directionMinSeconds=5;school.directionMaxSeconds=8;
            school.teacher.transform.position=new Vector3(school.patrolStart,school.teacher.transform.position.y,school.teacher.transform.position.z);
            EditorUtility.SetDirty(school);PrefabUtility.RecordPrefabInstancePropertyModifications(c.player);
            EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
        }
        static Mesh BuildMesh(Sprite sprite)
        {
            var points=new List<Vector2>{new Vector2(-OriginalWidth/2,-Width/2)};
            for(int i=0;i<5;i++) {
                float original=(OriginalCenters[i]-.5f)*OriginalWidth,target=(i-2)*Spacing;
                // 문틀/명패와 게시판을 고정 폭으로 옮겨 그림이 옆으로 늘어나지 않게 한다.
                points.Add(new Vector2(original-1.22f,target-1.22f));points.Add(new Vector2(original+1.22f,target+1.22f));
                if(i==4)continue;
                float board=((OriginalCenters[i]+OriginalCenters[i+1])*.5f-.5f)*OriginalWidth;
                points.Add(new Vector2(board-.85f,target+Spacing*.5f-.85f));points.Add(new Vector2(board+.85f,target+Spacing*.5f+.85f));
            }
            points.Add(new Vector2(OriginalWidth/2,Width/2));
            var bounds=sprite.bounds;var rect=sprite.rect;
            // 넓어진 시야에 빈 띠가 생기지 않도록 천장/아래 바닥만 늘린다.
            // 문, 명패, 걸어 다니는 바닥선의 위치와 크기는 원래 원화를 그대로 쓴다.
            float extent=Mathf.Max(bounds.extents.y,CameraHalfHeight+.05f);
            float[] sourceY={bounds.min.y,bounds.min.y+1,bounds.max.y-.9f,bounds.max.y};
            float[] displayY={bounds.center.y-extent,sourceY[1],sourceY[2],bounds.center.y+extent};
            int rows=sourceY.Length;
            var vertices=new Vector3[points.Count*rows];var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];
            var triangles=new int[(points.Count-1)*(rows-1)*6];
            for(int i=0;i<points.Count;i++) {
                float localX=points[i].y/Width*bounds.size.x+bounds.center.x;
                float u=(rect.xMin+(points[i].x/OriginalWidth+.5f)*rect.width)/sprite.texture.width;
                for(int row=0;row<rows;row++) {
                    int v=i*rows+row;
                    vertices[v]=new Vector3(localX,displayY[row],0);
                    uv[v]=new Vector2(u,(rect.yMin+(sourceY[row]-bounds.min.y)/bounds.size.y*rect.height)/sprite.texture.height);
                    colors[v]=Color.white;
                    if(i==points.Count-1 || row==rows-1)continue;
                    int t=(i*(rows-1)+row)*6;
                    triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+rows;
                    triangles[t+3]=v+rows;triangles[t+4]=v+1;triangles[t+5]=v+rows+1;
                }
            }
            var mesh=new Mesh{name="School corridor with wider wall spaces",vertices=vertices,uv=uv,colors=colors,triangles=triangles};
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
