using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CookAndRun.Stage5
{
    /// <summary>프론트 전용: 상대 주방의 실제 월드와 캐릭터를 촬영한다. 기본/중계 촬영을 분리해 안쪽 모니터를 한 단계까지 표시한다.</summary>
    public sealed class Stage5KitchenMonitors : MonoBehaviour
    {
        readonly List<RenderTexture> targets = new List<RenderTexture>();
        readonly List<Material> materials = new List<Material>();
        readonly List<Mesh> meshes = new List<Mesh>();
        Camera mainView;
        int originalMask;
        sealed class Feed { internal Camera camera; internal GameObject screen; internal RenderTexture target; }

        /// <summary>5번 주방 설치 담당이 배경/캐릭터 배치 후 한 번 호출. left/right는 실제 두 주방, feet는 발 월드 Y.
        /// 각 모니터에 반대 주방을 표시한다. 누락이면 생성하지 않으며 게임 상태/시간/재고를 변경하지 않는다.</summary>
        public void Initialize(SpriteRenderer left, SpriteRenderer right, float feet)
        {
            if (left == null || right == null) return;
            var player = Build("Player Monitor", left, right, .482f, .718f, .296f, .252f, feet);
            var rival = Build("Rival Monitor", right, left, .487f, .705f, .274f, .272f, feet);
            // 기본 촬영 → 중계 촬영 → 메인 화면 순서로 그려 한 단계 안쪽 모니터도 실제 영상을 표시한다.
            // 중계 화면 자체를 다시 촬영하지 않아 RenderTexture를 읽고 쓰는 순환이 생기지 않는다.
            BuildInset(player); BuildInset(rival);
            mainView = Camera.main;
            if (mainView != null) { originalMask = mainView.cullingMask; mainView.cullingMask &= ~(1 << 30); }
        }

        Feed Build(string name, SpriteRenderer displayMap, SpriteRenderer subject, float u, float v, float width, float height, float feet)
        {
            float aspect = displayMap.bounds.size.x * width / (displayMap.bounds.size.y * height);
            var target = new RenderTexture(640, Mathf.RoundToInt(640 / aspect), 16) { name = name + " Live", filterMode = FilterMode.Point };
            target.Create(); targets.Add(target);
            var cameraObject = new GameObject(name + " Camera", typeof(Camera));
            cameraObject.transform.SetParent(transform, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = subject.bounds.size.x / (2 * aspect);
            camera.aspect = aspect; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.cullingMask = ~(1 << 31); camera.targetTexture = target;
            camera.transform.position = new Vector3(subject.bounds.center.x, feet + subject.bounds.size.y * .27f, -10);
            camera.depth = -20;
            var screen = new GameObject(name + " Screen", typeof(MeshFilter), typeof(MeshRenderer));
            screen.transform.SetParent(transform, false); screen.layer = 31;
            var b = displayMap.bounds;
            screen.transform.position = new Vector3(b.min.x + b.size.x * u, b.min.y + b.size.y * v, -.1f);
            screen.transform.localScale = new Vector3(b.size.x * width, b.size.y * height, 1);
            var mesh = new Mesh { name = name + " Surface" };
            mesh.vertices = new[] { new Vector3(-.5f,-.5f,0), new Vector3(-.5f,.5f,0), new Vector3(.5f,.5f,0), new Vector3(.5f,-.5f,0) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0,1,2,0,2,3 }; mesh.RecalculateBounds(); meshes.Add(mesh);
            screen.GetComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Shader.Find("Sprites/Default")) { mainTexture = target };
            materials.Add(material);
            var renderer = screen.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.sortingLayerID = displayMap.sortingLayerID; renderer.sortingOrder = displayMap.sortingOrder + 2;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            // 카메라에는 원화에 그려진 정지 화면 대신 빈 화면만 보인다. 실제 생중계 표면은 제외해 피드백을 막는다.
            var backing = new GameObject(name + " Backing", typeof(MeshFilter), typeof(MeshRenderer));
            backing.transform.SetParent(screen.transform, false);
            backing.GetComponent<MeshFilter>().sharedMesh = mesh;
            var backingMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture, color = new Color(.035f,.025f,.025f) };
            materials.Add(backingMaterial);
            var backingRenderer = backing.GetComponent<MeshRenderer>(); backingRenderer.sharedMaterial = backingMaterial;
            backingRenderer.sortingLayerID = displayMap.sortingLayerID; backingRenderer.sortingOrder = displayMap.sortingOrder + 1;
            backingRenderer.shadowCastingMode = ShadowCastingMode.Off; backingRenderer.receiveShadows = false;
            return new Feed { camera = camera, screen = screen, target = target };
        }

        void BuildInset(Feed feed)
        {
            var target = new RenderTexture(320, Mathf.RoundToInt(320 / feed.camera.aspect), 16)
                { name = feed.screen.name + " Inset Live", filterMode = FilterMode.Point };
            target.Create(); targets.Add(target);
            var go = new GameObject(feed.screen.name + " Base Camera", typeof(Camera));
            go.transform.SetParent(transform, false);
            var camera = go.GetComponent<Camera>(); camera.CopyFrom(feed.camera);
            camera.transform.position = feed.camera.transform.position;
            camera.cullingMask &= ~(1 << 30); camera.targetTexture = target; camera.depth = -40;
            var inset = new GameObject(feed.screen.name + " Inset", typeof(MeshFilter), typeof(MeshRenderer));
            inset.transform.SetParent(feed.screen.transform, false); inset.layer = 30;
            inset.GetComponent<MeshFilter>().sharedMesh = feed.screen.GetComponent<MeshFilter>().sharedMesh;
            var material = new Material(Shader.Find("Sprites/Default")) { mainTexture = target };
            materials.Add(material);
            var renderer = inset.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            var source = feed.screen.GetComponent<MeshRenderer>();
            renderer.sortingLayerID = source.sortingLayerID; renderer.sortingOrder = source.sortingOrder;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }
        void OnDestroy()
        {
            if (mainView != null) mainView.cullingMask = originalMask;
            foreach (var target in targets) { target.Release(); Destroy(target); }
            foreach (var material in materials) Destroy(material);
            foreach (var mesh in meshes) Destroy(mesh);
        }
    }
}
