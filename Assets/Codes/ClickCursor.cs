using UnityEngine;

/// <summary>모든 씬에서 공유하는 클릭 커서. Resources/ClickCursor 프리팹에서 자동 시작한다.</summary>
public class ClickCursor : MonoBehaviour
{
    public static ClickCursor Instance { get; private set; }

    [Header("클릭했을 때 바뀔 커서 이미지")]
    public Texture2D clickCursor;

    [Header("손가락 끝 클릭 지점 (X, Y)")]
    public Vector2 clickHotSpot = new Vector2(32, 32);

    private bool pressed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap() { EnsureExists(); }

    /// <summary>씬 진입 전에 자동 호출된다. 기존 공용 관리자가 있으면 재사용하며 씬 UI는 생성/삭제하지 않는다.</summary>
    public static ClickCursor EnsureExists()
    {
        if (Instance != null) return Instance;
        var prefab = Resources.Load<ClickCursor>("ClickCursor");
        if (prefab == null)
        {
            Debug.LogError("Resources/ClickCursor 프리팹이 없습니다.");
            return null;
        }
        return Instantiate(prefab);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // 메인 메뉴의 기존 컴포넌트는 MenuManager를 공유한다. 커서 컴포넌트만 제거한다.
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (Instance != this) return;
        bool next = Application.isFocused && Input.GetMouseButton(0);
        if (next == pressed) return;
        SetPressed(next);
    }

    private void SetPressed(bool value)
    {
        pressed = value;
        if (pressed && clickCursor != null)
            Cursor.SetCursor(clickCursor, clickHotSpot, CursorMode.Auto);
        else
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (Instance == this && !focused) SetPressed(false);
    }

    private void OnEnable()
    {
        if (Instance == this) SetPressed(false);
    }

    private void OnDisable()
    {
        if (Instance == this) SetPressed(false);
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SetPressed(false);
        Instance = null;
    }
}
