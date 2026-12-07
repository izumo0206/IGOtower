using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画面のどこを押しても、押した位置に小さな波紋を出す（押せたことの確認）。
/// 音は鳴らさない。全シーン共通で、ゲーム起動時に自動で作られる。
/// 最前面のオーバーレイに描き、クリックは一切さえぎらない。
/// </summary>
public class TapEffect : MonoBehaviour
{
    private const int PoolSize = 6;

    private RectTransform _root;
    private Ripple[] _pool;
    private int _next;

    private class Ripple
    {
        public RectTransform ring;
        public Image ringImage;
        public RectTransform dot;
        public Image dotImage;
        public float startTime = -1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("[TapEffect]");
        DontDestroyOnLoad(go);
        go.AddComponent<TapEffect>();
    }

    private void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000; // フェードより手前にも出す

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        // GraphicRaycaster は付けない（クリックをさえぎらないため）

        _root = (RectTransform)transform;

        Sprite ringSprite = CreateCircleSprite(128, 0.80f);
        Sprite dotSprite = CreateCircleSprite(64, 0f);

        _pool = new Ripple[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var r = new Ripple();
            r.ringImage = CreateImage("Ring", ringSprite, out r.ring);
            r.dotImage = CreateImage("Dot", dotSprite, out r.dot);
            r.ring.gameObject.SetActive(false);
            r.dot.gameObject.SetActive(false);
            _pool[i] = r;
        }
    }

    private Image CreateImage(string name, Sprite sprite, out RectTransform rect)
    {
        var go = new GameObject(name, typeof(RectTransform));
        rect = (RectTransform)go.transform;
        rect.SetParent(_root, false);
        var image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0)) Spawn(Input.mousePosition);

        FeelSettings fs = FeelSettings.Current;
        float now = Time.unscaledTime;
        foreach (var r in _pool)
        {
            if (r.startTime < 0f) continue;

            float t = (now - r.startTime) / Mathf.Max(0.01f, fs.tapEffectDuration);
            if (t >= 1f)
            {
                r.startTime = -1f;
                r.ring.gameObject.SetActive(false);
                r.dot.gameObject.SetActive(false);
                continue;
            }

            float ease = 1f - (1f - t) * (1f - t); // 速く広がって止まる
            float ringSize = Mathf.Lerp(fs.tapEffectStartSize, fs.tapEffectEndSize, ease);
            r.ring.sizeDelta = new Vector2(ringSize, ringSize);
            Color c = fs.tapEffectColor;
            r.ringImage.color = new Color(c.r, c.g, c.b, c.a * (1f - t));

            // 中心の点は最初の一瞬だけ光る
            float dotT = Mathf.Clamp01(t * 2.5f);
            float dotSize = fs.tapEffectStartSize * 0.6f * (1f - dotT);
            r.dot.sizeDelta = new Vector2(dotSize, dotSize);
            r.dotImage.color = new Color(1f, 1f, 1f, 0.9f * (1f - dotT));
        }
    }

    /// <summary>画面座標（左下が原点）に波紋を出す。</summary>
    public void Spawn(Vector2 screenPos)
    {
        Ripple r = _pool[_next];
        _next = (_next + 1) % _pool.Length;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPos, null, out Vector2 local);
        r.ring.anchoredPosition = local;
        r.dot.anchoredPosition = local;
        r.ring.SetAsLastSibling();
        r.dot.SetAsLastSibling();
        r.ring.gameObject.SetActive(true);
        r.dot.gameObject.SetActive(true);
        r.startTime = Time.unscaledTime;
    }

    /// <summary>
    /// 円（innerRatio > 0 ならリング）のスプライトを作る。縁はなめらかにする。
    /// </summary>
    private static Sprite CreateCircleSprite(int size, float innerRatio)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float center = (size - 1) * 0.5f;
        float outer = size * 0.5f - 1f;
        float inner = outer * innerRatio;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float a = Mathf.Clamp01(outer - d + 0.5f);
                if (innerRatio > 0f) a *= Mathf.Clamp01(d - inner + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
