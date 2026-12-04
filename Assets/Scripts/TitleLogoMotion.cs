using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// タイトルロゴの演出。表示時にポンと弾んで現れ、その後は文字ごとに少し傾けてゆっくり揺らす。
/// </summary>
public class TitleLogoMotion : MonoBehaviour
{
    [Header("登場演出")]
    [SerializeField] private RectTransform _popTarget;
    [SerializeField] private float _popDelay = 0.15f;
    [SerializeField] private float _popDuration = 0.35f;
    [SerializeField] private float _popOvershoot = 1.15f;

    [Header("文字の揺れ（TMPの各文字）")]
    [SerializeField] private TMP_Text[] _wobbleTexts;
    [Tooltip("文字ごとの固定の傾き（度）。交互に左右へ倒す")]
    [SerializeField] private float _tiltAngle = 6f;
    [Tooltip("上下の揺れ幅（ピクセル）")]
    [SerializeField] private float _bobHeight = 3f;
    [SerializeField] private float _bobSpeed = 2.2f;

    private void OnEnable()
    {
        if (_popTarget != null) StartCoroutine(PopIn());
    }

    private IEnumerator PopIn()
    {
        _popTarget.localScale = Vector3.zero;
        yield return new WaitForSecondsRealtime(_popDelay);

        float t = 0f;
        while (t < _popDuration)
        {
            t += Time.unscaledDeltaTime;
            float n = Mathf.Clamp01(t / _popDuration);
            // 0 → overshoot → 1 と弾ませる
            float s = n < 0.6f
                ? Mathf.Lerp(0f, _popOvershoot, n / 0.6f)
                : Mathf.Lerp(_popOvershoot, 1f, (n - 0.6f) / 0.4f);
            _popTarget.localScale = Vector3.one * s;
            yield return null;
        }
        _popTarget.localScale = Vector3.one;
    }

    private void LateUpdate()
    {
        if (_wobbleTexts == null) return;
        foreach (var text in _wobbleTexts)
        {
            if (text != null) Wobble(text);
        }
    }

    private void Wobble(TMP_Text text)
    {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;
        float time = Time.unscaledTime * _bobSpeed;

        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible) continue;

            Vector3[] verts = info.meshInfo[c.materialReferenceIndex].vertices;
            int v = c.vertexIndex;
            Vector3 center = (verts[v] + verts[v + 2]) * 0.5f;

            float angle = (i % 2 == 0 ? _tiltAngle : -_tiltAngle) + Mathf.Sin(time + i * 0.7f) * 2f;
            float bob = Mathf.Sin(time + i * 0.9f) * _bobHeight;
            Matrix4x4 m = Matrix4x4.TRS(new Vector3(0f, bob, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one);

            for (int k = 0; k < 4; k++)
            {
                verts[v + k] = m.MultiplyPoint3x4(verts[v + k] - center) + center;
            }
        }

        for (int i = 0; i < info.meshInfo.Length; i++)
        {
            info.meshInfo[i].mesh.vertices = info.meshInfo[i].vertices;
            text.UpdateGeometry(info.meshInfo[i].mesh, i);
        }
    }
}
