using UnityEngine;

/// <summary>
/// 手触り（演出のタイミング・強さ）の調整値。
/// Resources/FeelSettings.asset を Play 中に Inspector で書き換えると即反映される。
/// アセットが無い場合は、このクラスの初期値で動く。
/// </summary>
[CreateAssetMenu(fileName = "FeelSettings", menuName = "IGOtower/Feel Settings")]
public class FeelSettings : ScriptableObject
{
    [Header("囲み破壊：塞いだ辺の光")]
    [Tooltip("塞いだ辺を1本ずつ光らせる間隔（秒）")]
    public float captureEdgeInterval = 0.06f;
    [Tooltip("全辺が光ってから止めに入るまで（秒）")]
    public float captureEdgeHold = 0.06f;
    [Tooltip("辺の光が消えるまで（秒）")]
    public float captureEdgeFade = 0.25f;
    public Color captureEdgeColor = new Color(1f, 0.85f, 0.25f, 1f);
    [Tooltip("辺の太さ（マス=1）")]
    public float captureEdgeThickness = 0.18f;

    [Header("囲み破壊：囲んだ駒の踏み込み")]
    [Tooltip("辺が光るのと同時に、その辺の駒が敵へ踏み込む距離（マス=1）")]
    public float captureAllyBumpDistance = 0.25f;
    [Tooltip("踏み込んで戻るまで（秒）")]
    public float captureAllyBumpDuration = 0.14f;

    [Header("囲み破壊：ヒットストップ")]
    [Tooltip("盤面全体を止める時間（秒）")]
    public float captureHitStop = 0.18f;
    [Tooltip("最後の1体のときのヒットストップ倍率")]
    public float lastEnemyHitStopMultiplier = 2.0f;
    [Tooltip("止め中に敵を震わせる振幅（マス=1）。大→小に収束する")]
    public float captureShakeAmplitude = 0.08f;

    [Header("囲み破壊：潰し→弾け")]
    [Tooltip("潰したときの拡大率（x=横, y=縦）")]
    public Vector2 captureSquashScale = new Vector2(1.45f, 0.5f);
    [Tooltip("潰した形から弾けて消えるまで（秒）")]
    public float capturePopDuration = 0.15f;
    [Tooltip("弾けるときの最大拡大率")]
    public float capturePopScale = 1.5f;
    [Tooltip("撃破エフェクトの大きさ倍率")]
    public float captureEffectScale = 1.6f;
    [Tooltip("マスの白フラッシュの最大不透明度（敵の下に敷くので、敵のシルエットが浮き上がる）")]
    public float captureFlashAlpha = 0.85f;

    [Header("囲み破壊：画面振動")]
    public float captureCameraShakeDuration = 0.18f;
    public float captureCameraShakeMagnitude = 0.12f;
    [Tooltip("最後の1体のときの画面振動の倍率")]
    public float lastEnemyShakeMultiplier = 1.8f;

    [Header("囲み破壊：効果音")]
    [Tooltip("止めの瞬間に鳴らす音（アタック強め・残響ほどほどの音が向く）")]
    public AudioClip captureImpactSound;
    [Tooltip("弾ける瞬間に鳴らす音")]
    public AudioClip capturePopSound;

    [Header("ターン終了時スキル")]
    [Tooltip("ターン終了時スキルを1体発動してから次の1体までの間隔（秒）。誰が何をしたか目で追えるようにする")]
    public float turnEndSkillInterval = 0.3f;
    [Tooltip("ターン終了時スキルの発動前に待つ時間（秒）")]
    public float turnEndSkillLeadIn = 0.1f;

    [Header("効果音")]
    [Tooltip("同じ効果音をこの秒数以内に重ねて鳴らさない（同時ヒットで音が割れないように）")]
    public float sameSeMinInterval = 0.05f;

