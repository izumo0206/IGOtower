using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 敵の攻撃で受けるダメージを数字で見せる演出。
/// 攻撃した敵の上に数字を浮かべておき、全敵の行動が終わったら
/// 数字を耐久表示へ飛ばして、届いた瞬間に耐久を減らす。
/// </summary>
public class DamageNumberFx : MonoBehaviour
{
    private class Number
    {
        public RectTransform rect;
        public TextMeshProUGUI text;
        public int value;
        public bool popping;
    }

    private RectTransform _root;
    private readonly List<Number> _pending = new List<Number>();
    private TMP_FontAsset _font;
    private static TMP_FontAsset _runtimeFont;

    public bool HasPending => _pending.Count > 0;

    /// <summary>シーン内に演出用のキャンバスを作る。fallbackFont は FeelSettings にフォントが無いときに使う。</summary>
    public static DamageNumberFx Create(TMP_FontAsset fallbackFont)
    {
        var go = new GameObject("[DamageNumberFx]");
        var fx = go.AddComponent<DamageNumberFx>();
        fx.Setup(fallbackFont);
        return fx;
    }

    private void Setup(TMP_FontAsset fallbackFont)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // 通常のUIより手前、フェードやタップの波紋より奥

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        // GraphicRaycaster は付けない（クリックをさえぎらないため）

        _root = (RectTransform)transform;

        Font source = FeelSettings.Current.damageNumberFont;
        if (source != null)
        {
            if (_runtimeFont == null)
            {
                _runtimeFont = TMP_FontAsset.CreateFontAsset(source);
                // 実行時に作るフォントはモバイル用シェーダー（フチ無し）になるので、
                // フチが常に描かれる標準シェーダーに替える（Noto のマテリアルで使っているのでビルドにも入る）
                Shader sdf = Shader.Find("TextMeshPro/Distance Field");
                if (_runtimeFont != null && sdf != null) _runtimeFont.material.shader = sdf;
            }
            _font = _runtimeFont;
        }
        if (_font == null) _font = fallbackFont;
    }

    /// <summary>ワールド座標 worldPos の上にダメージの数字を浮かべる。</summary>
    public void Spawn(Vector3 worldPos, int value)
    {
        FeelSettings fs = FeelSettings.Current;
        Camera cam = Camera.main;
        if (cam == null) return;

        var go = new GameObject("DamageNumber", typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(_root, false);
        rect.sizeDelta = new Vector2(300f, 150f);

        var text = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.text = "-" + value;
        text.fontSize = fs.damageNumberFontSize;
        text.color = fs.damageNumberColor;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        text.outlineWidth = fs.damageNumberOutlineWidth;
        text.outlineColor = fs.damageNumberOutlineColor;

        Vector3 screen = cam.WorldToScreenPoint(worldPos + Vector3.up * fs.damageNumberOffsetY);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out Vector2 local);
        rect.anchoredPosition = local;

        var number = new Number { rect = rect, text = text, value = value, popping = true };
        _pending.Add(number);
        StartCoroutine(Pop(number));
    }

    // ギュッと縮んだ状態から、少し大きめに弾けて落ち着く
    private IEnumerator Pop(Number n)
    {
        FeelSettings fs = FeelSettings.Current;
        float duration = Mathf.Max(0.01f, fs.damageNumberPopDuration);
        float elapsed = 0f;
        while (elapsed < duration && n.rect != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = t < 0.5f
                ? Mathf.Lerp(0.2f, fs.damageNumberPopScale, t / 0.5f)
                : Mathf.Lerp(fs.damageNumberPopScale, 1f, (t - 0.5f) / 0.5f);
            n.rect.localScale = Vector3.one * scale;
            yield return null;
        }
        if (n.rect != null) n.rect.localScale = Vector3.one;
        n.popping = false;
    }

    /// <summary>
    /// 浮かんでいる数字を、出た順に target へ飛ばす。届くたびに onArrive(数字) を呼ぶ。
    /// target は UI（Canvas 上）の RectTransform。
    /// </summary>
    public IEnumerator FlyAll(RectTransform target, Action<int> onArrive)
    {
        FeelSettings fs = FeelSettings.Current;
        Vector2 targetLocal = GetLocalPoint(target);

        var numbers = new List<Number>(_pending);
        _pending.Clear();

        int remaining = numbers.Count;
        foreach (var n in numbers)
        {
            StartCoroutine(Fly(n, targetLocal, () =>
            {
                remaining--;
                onArrive?.Invoke(n.value);
            }));
            yield return new WaitForSeconds(fs.damageNumberFlyStagger);
        }
        yield return new WaitUntil(() => remaining <= 0);
    }

    private IEnumerator Fly(Number n, Vector2 targetLocal, Action arrived)
    {
        // 出てすぐの数字は、弾けきってから飛ばす
        while (n.popping) yield return null;

        FeelSettings fs = FeelSettings.Current;
        Vector2 start = n.rect.anchoredPosition;
        float duration = Mathf.Max(0.01f, fs.damageNumberFlyDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = t * t; // ゆっくり動き出して、吸い込まれるように速くなる
            Vector2 pos = Vector2.Lerp(start, targetLocal, ease);
            pos.y += Mathf.Sin(t * Mathf.PI) * fs.damageNumberArcHeight; // 少し山なりに
            n.rect.anchoredPosition = pos;
            n.rect.localScale = Vector3.one * Mathf.Lerp(1f, fs.damageNumberEndScale, ease);
            yield return null;
        }
        Destroy(n.rect.gameObject);
        arrived();
    }

    private Vector2 GetLocalPoint(RectTransform target)
    {
        if (target == null) return Vector2.zero;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera : null;
        // 文字なら、右側の数字のあたりを狙う（「耐久: 15」の「15」）
        Vector3 localPoint = target.rect.center;
        var label = target.GetComponent<TMP_Text>();
        if (label != null && label.textInfo != null && label.textInfo.characterCount > 0)
        {
            Bounds b = label.textBounds;
            localPoint = b.center + new Vector3(b.extents.x * 0.6f, 0f, 0f);
        }
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, target.TransformPoint(localPoint));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out Vector2 local);
        return local;
    }
}
