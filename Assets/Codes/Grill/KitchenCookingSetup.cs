using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking
{
    /// <summary>Kitchen 로드 시 기존 씬을 덮어쓰지 않고 그릴·튀김기·냉장고·인벤토리를 런타임 연결한다.</summary>
    public static class KitchenCookingSetup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(scene.name)) return;
            var config = Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
            if (config == null)
            {
                Debug.LogError("KitchenCookingConfig가 없습니다. Tools > CookAndRun > Prepare Cooking Assets를 실행하세요.");
                return;
            }
            Build(scene, config);
        }

        /// <summary>
        /// 설치 담당이 Kitchen 로드 직후 한 번 호출. 이미지/Player/배경 누락 시 오류 한 번과 null 반환.
        /// 기존 인벤토리가 있으면 중복 생성하지 않는다. 반환값은 이번 생성 루트 또는 기존 보관함 루트다.
        /// </summary>
        public static GameObject Build(Scene scene, KitchenCookingConfig config)
        {
            if (CookAndRun.Progression.GameplayLoadingBridge.IsStage5KitchenScene(scene.name)) CookAndRun.Stage5.Stage5KitchenPresentation.Prepare(scene);
            PlayerMovement character = null;
            SpriteRenderer background = null;
            GrillSystem existingGrill = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var existingInventory = root.GetComponentInChildren<KitchenPattyInventory>(true);
                if (existingInventory != null) return existingInventory.gameObject;
                if (character == null) character = root.GetComponentInChildren<PlayerMovement>(true);
                if (existingGrill == null) existingGrill = root.GetComponentInChildren<GrillSystem>(true);
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (renderer.gameObject.name == "Kitchen") background = renderer;
            }
            if (character == null || background == null || background.sprite == null ||
                config.inventoryFrame == null || config.rawPatty == null || config.halfPatty == null ||
                config.cookedPatty == null || config.burntPatty == null ||
                config.cookPrompt == null || config.collectPrompt == null)
            {
                Debug.LogError("KitchenCookingSetup: Kitchen 배경/Player 또는 필수 이미지 연결을 확인하세요.");
                return null;
            }
            if (CookAndRun.Progression.GameplayLoadingBridge.IsStage5KitchenScene(scene.name))
            {
                config = Object.Instantiate(config);
                config.pattyTrayCenter = new Vector2(696, 290);
                config.pattyHeight = .425f;
                config.fryerMapRects = new[] { new Rect(408, 284, 96, 112), new Rect(512, 284, 96, 112) };
            }
            var container = new GameObject("KitchenCooking");
            if (CookAndRun.Progression.GameplayLoadingBridge.IsStage5KitchenScene(scene.name)) container.AddComponent<CookAndRun.Stage5.Stage5OwnedConfig>().asset = config;
            SceneManager.MoveGameObjectToScene(container, scene);
            var inventory = container.AddComponent<KitchenPattyInventory>();
            AutomaticPattyCooker.Connect(config);
            PattyTrayStation trayStation = null;
            var hud = new GameObject("InventoryHUD", typeof(RectTransform));
            hud.transform.SetParent(container.transform, false);
            hud.AddComponent<KitchenInventoryView>().Initialize(inventory, config);
            if (config.pattyTrayPromptTexture != null)
            {
                var tray = new GameObject("PattyTrayStation");
                tray.transform.SetParent(container.transform, false);
                trayStation = tray.AddComponent<PattyTrayStation>();
                trayStation.Initialize(character.transform, inventory, background, config);
            }
            KitchenTraySabotage.Connect(character.transform, background, config, trayStation);
            if (config.refrigeratorMenuTexture != null)
            {
                var fridge = new GameObject("RefrigeratorStation");
                fridge.transform.SetParent(container.transform, false);
                fridge.AddComponent<RefrigeratorStation>().Initialize(character.transform, inventory, background, config);
            }
            // 좌우 전용 시트가 있으면 이전 ff_s/french_fry 이미지 없이도 튀김기를 설치한다.
            bool hasBasketSheets = config.fryerBasketTextures != null && config.fryerBasketTextures.Length == 2 &&
                config.fryerBasketTextures[0] != null && config.fryerBasketTextures[1] != null;
            if ((hasBasketSheets || config.fryTexture != null) && config.fryPromptTexture != null)
            {
                var fryer = new GameObject("FryerSystem");
                fryer.transform.SetParent(container.transform, false);
                fryer.AddComponent<FryerSystem>().Initialize(character.transform, inventory, background, config);
            }
            if (existingGrill != null)
            {
                existingGrill.ConnectPresentation(inventory, config);
                return container;
            }
            var grillRoot = new GameObject("GrillSystem");
            grillRoot.transform.SetParent(container.transform, false);
            var points = new Transform[4];
            var patties = new SpriteRenderer[4];
            Bounds image = background.sprite.bounds;
            for (int i = 0; i < 4; i++)
            {
                var slot = new GameObject("Slot" + (i + 1));
                slot.transform.SetParent(grillRoot.transform, false);
                float u = Mathf.Lerp(config.grillHorizontalRange.x, config.grillHorizontalRange.y, (i + 0.5f) / 4);
                Vector3 local = new Vector3(image.min.x + image.size.x * u,
                    image.min.y + image.size.y * config.pattyHeight, 0);
                Vector3 position = background.transform.TransformPoint(local);
                var point = new GameObject("InteractionPoint");
                point.transform.SetParent(slot.transform, false);
                point.transform.position = new Vector3(position.x, character.transform.position.y, 0);
                points[i] = point.transform;
                var patty = new GameObject("Patty");
                patty.transform.SetParent(slot.transform, false);
                patty.transform.position = new Vector3(position.x, position.y, 0);
                patties[i] = patty.AddComponent<SpriteRenderer>();
            }
            var prompt = new GameObject("GrillPrompt");
            prompt.transform.SetParent(grillRoot.transform, false);
            var system = grillRoot.AddComponent<GrillSystem>();
            system.Configure(character.transform, points, patties, prompt.AddComponent<SpriteRenderer>(), inventory, config);
            return container;
        }
    }
}
