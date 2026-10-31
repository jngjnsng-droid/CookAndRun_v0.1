using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery.Editor
{
    public static class DeliveryMinimapSetup
    {
        static Font font;
        [MenuItem("CookAndRun/Delivery/Save Tutorial Minimap")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity", OpenSceneMode.Single);
            if (Object.FindFirstObjectByType<DeliveryMinimap>() != null) { Debug.Log("Minimap already saved; Inspector settings preserved."); return; }
            var controller = Object.FindFirstObjectByType<TutorialDeliveryController>();
            var canvas = controller.view.GetComponent<Canvas>();
            var map = scene.GetRootGameObjects().Single(g => g.name == "TutorialMap").GetComponent<SpriteRenderer>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var panel = Box("DeliveryMinimap", canvas.transform, new Vector2(332, 196), new Vector2(-16, -16), new Color(.97f, .79f, .3f));
            var rect = panel.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            var inner = Box("CreamInset", rect, new Vector2(324, 188), new Vector2(0, 0), new Color(1, .97f, .86f));
            // 자식의 기본 중심 앵커가 패널 pivot과 무관하게 중앙을 유지한다.
            Label("Title", inner.transform, new Vector2(0, 73), new Vector2(300, 28), "현재 장소 · 튜토리얼", 19);
            var imageGO = new GameObject("MapImage", typeof(RectTransform), typeof(RawImage));
            imageGO.transform.SetParent(inner.transform, false);
            var image = imageGO.GetComponent<RawImage>(); image.raycastTarget = false; image.texture = map.sprite.texture;
            image.rectTransform.sizeDelta = new Vector2(300, 300 * map.sprite.rect.height / map.sprite.rect.width);
            var destination = Box("DestinationDiamond", image.transform, new Vector2(12, 12), Vector2.zero, new Color(.8f, .2f, .08f));
            destination.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var symbol = Label("DestinationSymbol", destination.transform, Vector2.zero, new Vector2(18, 18), "!", 14);
            symbol.color = Color.white; symbol.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
            var player = Box("PlayerSquare", image.transform, new Vector2(10, 10), Vector2.zero, new Color(.04f, .27f, .85f));
            Label("PlayerLegend", inner.transform, new Vector2(-95, -73), new Vector2(100, 28), "■ 나", 18).color = player.color;
            var legend = Label("DestinationLegend", inner.transform, new Vector2(58, -73), new Vector2(190, 28), "◆ 배달 대상", 18);
            var minimap = panel.gameObject.AddComponent<DeliveryMinimap>();
            minimap.panel = rect; minimap.mapSource = map; minimap.mapImage = image;
            minimap.player = controller.player; minimap.destination = controller.customer; minimap.delivery = controller;
            minimap.playerMarker = player.rectTransform; minimap.destinationMarker = destination.rectTransform;
            minimap.destinationColor = destination; minimap.destinationSymbol = symbol; minimap.destinationLegend = legend;
            minimap.canvas = canvas; minimap.deliveryWindow = controller.view.window.GetComponent<RectTransform>();
            minimap.Refresh();
            // 원본 PNG를 읽기 전용 별도 Texture로 검사. Importer/GUID/원본은 변경하지 않는다.
            var texture = new Texture2D(2, 2);
            ImageConversion.LoadImage(texture, System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(map.sprite.texture)));
            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            var pixels = texture.GetPixels32();
            for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++)
                if (pixels[y * texture.width + x].a != 0) { minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y); maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y); }
            Debug.Log($"MINIMAP_SOURCE png={texture.width}x{texture.height} alphaBounds=({minX},{minY})-({maxX},{maxY}) spriteRect={map.sprite.rect} pivot={map.sprite.pivot} ppu={map.sprite.pixelsPerUnit} worldBounds={map.bounds}");
            Object.DestroyImmediate(texture);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("MINIMAP_SETUP_SAVED");
        }
        static Image Box(string name, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
            image.rectTransform.sizeDelta = size; image.rectTransform.anchoredPosition = position; return image;
        }
        static Text Label(string name, Transform parent, Vector2 position, Vector2 size, string value, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>(); text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = new Color(.22f, .15f, .06f); text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.rectTransform.sizeDelta = size; text.rectTransform.anchoredPosition = position; return text;
        }
    }
}
