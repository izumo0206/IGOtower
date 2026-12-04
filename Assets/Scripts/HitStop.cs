using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ヒットストップ（盤面全体を一瞬止める）。Time.timeScale を 0 にして、実時間で解除する。
/// 複数の要求が重なったら、一番遅い終了時刻まで止める。
/// シーンが切り替わったら必ず解除する（止まったまま次のシーンへ行かないように）。
/// </summary>
public class HitStop : MonoBehaviour
{
    private static HitStop _instance;
    private float _endRealtime;
    private bool _active;

    public static bool IsActive => _instance != null && _instance._active;

    public static void Request(float duration)
    {
        if (duration <= 0f) return;
        EnsureInstance();
        _instance._endRealtime = Mathf.Max(_instance._endRealtime, Time.unscaledTime + duration);
        if (!_instance._active)
        {
            _instance._active = true;
            Time.timeScale = 0f;
        }
    }

    private static void EnsureInstance()
    {
        if (_instance != null) return;
        var go = new GameObject("[HitStop]");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<HitStop>();
    }

    private void Update()
    {
        if (_active && Time.unscaledTime >= _endRealtime) Release();
    }

    private void Release()
    {
        _active = false;
        Time.timeScale = 1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void HookSceneLoaded()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_instance != null) _instance._active = false;
        Time.timeScale = 1f;
    }
}
