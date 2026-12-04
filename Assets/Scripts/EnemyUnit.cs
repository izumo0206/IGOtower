using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Data; // ステータス表示用

/// <summary>
/// 敵ユニット（攻撃力と体力を持ち、毎ターンダメージを与えてくる）
/// </summary>
public class EnemyUnit : Unit
{
    [Header("表示設定")]
    [Tooltip("キャラクター画像を表示するSpriteRenderer")]
    [SerializeField] private SpriteRenderer _unitSpriteRenderer;

    [Header("ユニットデータ")]
    [SerializeField] private EnemyUnitData _unitData;

    [Header("敵ステータス")]
    [SerializeField] private int _attackPower = 2;
    [SerializeField] private int _maxHp = 2;

    [Header("UI参照")]
    [SerializeField] private TextMeshPro _statusATKText;
    [SerializeField] private TextMeshPro _statusHPText;

    public int CurrentHp { get; private set; }
    public int AttackPower => _attackPower;
    public bool IsDefeated { get; private set; }
    public string UnitId => _unitData != null ? _unitData.unitId : "";
    public string UnitName => _unitData != null ? _unitData.unitName : gameObject.name;

    [Header("演出用")]
    public GameObject dieEffectPrefab;

    public void SetupData(EnemyUnitData data)
    {
        _unitData = data;
        ApplyData(_unitData);
    }

    /// <summary>
    /// 攻撃力を指定した数値だけ下げる（デバフ）
    /// 下限は0（マイナスにはならない）
    /// </summary>
    public void DebuffAttack(int amount)
    {
        _attackPower = Mathf.Max(0, _attackPower - amount);
        Debug.Log($"敵の攻撃力が {amount} 下がった。現在の攻撃力: {_attackPower}");
        UpdateStatusText();
    }

    public void Pushed(int amount, Vector2Int direction)
    {
        Vector2Int position = GridPosition + amount * direction;
        if(RuleSystem.Instance.CanPlaceAlly(position) == 3){
            StartCoroutine(this.SlideTo(position, 0.2f));
            RuleSystem.Instance.RemoveUnit(this);
            Init(position);
            RuleSystem.Instance.RegisterUnit(this);
        }
    }

    public void Pulled(int amount, Vector2Int direction)
    {
        Vector2Int position = GridPosition - amount * direction;
        if(RuleSystem.Instance.CanPlaceAlly(position) == 3){
            StartCoroutine(this.SlideTo(position, 0.2f));
            RuleSystem.Instance.RemoveUnit(this);
            Init(position);
            RuleSystem.Instance.RegisterUnit(this);
        }
    }

    public static event Action<EnemyUnit> OnEnemyDestroyed;

    private void Awake()
    {
        _unitType = UnitType.Enemy;

        if (_unitData != null)
        {
            ApplyData(_unitData);
        }
        else
        {
            CurrentHp = _maxHp;
        }
    }

