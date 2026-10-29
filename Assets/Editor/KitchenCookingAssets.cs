using System.Linq;
using CookAndRun.Cooking;
using UnityEditor;
using UnityEngine;

/// <summary>원본 이미지/meta/씬을 변경하지 않고 런타임 연결 설정 에셋만 준비한다.</summary>
public static class KitchenCookingAssets
{
    private const string ConfigPath = "Assets/Resources/KitchenCookingConfig.asset";
    [InitializeOnLoadMethod]
    private static void Schedule() { EditorApplication.delayCall += EnsureConfig; }

    [MenuItem("Tools/CookAndRun/Prepare Cooking Assets")]
    public static void EnsureConfig()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var existing = AssetDatabase.LoadAssetAtPath<KitchenCookingConfig>(ConfigPath);
        if (existing != null) { EnsureBeverages(existing); EnsureFryer(existing); EnsureTray(existing); return; }
        var patties = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Food/Patty/patty.png").OfType<Sprite>().ToArray();
        var prompts = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Button_UI/patty_UI.png").OfType<Sprite>().ToArray();
        if (prompts.Length == 0) prompts = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Food/Patty/patty_UI.png").OfType<Sprite>().ToArray();
        var inventory = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CookInven.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Food/CookInven.png");
        Sprite Patty(int i) => patties.FirstOrDefault(sprite => sprite.name == "patty_" + i);
        Sprite Prompt(int i) => prompts.FirstOrDefault(sprite => sprite.name.EndsWith("_" + i));
        if (inventory == null || Enumerable.Range(0, 9).Any(i => Patty(i) == null) || Prompt(0) == null || Prompt(2) == null)
        {
            Debug.LogWarning("그릴 자동 연결 이미지가 아직 준비되지 않았습니다. 임포트 후 Tools > CookAndRun > Prepare Cooking Assets를 실행하세요.");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        var config = ScriptableObject.CreateInstance<KitchenCookingConfig>();
        config.inventoryFrame = inventory;
        config.rawPatty = Patty(0); config.halfPatty = Patty(1);
        config.cookedPatty = Patty(2); config.burntPatty = Patty(3);
        config.smokeA = Patty(4); config.smokeB = Patty(5);
        config.gaugeFrame = Patty(6); config.gaugeYellow = Patty(7); config.gaugeRed = Patty(8);
        config.cookPrompt = Prompt(0); config.collectPrompt = Prompt(2);
        AssetDatabase.CreateAsset(config, ConfigPath);
        EnsureBeverages(config);
        EnsureFryer(config);
        EnsureTray(config);
        AssetDatabase.SaveAssetIfDirty(config);
        Debug.Log("그릴/인벤토리 이미지 연결 완료. Kitchen을 Play하면 KitchenCooking이 자동 생성됩니다.");
    }
    private static void EnsureTray(KitchenCookingConfig config)
    {
        if (config.pattyTrayPromptTexture != null) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites/Button_UI" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = System.IO.Path.GetFileNameWithoutExtension(path).Normalize(System.Text.NormalizationForm.FormC);
            if (name != "햄버거 패티 서빙 트레이 버튼") continue;
            config.pattyTrayPromptTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
            break;
        }
    }
    private static void EnsureBeverages(KitchenCookingConfig config)
    {
        bool changed = false;
        if (config.beverageTextures == null || config.beverageTextures.Length != 4)
        {
            var previous = config.beverageTextures;
            config.beverageTextures = new Texture2D[4];
            if (previous != null) System.Array.Copy(previous, config.beverageTextures, System.Math.Min(previous.Length, 4));
            changed = true;
        }
        string[] names = { "coke_can", "coke_bottle", "coke_can_zero", "coke_bottle_zero" };
        for (int i = 0; i < names.Length; i++)
        {
            if (config.beverageTextures[i] != null) continue;
            var texture = FindTexture(names[i]);
            if (texture != null) { config.beverageTextures[i] = texture; changed = true; }
        }
        if (config.refrigeratorMenuTexture == null)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path).Normalize(System.Text.NormalizationForm.FormC);
                if (name != "Coke_UI" && name != "4단 픽셀 냉장고 음료 선택 UI") continue;
                config.refrigeratorMenuTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                changed = true;
                break;
            }
        }
        if (changed) { EditorUtility.SetDirty(config); AssetDatabase.SaveAssetIfDirty(config); }
    }
    private static Texture2D FindTexture(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Texture2D", new[] { "Assets/Sprites" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), name, System.StringComparison.OrdinalIgnoreCase))
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return null;
    }
    private static void EnsureFryer(KitchenCookingConfig config)
    {
        bool changed = false;
        if (config.fryTexture == null) { config.fryTexture = FindTexture("ff_s") ?? FindTexture("french_fry"); changed = config.fryTexture != null; }
        if (config.fryPromptTexture == null) { config.fryPromptTexture = FindTexture("French_UI"); changed |= config.fryPromptTexture != null; }
        if (config.fryerBasketTextures == null || config.fryerBasketTextures.Length != 2)
        { config.fryerBasketTextures = new Texture2D[2]; changed = true; }
        string[] basketNames = { "fryer_left_9frames_fixed", "fryer_right_9frames_fixed" };
        for (int i = 0; i < 2; i++)
            if (config.fryerBasketTextures[i] == null)
            { config.fryerBasketTextures[i] = FindTexture(basketNames[i]); changed |= config.fryerBasketTextures[i] != null; }
        if (config.fryInventoryTexture == null) { config.fryInventoryTexture = FindTexture("ff_suc"); changed |= config.fryInventoryTexture != null; }
        if (changed) { EditorUtility.SetDirty(config); AssetDatabase.SaveAssetIfDirty(config); }
    }
}