    [Header("テンポ")]
    [Tooltip("ステージ開始からプレイヤーターンまで（秒）")]
    public float battleStartDelay = 0.2f;
    [Tooltip("「YOUR TURN」カットインの表示時間（秒）。アニメーション(2秒)を速めて合わせる")]
    public float turnCutInDuration = 0.7f;
    [Tooltip("敵ターン開始から最初の攻撃まで（秒）")]
    public float enemyTurnLeadIn = 0.25f;
    [Tooltip("敵1体の攻撃から次の敵まで（秒）。攻撃力0の敵は待たない")]
    public float enemyAttackInterval = 0.25f;
    [Tooltip("シーン切り替えのフェードアウト・フェードインそれぞれの時間（秒）")]
    public float sceneFadeDuration = 0.25f;

    [Header("敵の攻撃：ダメージの数字")]
    [Tooltip("数字のフォント（ttf）。空なら耐久表示と同じフォント")]
    public Font damageNumberFont;
    [Tooltip("数字の大きさ（1920x1080 基準）")]
    public float damageNumberFontSize = 90f;
    public Color damageNumberColor = new Color(1f, 0.32f, 0.25f, 1f);
    [Tooltip("数字のフチの太さ（0〜1）")]
    public float damageNumberOutlineWidth = 0.25f;
    public Color damageNumberOutlineColor = new Color(0.15f, 0.02f, 0.05f, 1f);
    [Tooltip("攻撃した敵から、数字をどれだけ上に出すか（マス=1）")]
    public float damageNumberOffsetY = 0.95f;
    [Tooltip("数字が出るときに弾ける時間（秒）")]
    public float damageNumberPopDuration = 0.15f;
    [Tooltip("数字が出るときの最大拡大率")]
    public float damageNumberPopScale = 1.35f;
    [Tooltip("全敵の行動が終わってから、数字が飛び始めるまで（秒）")]
    public float damageNumberHoldBeforeFly = 0.2f;
    [Tooltip("数字が耐久表示まで飛ぶ時間（秒）")]
    public float damageNumberFlyDuration = 0.35f;
    [Tooltip("次の数字が飛び出すまでの間隔（秒）")]
    public float damageNumberFlyStagger = 0.1f;
    [Tooltip("飛ぶときの山なりの高さ（1920x1080 基準のピクセル）")]
    public float damageNumberArcHeight = 80f;
    [Tooltip("耐久表示に届くときの大きさ（倍率）")]
    public float damageNumberEndScale = 0.6f;

    [Header("敵の攻撃：耐久が減る瞬間")]
    [Tooltip("耐久表示が跳ねる大きさ（倍率）")]
    public float hpHitPunchScale = 1.25f;
    [Tooltip("耐久表示が跳ねて戻るまで（秒）")]
    public float hpHitDuration = 0.25f;
    [Tooltip("耐久が減った瞬間の文字の色")]
    public Color hpHitColor = new Color(1f, 0.35f, 0.3f, 1f);
    public float damageLandShakeDuration = 0.15f;
    public float damageLandShakeMagnitude = 0.08f;
    [Tooltip("数字が届いた瞬間に鳴らす音（空なら鳴らさない）")]
    public AudioClip damageLandSound;
    [Tooltip("最後の数字が届いてから、プレイヤーのターンに移るまで（秒）")]
    public float damageAfterLandDelay = 0.15f;

    [Header("タップの波紋（押せたことの確認）")]
    [Tooltip("波紋が広がって消えるまで（秒）")]
    public float tapEffectDuration = 0.35f;
    [Tooltip("波紋の最初の直径（1920x1080 基準のピクセル）")]
    public float tapEffectStartSize = 24f;
    [Tooltip("波紋の最後の直径（1920x1080 基準のピクセル）")]
    public float tapEffectEndSize = 110f;
    public Color tapEffectColor = new Color(0.75f, 0.95f, 1f, 0.9f);

    [Header("クリア")]
    [Tooltip("最後の敵を倒してからクリア画面を出すまで（秒・実時間）")]
    public float clearPanelDelay = 0.9f;

    private static FeelSettings _current;

    public static FeelSettings Current
    {
        get
        {
            if (_current == null)
            {
                _current = Resources.Load<FeelSettings>("FeelSettings");
                if (_current == null) _current = CreateInstance<FeelSettings>();
            }
            return _current;
        }
    }
}