    private void ApplyData(EnemyUnitData data)
    {
        if (data == null) return;

        _maxHp = Mathf.Max(1, data.maxHp);
        _attackPower = Mathf.Max(0, data.attackPower);
        CurrentHp = _maxHp;
        IsDefeated = false;

        if (_unitSpriteRenderer == null)
        {
            _unitSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (_unitSpriteRenderer != null && data.unitSprite != null)
        {
            _unitSpriteRenderer.sprite = data.unitSprite;
            _unitSpriteRenderer.transform.localScale = Vector3.one;

            Vector2 spriteSize = _unitSpriteRenderer.sprite.bounds.size;
            float maxBound = Mathf.Max(spriteSize.x, spriteSize.y);

            if (maxBound > 0)
            {
                float scale = 1f / maxBound;
                _unitSpriteRenderer.transform.localScale = new Vector3(scale * 0.9f, scale * 0.9f, 1f);
            }
        }

        UpdateStatusText();
    }

    public override void Init(Vector2Int position)
    {
        base.Init(position);
        UpdateStatusText();
    }

    /// <summary>
    /// スキルダメージを受ける処理
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (IsDefeated) return;

        CurrentHp -= damage;
        UpdateStatusText();

        Debug.Log($"敵が {damage} ダメージを受けた。残りHP: {CurrentHp}");

        if (CurrentHp <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// 囲碁のルール（4方向囲み）によって破壊される処理。
    /// 判定（盤面からの除去・勝敗判定）は即座に行い、見た目だけを演出として後から追いかける。
    /// </summary>
    /// <param name="closingPos">最後に塞いだ駒の位置（その辺を最後に光らせる）。不明なら null。</param>
    public void Captured(Vector2Int? closingPos = null)
    {
        if (IsDefeated) return;

        Debug.Log("敵が四方を囲まれて破壊された！");

        bool isLast = IsLastRemainingEnemy();
        List<Vector2Int> edgeOrder = BuildCaptureEdgeOrder(closingPos);

        IsDefeated = true;
        OnEnemyDestroyed?.Invoke(this);

        StartCoroutine(CaptureSequence(edgeOrder, isLast));
    }

    private bool IsLastRemainingEnemy()
    {
        foreach (var other in FindObjectsOfType<EnemyUnit>())
        {
            if (other != this && !other.IsDefeated) return false;
        }
        return true;
    }

    private static readonly Vector2Int[] EdgeDirections =
    {
        Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
    };

    /// <summary>
    /// 光らせる辺の順番。最後に塞いだ駒の辺を最後に置き、「閉じた」瞬間に見せる。
    /// </summary>
    private List<Vector2Int> BuildCaptureEdgeOrder(Vector2Int? closingPos)
    {
        var order = new List<Vector2Int>(EdgeDirections);
        if (closingPos.HasValue)
        {
            Vector2Int closingDir = closingPos.Value - GridPosition;
            if (order.Remove(closingDir)) order.Add(closingDir);
        }
        return order;
    }

    private IEnumerator CaptureSequence(List<Vector2Int> edgeOrder, bool isLast)
    {
        FeelSettings fs = FeelSettings.Current;
        var spawned = new List<SpriteRenderer>();

        if (_statusATKText != null) _statusATKText.gameObject.SetActive(false);
        if (_statusHPText != null) _statusHPText.gameObject.SetActive(false);

        Transform body = _unitSpriteRenderer != null ? _unitSpriteRenderer.transform : transform;
        Vector3 baseScale = body.localScale;
        Vector3 basePos = body.localPosition;
        Vector3 center = new Vector3(GridPosition.x, GridPosition.y, 0f);

        // 1. 塞いだ辺を1本ずつ光らせる（ギュッ）
        var edges = new List<SpriteRenderer>();
        foreach (Vector2Int dir in edgeOrder)
        {
            SpriteRenderer edge = CreateOverlay("CaptureEdge", 50);
            edge.transform.position = center + new Vector3(dir.x, dir.y, 0f) * 0.5f;
            edge.transform.localScale = dir.x == 0
                ? new Vector3(1f, fs.captureEdgeThickness, 1f)
                : new Vector3(fs.captureEdgeThickness, 1f, 1f);
            edge.color = fs.captureEdgeColor;
            edges.Add(edge);
            spawned.Add(edge);

            // その辺を塞いでいる駒が敵へ踏み込む（壁の辺は光だけ）
            AllyUnit closer = RuleSystem.Instance != null
                ? RuleSystem.Instance.GetUnitAt(GridPosition + dir) as AllyUnit : null;
            if (closer != null && fs.captureAllyBumpDistance > 0f)
                closer.StartCoroutine(closer.BumpAttack(center, fs.captureAllyBumpDistance, fs.captureAllyBumpDuration));

            yield return new WaitForSecondsRealtime(fs.captureEdgeInterval);
        }
        yield return new WaitForSecondsRealtime(fs.captureEdgeHold);

        // 2. 止め：盤面全体を止め、敵を瞬時に潰して震わせる
        float stop = fs.captureHitStop * (isLast ? fs.lastEnemyHitStopMultiplier : 1f);
        HitStop.Request(stop);
        PlayCaptureSound(fs.captureImpactSound);

        // 白フラッシュは枠ごと覆うが、敵本体はその上に出す（潰れたポーズを白地に浮かせる）
        SpriteRenderer flash = CreateOverlay("CaptureFlash", 40);
        if (_unitSpriteRenderer != null) _unitSpriteRenderer.sortingOrder += 45;
        flash.transform.position = center;
        flash.transform.localScale = Vector3.one * 0.95f;
        flash.color = new Color(1f, 1f, 1f, fs.captureFlashAlpha);
        spawned.Add(flash);

        Vector3 squashed = new Vector3(baseScale.x * fs.captureSquashScale.x,
                                       baseScale.y * fs.captureSquashScale.y, baseScale.z);
        body.localScale = squashed;

        float elapsed = 0f;
        while (elapsed < stop)
        {
            float falloff = 1f - elapsed / stop; // 大→小に収束
            Vector2 jitter = UnityEngine.Random.insideUnitCircle.normalized * fs.captureShakeAmplitude * falloff;
            body.localPosition = basePos + new Vector3(jitter.x, jitter.y, 0f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        body.localPosition = basePos;

        // 3. 弾け（パッ）：本体以外（カードの枠など）は即座に消す。残ると「まだいる」ように見える
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr != _unitSpriteRenderer) sr.enabled = false;
        }
        PlayCaptureSound(fs.capturePopSound);
        if (dieEffectPrefab != null)
        {
            GameObject effect = Instantiate(dieEffectPrefab, center, Quaternion.identity);
            effect.transform.localScale *= fs.captureEffectScale;
            Destroy(effect, 1.0f);
        }
        if (CameraShake.Instance != null)
        {
            float m = isLast ? fs.lastEnemyShakeMultiplier : 1f;
            CameraShake.Instance.Shake(fs.captureCameraShakeDuration * m, fs.captureCameraShakeMagnitude * m);
        }

        float fadeTotal = Mathf.Max(fs.capturePopDuration, fs.captureEdgeFade);
        Vector3 popped = baseScale * fs.capturePopScale;
        Color bodyColor = _unitSpriteRenderer != null ? _unitSpriteRenderer.color : Color.white;
        elapsed = 0f;
        while (elapsed < fadeTotal)
        {
            elapsed += Time.unscaledDeltaTime;

            float p = fs.capturePopDuration > 0f ? Mathf.Clamp01(elapsed / fs.capturePopDuration) : 1f;
            body.localScale = Vector3.Lerp(squashed, popped, 1f - (1f - p) * (1f - p));
            if (_unitSpriteRenderer != null)
                _unitSpriteRenderer.color = new Color(bodyColor.r, bodyColor.g, bodyColor.b, bodyColor.a * (1f - p));
            flash.color = new Color(1f, 1f, 1f, fs.captureFlashAlpha * (1f - p));

            float e = fs.captureEdgeFade > 0f ? Mathf.Clamp01(elapsed / fs.captureEdgeFade) : 1f;
            foreach (var edge in edges)
            {
                Color c = fs.captureEdgeColor;
                edge.color = new Color(c.r, c.g, c.b, c.a * (1f - e));
            }
            yield return null;
        }

        foreach (var sr in spawned)
        {
            if (sr != null) Destroy(sr.gameObject);
        }
        Destroy(gameObject);
    }

    /// <summary>
    /// 敵ターンで攻撃する瞬間の動き：瞬時に膨らんで縮む（構えは1フレーム目で大きく）。
    /// </summary>
    public void PlayAttackEffect()
    {
        if (IsDefeated || !isActiveAndEnabled) return;
        StartCoroutine(AttackPunch());
    }

    private IEnumerator AttackPunch()
    {
        Transform body = _unitSpriteRenderer != null ? _unitSpriteRenderer.transform : transform;
        Vector3 baseScale = body.localScale;
        const float peak = 1.3f;
        const float duration = 0.15f;

        body.localScale = baseScale * peak;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            body.localScale = Vector3.Lerp(baseScale * peak, baseScale, elapsed / duration);
            yield return null;
        }
        body.localScale = baseScale;
    }

    private void PlayCaptureSound(AudioClip clip)
    {
        // キューを通さず即座に鳴らす（映像と音をずらさない）
        if (clip != null && SoundManager.Instance != null) SoundManager.Instance.PlayClip(clip);
    }

    private static Sprite _whiteSprite;

    private SpriteRenderer CreateOverlay(string objectName, int sortingOffset)
    {
        if (_whiteSprite == null)
        {
            var tex = new Texture2D(4, 4);
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        var go = new GameObject(objectName);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _whiteSprite;
        if (_unitSpriteRenderer != null)
        {
            sr.sharedMaterial = _unitSpriteRenderer.sharedMaterial;
            sr.sortingLayerID = _unitSpriteRenderer.sortingLayerID;
            sr.sortingOrder = _unitSpriteRenderer.sortingOrder + sortingOffset;
        }
        return sr;
    }

    private void Die()
    {
        if (IsDefeated) return;

        if (IsLastRemainingEnemy())
        {
            // 最後の1体はダメージ撃破でも止めを入れる
            FeelSettings fs = FeelSettings.Current;
            HitStop.Request(fs.captureHitStop * fs.lastEnemyHitStopMultiplier);
            if (CameraShake.Instance != null)
                CameraShake.Instance.Shake(fs.captureCameraShakeDuration * fs.lastEnemyShakeMultiplier,
                                           fs.captureCameraShakeMagnitude * fs.lastEnemyShakeMultiplier);
        }

        IsDefeated = true;

        // 破壊イベントを発行（盤面からの登録解除や勝敗判定などに使う）
        if (dieEffectPrefab != null)
        {
            Vector3Int effectPos = new Vector3Int(this.GridPosition.x, this.GridPosition.y, 0);
            // 敵の座標（targetEnemy.transform.position）にエフェクトを生成
            GameObject effect = Instantiate(dieEffectPrefab, effectPos, Quaternion.identity);

            Destroy(effect, 1.0f); 
        }
        OnEnemyDestroyed?.Invoke(this);
        Destroy(gameObject);
    }

    private void UpdateStatusText()
    {
        SetStatusNumber(_statusATKText, _attackPower, ref _atkBaseFontSize);
        SetStatusNumber(_statusHPText, CurrentHp, ref _hpBaseFontSize);
    }

    // 二桁以上のときの文字サイズの倍率。枠の幅(約0.49マス)に「99」が収まる大きさ
    private const float MultiDigitFontScale = 0.85f;
    private float _atkBaseFontSize = -1f;
    private float _hpBaseFontSize = -1f;

    /// <summary>
    /// 数字を表示する。二桁以上は枠に収まるよう少し縮める（一桁はプレハブの大きさのまま）。
    /// </summary>
    private static void SetStatusNumber(TextMeshPro label, int value, ref float baseFontSize)
    {
        if (label == null) return;
        if (baseFontSize < 0f) baseFontSize = label.fontSize;

        string text = value.ToString();
        label.text = text;
        label.fontSize = text.Length >= 2 ? baseFontSize * MultiDigitFontScale : baseFontSize;
    }
}
