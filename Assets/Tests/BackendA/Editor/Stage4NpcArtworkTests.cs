using System;
using System.Collections;
using System.Linq;
using System.IO;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class Stage4NpcArtworkTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(Stage4NpcArtworkTests), 15);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(Stage4NpcArtworkTests));
    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);

    [Test] public void SceneKeepsAllIdleFramesAndHidesAddressSigns()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Stage4_Delivery.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var signs = roots.Single(root => root.name == "Park Address Signs");
            Assert.IsFalse(signs.activeSelf);
            var residents = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .Where(body => body.gameObject.name.StartsWith("Resident ")).ToArray();
            Assert.AreEqual(5, residents.Length);
            foreach (var resident in residents)
            {
                Assert.IsNull(resident.GetComponent<Collider2D>(), "주민끼리 충돌하지 않고 지나칠 수 있어야 합니다.");
                var component = resident.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident"));
                var frames = (Sprite[])component.GetType().GetField("idleFrames", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(component);
                Assert.AreEqual(20, frames.Length);
                Assert.IsTrue(frames.All(frame => frame != null));
                Assert.That(resident.transform.localScale.x, Is.EqualTo(.59063625f).Within(.00001f));
                var worldHeight = frames[0].rect.height / frames[0].pixelsPerUnit * resident.transform.localScale.y;
                Assert.That(worldHeight, Is.EqualTo(247f / 129.04489f * .59063625f).Within(.02f));
                var heights = frames.Take(6).Select(frame => frame.rect.height / frame.pixelsPerUnit).ToArray();
                Assert.Less(heights.Max() / heights.Min(), 1.1f, "프레임 경계에 잘려 키가 튀지 않아야 한다.");
                foreach (var frame in frames)
                {
                    Assert.AreEqual(FilterMode.Point, frame.texture.filterMode);
                    Assert.AreEqual(0, frame.pivot.y, .01f);
                    Assert.Greater(frame.rect.width, 80);
                }
                var source = new Texture2D(2, 2);
                try {
                    Assert.IsTrue(source.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(frames[0]))));
                    var pixels = source.GetPixels32();
                    foreach (int index in new[] { 0, 1, 2, 3, 4, 15, 16, 17, 18, 19 }) {
                        var frame = frames[index];
                        int left = (int)frame.rect.xMax, right = (int)frame.rect.xMin;
                        for (int y = (int)frame.rect.yMin; y < frame.rect.yMin + frame.rect.height * .14f; y++)
                        for (int x = (int)frame.rect.xMin; x < frame.rect.xMax; x++)
                            if (pixels[y * source.width + x].a >= 160) { left = Math.Min(left, x); right = Math.Max(right, x); }
                        Assert.That(frame.pivot.x, Is.EqualTo((left + right + 1) * .5f - frame.rect.x).Within(2),
                            "대기/수령 포즈는 같은 두 발 중심에 등록되어야 합니다: " + frame.name);
                    }
                }
                finally { Object.DestroyImmediate(source); }
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

}
