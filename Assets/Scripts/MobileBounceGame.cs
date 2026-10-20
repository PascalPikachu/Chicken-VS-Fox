using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[ExecuteAlways]
public class MobileBounceGame : MonoBehaviour
{
    [System.Serializable]
    public class FoxSpawnRegion
    {
        [Tooltip("从棋盘顶部开始编号，1 表示最上面一排。开局和回合补充均使用此范围。")]
        [Min(1)] public int firstRowFromTop = 1;
        [Min(1)] public int lastRowFromTop = 2;
        [Tooltip("开启后，生成区域随回合向下扩展；默认关闭。")]
        public bool expandOverTurns = false;
        [Min(1)] public int expansionEveryTurns = 3;
        [Tooltip("扩展后最深可到顶部数的第几排。")]
        [Min(1)] public int deepestRowFromTop = 5;
    }
    private const int TurnProgressMaxValue = 40;
    private const int EggSortingOrder = 300;

    [System.Serializable]
    public class FenceSettings
    {
        public Sprite sprite;
        public Color color = Color.white;
        [Tooltip("图片世界尺寸；任意轴为 0 时匹配碰撞箱该轴长度。图片不会改变碰撞箱。")]
        public Vector2 visualSize = new Vector2(0.35f, 0f);
        public Vector2 visualOffset;
        public bool flipX;
        [Tooltip("按可见图案等比缩放，长边匹配棋盘边界；关闭后才独立使用 Visual Size 的宽高。")]
        public bool preserveAspect = true;
        public int sortingOrder = 95;
    }

    [Header("战斗场景左右栅栏")]
    [Min(0.01f)] public float sideWallThickness = 0.25f;
    [Tooltip("图片留空时读取素材库 Left Fence / Right Fence。")]
    public FenceSettings leftFence = new FenceSettings();
    public FenceSettings rightFence = new FenceSettings { flipX = true };
    [Header("战斗场景上方栅栏")]
    [Min(0.01f)] public float topWallThickness = 0.25f;
    [Tooltip("仅旋转上方栅栏图片，不改变图片尺寸、纹理或碰撞箱。")]
    public float topFenceRotation = 90f;
    [Tooltip("根据素材可见宽高自动选择方向：上方横放，两侧竖放。关闭后上方使用 Top Fence Rotation。")]
    public bool autoOrientFences = true;
    [Header("上方栅栏遁地动画")]
    public bool animateTopFenceOnSpawn = true;
    [Tooltip("下沉和升起使用相同的世界单位每秒速度。")]
    [Min(0.01f)] public float topFenceSlideSpeed = 4f;
    [InspectorName("左右栅栏木桩尺寸倍率")]
    [Tooltip("1 为原尺寸；默认 0.7，使侧边木桩接近上方大小。等比缩放并重复铺满侧边，不影响碰撞箱。")]
    [Range(0.1f, 2f)] public float sideFenceArtworkScale = 0.7f;
    [InspectorName("侧边原图木桩数量")]
    [Tooltip("当前竖版素材有 10 个木桩。用于提取一个完整的重复单元；更换不同数量的图片后在这里调整。")]
    [Min(1)] public int sideFenceSourcePostCount = 10;
    [Tooltip("图片留空时读取素材库 Top Fence；默认宽度自动匹配棋盘。")]
    public FenceSettings topFence = new FenceSettings { visualSize = new Vector2(0f, 0.35f) };

    [Header("游戏区域")]
    [InspectorName("游戏背景图片")]
    [Tooltip("游戏最底层背景图片；未填写时使用 Visual Asset Library 的 Game Background。")]
    public Sprite gameBackgroundSprite;
    [InspectorName("游戏背景颜色")]
    public Color gameBackgroundColor = Color.white;
    [InspectorName("游戏背景尺寸")]
    public Vector2 gameBackgroundSize = new Vector2(12f, 22f);
    [InspectorName("游戏背景位置")]
    public Vector3 gameBackgroundPosition = new Vector3(0f, 0f, 5f);
    [InspectorName("游戏背景图层")]
    public int gameBackgroundSortingOrder = -1000;
    [InspectorName("棋盘半宽")]
    [SerializeField] private float boardHalfWidth = 5.35f;
    [InspectorName("玩家 Y")]
    [SerializeField] private float playerY = -8.45f;
    [InspectorName("玩家移动时间")]
    [Tooltip("每回合结束后，玩家移动到第一颗鸡蛋回收位置所用的时间。")]
    [Min(0f)]
    public float playerMoveDuration = 0.2f;
    [InspectorName("玩家初始生命")]
    [Min(0.25f)]
    public float startingLives = 5f;
    [InspectorName("玩家最大生命")]
    [Min(1f)]
    public float playerMaxHealth = 5f;

    [Header("血条布局")]
    [InspectorName("血条距所在格底边距离")]
    [Tooltip("所有狐狸、宝箱、回血药水和 Boss 的血条，距离其所在格子底边的世界单位距离。正数向下，负数向上。")]
    public float healthBarBottomEdgeOffset = 0.08f;

    [Header("回合进度条")]
    [Tooltip("固定为 40：每回合增加 1，达到 40 后停止。此数值不可修改。")]
    [SerializeField, HideInInspector]
    private int turnProgressMaxValue = TurnProgressMaxValue;
    [InspectorName("回合 Slider X 坐标")]
    public float turnProgressSliderX = 0f;
    [InspectorName("回合 Slider Y 坐标")]
    public float turnProgressSliderY = 7.25f;
    [InspectorName("回合 Slider Z 坐标")]
    public float turnProgressSliderZ = 0f;

    [Header("玩家生命爱心")]
    [InspectorName("显示爱心数量")]
    [Tooltip("玩家生命区域显示的爱心数量。默认 5 颗，每颗爱心支持显示小数生命。")]
    [Min(1)]
    public int playerHeartCount = 5;
    [InspectorName("爱心间距")]
    [Min(0.01f)]
    public float playerHeartSpacing = 0.48f;
    [InspectorName("爱心 X 坐标")]
    public float playerHeartX = -4.55f;
    [InspectorName("爱心 Y 坐标")]
    [Tooltip("生命爱心区域的世界坐标 Y。")]
    public float playerHeartY = -8.8f;
    [InspectorName("爱心 Z 坐标")]
    public float playerHeartZ = 0f;

    [Header("Canvas UI")]
    [InspectorName("Canvas UI 控制器")]
    public MobileBounceCanvasUI canvasUI;
    [Header("母鸡受击 Juice")]
    public bool playerHitJuiceEnabled = true;
    public Color playerHitFlashColor = new Color(1f, 0.15f, 0.15f, 1f);
    [Range(0f, 1f)] public float playerHitFlashStrength = 0.8f;
    [Min(0f)] public float playerHitJuiceDuration = 0.25f;
    [Min(0f)] public float playerHitShakeAmplitude = 0.06f;
    [Min(0f)] public float playerHitShakeFrequency = 26f;

    [Header("狐狸越界撞击 Juice 不含 Boss")]
    [Min(0f)] public float foxAttackRetreatDistance = 0.35f;
    [Min(0f)] public float foxAttackRetreatDuration = 0.14f;
    [Min(0f)] public float foxAttackDashDuration = 0.12f;
    [Min(0f)] public float foxAttackFadeDuration = 0.15f;
    public bool foxImpactScreenShakeEnabled = true;
    [Tooltip("每 1 点伤害的震屏幅度。0.5 点伤害使用一半幅度；每个攻击独立排队震动。")]
    [Min(0f)] public float foxImpactScreenShakeAmplitude = 0.045f;
    [Tooltip("单次震屏幅度上限，避免高伤害导致过强震动。")]
    [Min(0f)] public float playerImpactScreenShakeMaxAmplitude = 0.18f;
    [Min(0f)] public float foxImpactScreenShakeDuration = 0.16f;
    [Min(0f)] public float foxImpactScreenShakeFrequency = 30f;
    private readonly HashSet<GameObject> attackingFoxes = new HashSet<GameObject>();

    [Header("生物待机呼吸 脚底固定 仅视觉")]
    public bool creatureFloatEnabled = true;
    [Tooltip("身体顶部上下伸缩的世界距离；脚底固定，碰撞和血条不受影响。")]
    [Min(0f)] public float creatureFloatAmplitude = 0.06f;
    [Min(0f)] public float creatureFloatFrequency = 0.8f;
    [Header("狐狸低血量待机 仅视觉")]
    [InspectorName("低血量待机触发比例")]
    [Range(0f, 1f)] public float foxLowHealthIdleThreshold = 0.5f;
    [InspectorName("低血量待机幅度倍率")]
    [Range(0f, 1f)] public float foxLowHealthIdleAmplitudeMultiplier = 0.5f;
    [InspectorName("低血量待机速度倍率")]
    [Range(0f, 1f)] public float foxLowHealthIdleSpeedMultiplier = 0.65f;

    public bool IsFoxLowHealth(GameObject creature)
    {
        float ratio;
        if (creature.TryGetComponent<Brick>(out var normal)) ratio = normal.HealthRatio;
        else if (creature.TryGetComponent<ShooterEnemy>(out var shooter)) ratio = shooter.HealthRatio;
        else if (creature.TryGetComponent<DashEnemy>(out var dash)) ratio = dash.HealthRatio;
        else if (creature.TryGetComponent<TankEnemy>(out var tank)) ratio = tank.HealthRatio;
        else if (creature.TryGetComponent<BossEnemy>(out var boss)) ratio = boss.HealthRatio;
        else return false;
        return ratio > 0f && ratio < foxLowHealthIdleThreshold;
    }

    public bool CanFloatCreature(GameObject creature)
    {
        return Application.isPlaying && gameStarted && !gameOver && creatureFloatEnabled
            && !defeatedFoxes.Contains(creature) && !attackingFoxes.Contains(creature)
            && !diggingVisuals.ContainsKey(creature.transform);
    }

    public bool CanAnimateCompanions => Application.isPlaying && gameStarted && !gameOver;
    public bool IsBattleSceneVisible => Application.isPlaying && gameStarted;

    [Header("母鸡瞄准与发射 Juice 仅视觉")]
    [InspectorName("母鸡跟随瞄准转头")]
    public bool playerAimFacingEnabled = true;
    [InspectorName("母鸡转头角度阈值")]
    [Tooltip("相对正上方 Y 轴的偏转角度。中间区域保持上一次朝向。")]
    [Range(0f, 89f)] public float playerAimFacingAngle = 10f;
    [InspectorName("母鸡原始素材朝右")]
    [Tooltip("当前素材默认朝左时不勾选；更换成默认朝右的素材后勾选。")]
    public bool playerArtworkFacesRight;
    [InspectorName("启用瞄准与发射动画")]
    public bool playerAimJuiceEnabled = true;
    [InspectorName("瞄准放大倍率")]
    [Min(1f)] public float playerAimScale = 1.08f;
    [InspectorName("瞄准放大时间")]
    [Min(0f)] public float playerAimEnlargeDuration = 0.15f;
    [InspectorName("发射收缩倍率")]
    [Range(0.5f, 1f)] public float playerFireSquashScale = 0.92f;
    [InspectorName("发射收缩时间")]
    [Min(0f)] public float playerFireSquashDuration = 0.06f;
    [InspectorName("发射回弹时间")]
    [Min(0f)] public float playerFireReboundDuration = 0.3f;
    [InspectorName("发射回弹强度")]
    [Min(0f)] public float playerFireReboundAmount = 0.06f;
    [InspectorName("回弹左右晃动幅度")]
    [Min(0f)] public float playerFireSwayAmplitude = 0.06f;
    [InspectorName("回弹左右晃动频率")]
    [Min(0f)] public float playerFireSwayFrequency = 10f;

    public bool IsPlayerVisual(GameObject creature) => launcher != null && creature == launcher.gameObject;
    public bool IsPlayerAiming => CanAnimateCompanions && isAiming && !showingArtifactChoices
        && !showingArtifactTestMenu && !isLaunching && !isAdvancingTurn;

    [Header("跟随小鸡展示与待机 仅视觉")]
    [Tooltip("关闭后隐藏母鸡两侧的小鸡展示。")]
    public bool showSelectedEggDisplay = true;
    [Tooltip("统一展示图片覆盖项。填写后覆盖所有跟随小鸡；留空使用各小鸡 Companion Sprite 或素材库模板。不会改变卡片或发射鸡蛋。")]
    public Sprite selectedEggDisplaySprite;
    [Tooltip("右侧小鸡相对母鸡的位置。Y 表示脚底基准线，缩放不会使脚底悬空。")]
    public Vector3 selectedEggDisplayOffset = new Vector3(5.3f, -0.4f, 0f);
    [Tooltip("左侧小鸡相对母鸡的位置。Y 表示脚底基准线；与右侧设为相同值即可站在同一水平面。")]
    public Vector3 selectedEggDisplayLeftOffset = new Vector3(-5.3f, -0.4f, 0f);
    [HideInInspector] public int selectedEggDisplayRightCapacity = 5;
    [Tooltip("左侧小鸡沿 Y 轴镜像，也就是左右翻转，使其朝向母鸡。")]
    public bool selectedEggDisplayFlipLeft = true;
    [Tooltip("相邻小鸡外观边缘之间的空隙，单位为世界坐标。排列位置自动考虑各小鸡的实际尺寸。")]
    [Min(0f)] public float selectedEggDisplaySpacing = 0.8f;
    [Tooltip("所有跟随小鸡的统一大小倍率。X 控制宽度，Y 控制高度；乘以各小鸡 Companion Size。素材库的缩放只用于预览，不影响游戏尺寸。")]
    public Vector2 selectedEggDisplaySize = Vector2.one;
    [Tooltip("每往外排列一对小鸡，Display Size 的 X 和 Y 各减少多少。")]
    [Min(0f)] public float selectedEggDisplaySizeDecreasePerPair = 0.2f;
    [Tooltip("透视递减后的最小尺寸倍率，避免数量增加后变成零或负数。")]
    [Min(0.01f)] public float selectedEggDisplayMinimumSize = 0.1f;
    [Tooltip("所有小鸡的统一颜色倍率，与单独颜色及素材库颜色相乘。白色保留原色。")]
    public Color selectedEggDisplayColor = Color.white;
    [Tooltip("所有跟随小鸡的待机开关。关闭后身体静止，脚底位置和队列不变。")]
    public bool selectedEggIdleEnabled = true;
    [Tooltip("统一待机高度变化，世界单位。0 表示静止；单只小鸡仅在 Override Companion Idle 开启时使用独立幅度。")]
    [Min(0f)] public float selectedEggFloatAmplitude = 0.08f;
    [Tooltip("统一每秒呼吸次数。0 表示静止；单只小鸡仅在 Override Companion Idle 开启时使用独立速度。")]
    [Min(0f)] public float selectedEggFloatFrequency = 0.8f;
    public int selectedEggDisplaySortingOrder = 300;

    [Header("音频")]
    [InspectorName("音频控制器")]
    public MobileBounceAudio audio;

    [Header("开局默认数量")]
    [InspectorName("初始普通狐狸最少数量")]
    [Tooltip("游戏开始时，在上半区域随机生成的最少普通狐狸数量。")]
    [Min(0)]
    public int initialBrickCountMin = 3;
    [InspectorName("初始普通狐狸最多数量")]
    [Tooltip("游戏开始时，在上半区域随机生成的最多普通狐狸数量。")]
    [Min(0)]
    public int initialBrickCountMax = 4;
    [InspectorName("初始宝箱数量")]
    [Tooltip("游戏开始时额外生成的宝箱数量，主要用于测试。")]
    [Min(0)]
    public int initialChestCount = 1;
    [InspectorName("初始回血药水数量")]
    [Tooltip("游戏开始时额外生成的回血药水数量，主要用于测试。")]
    [Min(0)]
    public int initialHealthPotionCount = 1;
    [InspectorName("初始射击狐狸数量")]
    [Tooltip("游戏开始时生成的紫色射击狐狸数量。")]
    [Min(0)]
    public int initialShooterEnemyCount = 0;
    [InspectorName("初始冲刺狐狸数量")]
    [Tooltip("游戏开始时生成的绿色冲刺狐狸数量。")]
    [Min(0)]
    public int initialDashEnemyCount = 0;
    [InspectorName("初始高血量狐狸数量")]
    [Tooltip("游戏开始时生成的深蓝高血量狐狸数量。")]
    [Min(0)]
    public int initialTankEnemyCount = 0;

    [Header("鸡蛋")]
    [InspectorName("鸡蛋速度")]
    [SerializeField] private float ballSpeed = 9.5f;
    [InspectorName("鸡蛋半径")]
    [Tooltip("鸡蛋的半径；瞄准线预判宽度会自动使用这个数值的 2 倍。")]
    [Min(0.01f)] public float ballRadius = 0.16f;
    [InspectorName("鸡蛋回到底部渐隐时间")]
    [Tooltip("鸡蛋回到底部后淡出消失的秒数；设为 0 立即消失，不影响回合回收判定。")]
    [Min(0f)] public float eggReturnFadeDuration = 0.18f;
    [InspectorName("每回合发射数量")]
    [Tooltip("每回合发射的鸡蛋数量。")]
    [Range(1, 20)]
    public int ballsPerTurn = 3;
    [InspectorName("连续发射间隔")]
    [Tooltip("同一回合中两颗鸡蛋之间的发射间隔，单位为秒。")]
    [Min(0f)]
    public float ballLaunchInterval = 0.12f;
    [InspectorName("长时间未回收时间")]
    [Tooltip("一回合持续超过这个秒数后，场上的鸡蛋会开始自动加速。")]
    [Min(0f)]
    public float ballSpeedBoostDelay = 8f;
    [InspectorName("每次整体加速倍率")]
    [Tooltip("长时间未回收时，每次让整个游戏的时间速度乘以这个倍率。")]
    [Min(1f)]
    public float ballSpeedBoostMultiplier = 1.15f;
    [InspectorName("加速间隔")]
    [Tooltip("开始加速后，每隔多少秒再次加速。")]
    [Min(0.1f)]
    public float ballSpeedBoostInterval = 2f;
    [InspectorName("整体时间速度上限")]
    [Tooltip("自动加速时游戏整体时间速度不会超过这个值。")]
    [Min(1f)]
    public float gameTimeScaleMax = 4f;

    [Header("雷电鸡蛋")]
    [InspectorName("雷电影响范围")]
    [Tooltip("雷电鸡蛋命中狐狸后，在这个格子范围内寻找一只额外受击的狐狸。")]
    [Min(0.1f)]
    public float lightningRange = 2f;
    [InspectorName("雷电额外伤害倍率")]
    [Range(0f, 1f)]
    public float lightningDamageMultiplier = 0.25f;
    [InspectorName("闪电特效持续时间")]
    [Min(0.01f)]
    public float thunderArcDuration = 0.12f;
    [InspectorName("闪电特效翻转次数")]
    [Min(0)]
    public int thunderArcFlipCount = 4;

    [Header("铁蛋")]
    [InspectorName("铁蛋伤害倍率")]
    [Min(0f)]
    public float ironDamageMultiplier = 1f;

    [Header("太阳蛋")]
    [InspectorName("太阳蛋直接伤害倍率")]
    [Range(0f, 1f)]
    public float sunlightEggDamageMultiplier = 0.5f;
    [InspectorName("日光触发概率")]
    [Range(0f, 1f)]
    public float sunlightTriggerChance = 0.25f;
    [InspectorName("日光伤害倍率")]
    [Range(0f, 1f)]
    public float sunlightDamageMultiplier = 0.5f;
    [InspectorName("日光宽度")]
    [Min(0.1f)]
    public float sunlightWidth = 0.35f;
    [InspectorName("日光持续时间")]
    [Min(0.01f)]
    public float sunlightDuration = 0.18f;
    [InspectorName("日光展开时间")]
    [Min(0.01f)]
    public float sunlightGrowDuration = 0.1f;
    [InspectorName("日光闪烁速度")]
    [Min(0.1f)]
    public float sunlightFlashSpeed = 18f;

    [Header("宝宝蛋")]
    [InspectorName("宝宝蛋初始伤害倍率")]
    [Tooltip("宝宝蛋刚获得时的基础伤害倍率。0.5 代表 50%。")]
    [Range(0f, 2f)]
    public float babyEggBaseDamageMultiplier = 0.5f;
    [InspectorName("宝宝蛋每回合伤害增加")]
    [Tooltip("宝宝蛋每完成一回合增加的伤害倍率。0.03 代表增加 3%。")]
    [Range(0f, 1f)]
    public float babyEggDamageIncreasePerTurn = 0.03f;

    [Header("分裂鸡蛋")]
    [InspectorName("分裂蛋水平安全角度")]
    [Tooltip("分裂小蛋如果接近水平飞行，小于这个角度时会自动向上或向下扭转，避免一直横向反弹。")]
    [Range(1f, 45f)]
    public float splitEggHorizontalSafetyAngle = 10f;

    [Header("瞄准")]
    [InspectorName("射线起始颜色")]
    public Color aimLineStartColor = Color.white;
    [InspectorName("射线结束颜色")]
    public Color aimLineEndColor = new Color(1f, 1f, 1f, 0.15f);
    [InspectorName("轨迹预览长度")]
    [SerializeField] private float aimPreviewLength = 20f;
    [InspectorName("瞄准虚线长度")]
    [Min(0.01f)] public float aimDashLength = 0.24f;
    [InspectorName("瞄准虚线间隔")]
    [Min(0.01f)] public float aimDashGap = 0.16f;
    [InspectorName("瞄准线粗细")]
    [Tooltip("椭圆虚线的高度，使用世界单位；仅影响外观，不改变鸡蛋碰撞预判宽度。")]
    [Min(0.001f)] public float aimLineWidth = 0.055f;
    [InspectorName("瞄准虚线流动速度")]
    [Tooltip("每秒沿发射方向流动的世界距离，负数反向流动。")]
    public float aimDashFlowSpeed = 0.35f;
    public Shader aimDashedShader;
    private Material aimDashMaterial;
    private FixedAimDots fixedAimDots;
    [InspectorName("预览反弹次数")]
    [SerializeField] private int aimBounces = 2;

    [Header("网格与砖块")]
    [InspectorName("网格列数")]
    [Tooltip("游戏区域的列数。")]
    [Min(1)]
    public int gridColumns = 7;
    [InspectorName("网格行数")]
    [Tooltip("游戏区域的行数。")]
    [Min(1)]
    public int gridRows = 10;
    [InspectorName("场上敌人数量上限")]
    [Tooltip("每回合结束后，场上敌人达到这个数量时不再生成新的敌人。")]
    [Min(1)]
    public int maxEnemyCount = 8;
    [InspectorName("后期最低敌人数量比例")]
    [Tooltip("每回合补充后，场上至少保持当前敌人上限的这个比例。0.8 代表至少保持 80%。")]
    [Range(0f, 1f)]
    public float minimumEnemyCountRatio = 0.8f;
    [InspectorName("每个回合阶段敌人上限增加")]
    [Tooltip("难度阶段提升时，场上允许存在的敌人上限增加多少。")]
    [Min(0)]
    public int maxEnemyCountIncreasePerLevel = 1;
    [InspectorName("特殊狐狸上限每阶段增加")]
    [Tooltip("每提升一个难度阶段，射击、冲刺和高血量狐狸的数量上限各增加多少。")]
    [Min(0)]
    public int specialEnemyMaxCountIncreasePerLevel = 1;
    [InspectorName("特殊狐狸上限开始增加回合")]
    [Tooltip("从这个回合开始，特殊狐狸的数量上限才会逐步增加。")]
    [Min(1)]
    public int specialEnemyMaxCountIncreaseStartTurn = 14;
    [InspectorName("每回合基础补充比例")]
    [Tooltip("每回合先按当前最大敌人数量的这个比例补充敌人。0.5 代表补充 50%。")]
    [Range(0f, 1f)]
    public float refillEnemyRatio = 0.5f;
    [HideInInspector]
    public int refillEnemyCount = 2;
    [InspectorName("普通狐狸概率开始下降回合")]
    [Min(1)]
    public int normalFoxProbabilityStartTurn = 13;
    [InspectorName("普通狐狸每回合概率下降")]
    [Tooltip("旧版参数，当前使用从开始回合到目标回合的平滑曲线。")]
    [Range(0f, 1f)]
    [HideInInspector]
    public float normalFoxProbabilityDecreasePerTurn = 0.2f;
    [InspectorName("普通狐狸概率曲线结束回合")]
    [Tooltip("普通狐狸权重从 1.0 平滑下降到目标权重的结束回合。")]
    [Min(1)]
    public int normalFoxProbabilityTargetTurn = 30;
    [InspectorName("结束回合普通狐狸权重")]
    [Tooltip("到达目标回合时普通狐狸的生成权重。默认 0.05。")]
    [Range(0f, 1f)]
    public float normalFoxProbabilityAtTargetTurn = 0.05f;
    [InspectorName("普通狐狸最低概率权重")]
    [Range(0f, 1f)]
    public float normalFoxMinimumProbability = 0.05f;
    [InspectorName("普通狐狸数量限制开始回合")]
    [Min(1)]
    public int normalFoxCountLimitStartTurn = 30;
    [InspectorName("后期普通狐狸数量上限")]
    [Min(0)]
    public int lateGameNormalFoxMaxCount = 2;
    [InspectorName("高血量狐狸概率权重")]
    [Range(0f, 1f)]
    public float tankFoxSpawnProbability = 0.2f;
    [InspectorName("射击狐狸概率权重")]
    [Range(0f, 1f)]
    public float shooterFoxSpawnProbability = 0.2f;
    [InspectorName("挖洞狐狸概率权重")]
    [Range(0f, 1f)]
    public float diggingFoxSpawnProbability = 0.2f;

    [Header("Boss")]
    [InspectorName("Boss 开始回合")]
    [Tooltip("从这个回合开始生成一次中央 Boss。0 表示不自动生成。")]
    [Min(0)]
    public int bossStartTurn = 40;
    [InspectorName("Boss 生命倍率")]
    [Tooltip("相对于基础狐狸生命值的倍率。10 代表基础生命值的 1000%。")]
    [Min(0f)]
    public float bossHealthMultiplier = 10f;
    [InspectorName("Boss 最大生命值")]
    [Tooltip("Boss 的固定最大生命值。默认 1000 HP。")]
    [Min(1)]
    public int bossMaxHealth = 1000;
    [InspectorName("Boss 出现后玩家伤害倍率")]
    [Tooltip("Boss 出现后玩家鸡蛋基础伤害的倍率。0.65 代表降低到原来的 65%。")]
    [Range(0f, 1f)]
    public float bossPlayerDamageMultiplier = 0.65f;
    [InspectorName("Boss 占用格子数")]
    [Tooltip("Boss 在中央横向占用的连续格子数量。默认 3 格。")]
    [Min(1)]
    public int bossWidthCells = 3;
    [InspectorName("Boss 中央行")]
    [Tooltip("按从底部开始编号；-1 表示自动放在棋盘中央。")]
    public int bossSpawnRow = -1;
    [InspectorName("Boss 落地烟雾持续时间")]
    [Min(0.01f)]
    public float bossLandingEffectDuration = 0.45f;
    [Header("全局难度与棋盘 适用于所有狐狸")]
    [InspectorName("狐狸生命增长波次间隔")]
    [Tooltip("每完成这些波次，所有非 Boss 狐狸生命提高一次。")]
    [Min(1)] public int foxHealthIncreaseEveryWaves = 10;
    [InspectorName("狐狸每阶段生命增长比例")]
    [Tooltip("0.15 表示每阶段提高 15%，按阶段累乘。Boss 不受影响。")]
    [Min(0f)] public float foxHealthIncreaseRatio = 0.15f;
    [InspectorName("难度提升间隔回合")]
    [Tooltip("每完成多少回合提升一次敌人数量和补充数量。")]
    [Min(1)]
    public int difficultyIncreaseEveryTurns = 3;
    [InspectorName("补充敌人顶部行数")]
    [Tooltip("补充敌人只会出现在最上面的多少行。")]
    [Min(1)]
    [HideInInspector] public int refillTopRows = 3;
    [InspectorName("生成范围扩展间隔回合")]
    [Tooltip("每经过多少回合，敌人的生成范围向下扩展一排。")]
    [Min(1)]
    [HideInInspector] public int enemySpawnExpansionEveryTurns = 3;
    [InspectorName("生成范围最大行数")]
    [Tooltip("敌人生成区域总共最多占用多少排，不能超过这个数。")]
    [Range(0, 5)]
    [HideInInspector] public int maxEnemySpawnRows = 5;
    [InspectorName("底部保留行数")]
    [Tooltip("从底部开始保留多少行作为玩家区域，不生成砖块。")]
    [Range(0, 9)]
    public int reservedBottomRows = 3;
    [InspectorName("最低瞄准 Y")]
    [Tooltip("底部安全线的世界坐标 Y。红色提示线和网格底边都会使用此值；目标 Y 低于此值时不能发射。")]
    public float minimumAimY = -8.1f;
    [InspectorName("安全线对象")]
    public GameObject safetyLineObject;
    [InspectorName("安全线图层顺序")]
    [Tooltip("红色安全线的显示图层。鸡蛋和投掷物使用更高的图层，因此会显示在安全线之上。")]
    public int safetyLineSortingOrder = 90;
    [InspectorName("深色格子图片")]
    public Sprite darkCellSprite;
    [InspectorName("浅色格子图片")]
    public Sprite lightCellSprite;
    [Header("编辑模式素材库")]
    [InspectorName("关卡素材库")]
    [Tooltip("场景中的可编辑素材样例。运行时生成对象会读取这里的图片、颜色和缩放。")]
    public MobileBounceVisualLibrary visualLibrary;
    [Header("普通狐狸 生成与战斗")]
    [InspectorName("普通狐狸生成区域")]
    public FoxSpawnRegion normalFoxSpawnRegion = new FoxSpawnRegion();
    [InspectorName("砖块最大生命")]
    [Min(1)]
    public int brickMaxHealth = 50;
    [InspectorName("每次命中伤害")]
    [Min(1)]
    public int brickDamagePerHit = 10;
    [InspectorName("砖块碰撞扩展")]
    [Tooltip("狐狸碰撞箱在格子尺寸基础上向外扩展的距离，用于减少鸡蛋从狐狸缝隙穿过。")]
    [Min(0f)]
    public float brickColliderPadding = 0.06f;

    [Header("宝箱与神器")]
    [InspectorName("宝箱生成间隔回合")]
    [Tooltip("每完成多少回合，在上半区域的空格生成一个宝箱。")]
    [Min(1)]
    public int chestSpawnEveryTurns = 4;
    [InspectorName("宝箱最大生命")]
    [Min(1)]
    public int chestMaxHealth = 50;
    [InspectorName("宝箱每次命中伤害")]
    [Min(1)]
    public int chestDamagePerHit = 10;
    [InspectorName("已开启宝箱次数")]
    [Tooltip("本局游戏中玩家已经成功打开的宝箱数量，可用于后续神器概率设计。")]
    [Min(0)]
    public int openedChestCount;
    [InspectorName("宝箱生成起始排")]
    [Tooltip("按网格从顶部往下编号，默认从第 2 排开始。")]
    [Min(0)]
    public int chestSpawnFirstRow = 2;
    [InspectorName("宝箱生成结束排")]
    [Tooltip("按网格从顶部往下编号，默认到第 6 排结束。")]
    [Min(0)]
    public int chestSpawnLastRow = 6;
    [InspectorName("开箱后神器选择延迟")]
    [Tooltip("宝箱打开动画结束后，等待多少秒再显示神器三选一。")]
    [Min(0f)]
    public float chestArtifactChoiceDelay = 0.5f;
    [Header("鸟巢受击与破碎 Juice")]
    [Min(0f)] public float nestShakeMinAmplitude = 0.025f;
    [Min(0f)] public float nestShakeMaxAmplitude = 0.12f;
    [Min(0f)] public float nestShakeDuration = 0.18f;
    [Min(0f)] public float nestShakeFrequency = 28f;
    [Min(0.01f)] public float nestBreakDuration = 0.45f;
    [Min(0f)] public float nestBreakDistance = 0.65f;
    [Range(0f, 0.3f)] public float nestCrackWidth = 0.08f;
    [Min(1)] public int nestCrackSegments = 5;
    public Shader nestFractureShader;
    [Header("回血药水")]
    [InspectorName("回血触发生命阈值")]
    [Tooltip("玩家生命低于此数值时，回合结束有概率生成回血药水。")]
    [Min(0f)]
    public float healthPotionTriggerHealth = 4f;
    [InspectorName("生命低于 4 时生成概率")]
    [Range(0f, 1f)]
    public float healthPotionChanceBelow4 = 0.2f;
    [InspectorName("生命低于 3 时生成概率")]
    [Range(0f, 1f)]
    public float healthPotionChanceBelow3 = 0.4f;
    [InspectorName("生命低于 2 时生成概率")]
    [Range(0f, 1f)]
    public float healthPotionChanceBelow2 = 0.6f;
    [InspectorName("回血药水每次命中伤害")]
    [Min(1)]
    public int healthPotionDamagePerHit = 10;
    [InspectorName("回血药水恢复生命")]
    [Min(0f)]
    public float healthPotionRestoreAmount = 1f;
    [InspectorName("敌人移动时间")]
    [Tooltip("敌人每回合向下移动一格所用的时间。")]
    [Min(0f)]
    public float enemyMoveDuration = 0.3f;
    [InspectorName("敌人跳跃高度")]
    [Tooltip("敌人跳过宝箱时向上跳起的高度。")]
    [Min(0f)]
    public float enemyJumpHeight = 0.65f;
    [InspectorName("敌人生成动画时间")]
    [Tooltip("敌人从小变大出现所用的时间。")]
    [Min(0f)]
    public float enemySpawnDuration = 0.25f;
    [InspectorName("狐狸压扁动画时间")]
    [Min(0f)]
    public float enemyDeathSquashDuration = 0.18f;
    [InspectorName("狐狸尸体缩小时间")]
    [Min(0f)]
    public float enemyDeathShrinkDuration = 0.22f;
    [Header("狐狸死亡击飞")]
    [InspectorName("击飞初速度")]
    [Min(0f)] public float foxDeathFlySpeed = 12f;
    [InspectorName("击飞加速度")]
    [Min(0f)] public float foxDeathFlyAcceleration = 4f;
    [InspectorName("击飞旋转速度")]
    public float foxDeathSpinSpeed = 1000f;
    [InspectorName("击飞最长保留时间")]
    [Min(0.1f)] public float foxDeathMaxFlightTime = 4f;
    [InspectorName("击飞渐隐开始时间")]
    [Min(0f)] public float foxDeathFadeDelay = 0.12f;
    [InspectorName("击飞渐隐持续时间")]
    [Tooltip("设为 0 时关闭渐隐，保留原来的飞出屏幕后移除。")]
    [Min(0f)] public float foxDeathFadeDuration = 0.4f;
    private readonly Dictionary<GameObject, Vector2> foxImpactDirections = new Dictionary<GameObject, Vector2>();
    [Header("狐狸燃烧死亡 仅视觉")]
    [InspectorName("蓝色方块消散时间")]
    [Min(0.01f)] public float foxBurnDissolveDuration = 1.1f;
    [InspectorName("蓝色方块大小")]
    [Min(0.025f)] public float foxBurnBlockSize = 0.09f;
    [InspectorName("蓝色方块上升速度")]
    [Min(0f)] public float foxBurnBlockRiseSpeed = 0.65f;
    [InspectorName("蓝色方块横向飘散")]
    [Min(0f)] public float foxBurnBlockSpread = 0.2f;
    [InspectorName("消散方块颜色")]
    public Color foxBurnBlockColor = new Color(0.25f, 0.65f, 1f, 1f);
    [Header("狐狸灼烧状态滤镜 仅精灵图")]
    [InspectorName("灼烧彩虹循环颜色")]
    public Color[] foxBurnRainbowColors =
    {
        Color.red, new Color(1f, 0.5f, 0f), Color.yellow, Color.green,
        Color.blue, new Color(0.3f, 0f, 0.7f), new Color(0.65f, 0.15f, 1f)
    };
    [InspectorName("灼烧彩虹完整周期")]
    [Tooltip("七种颜色完整循环一次所需的秒数。")]
    [Min(0.1f)] public float foxBurnRainbowPeriod = 2.8f;
    [InspectorName("彩虹颜色平滑过渡")]
    public bool foxBurnRainbowSmooth = true;
    [InspectorName("灼烧滤镜强度")]
    [Range(0f, 1f)] public float foxBurnTintStrength = 0.75f;

    public Color GetFoxBurnRainbowColor(float elapsed)
    {
        if (foxBurnRainbowColors == null || foxBurnRainbowColors.Length == 0) return Color.white;
        float step = Mathf.Repeat(elapsed / Mathf.Max(0.1f, foxBurnRainbowPeriod), 1f) * foxBurnRainbowColors.Length;
        int index = Mathf.FloorToInt(step);
        Color current = foxBurnRainbowColors[index];
        return foxBurnRainbowSmooth ? Color.Lerp(current,
            foxBurnRainbowColors[(index + 1) % foxBurnRainbowColors.Length], step - index) : current;
    }
    private GameObject burningDamageTarget;

    private void RecordFoxImpact(GameObject target, Vector2 direction)
    {
        if (target != null && IsFox(target) && direction.sqrMagnitude > 0.001f)
            foxImpactDirections[target] = direction.normalized;
    }
    [InspectorName("狐狸受击恢复等待")]
    [Tooltip("受击动画完成后，保持变形这么久再开始恢复。")]
    [Min(0f)]
    public float enemyHitRecoveryDelay = 0.04f;
    [Header("狐狸受击深红闪烁")]
    [Min(0f)] public float foxHitFlashDuration = 0.12f;
    public Color foxHitFlashColor = new Color(0.55f, 0.025f, 0.025f, 1f);
    [Range(0f, 1f)] public float foxHitFlashStrength = 0.85f;
    [InspectorName("狐狸受击恢复时间")]
    [Tooltip("狐狸从受击变形恢复到原始比例所用的时间。")]
    [Min(0.01f)]
    public float enemyHitRecoveryDuration = 0.1f;

    [Header("紫色射击敌人")]
    [InspectorName("射击狐狸生成区域")]
    public FoxSpawnRegion shooterFoxSpawnRegion = new FoxSpawnRegion();
    [InspectorName("射击敌人数量上限")]
    [Tooltip("场上最多同时存在的紫色射击敌人数。")]
    [Min(0)]
    public int shooterEnemyMaxCount = 3;
    [InspectorName("射击狐狸开始回合")]
    [Min(0)]
    public int shooterEnemyStartTurn = 8;
    [InspectorName("射击允许的底部排数")]
    [Tooltip("射击狐狸只有位于从底部数的这些排数内才会投掷。")]
    [Min(1)]
    public int shooterFireBottomRows = 4;
    [InspectorName("射击狐狸生命倍率")]
    [Tooltip("按基础狐狸生命值计算，例如 0.6 代表 60%。")]
    [Min(0f)]
    public float shooterEnemyHealthMultiplier = 1f;
    [InspectorName("射击敌人子弹伤害")]
    [Tooltip("紫色敌人子弹命中玩家造成的生命损失。")]
    [Min(0.01f)]
    public float shooterProjectileDamage = 0.5f;
    [InspectorName("射击敌人子弹速度")]
    [Min(0.1f)]
    public float shooterProjectileSpeed = 18f;
    [InspectorName("射击投射物重力")]
    [Tooltip("当前贝塞尔曲线模式不使用物理重力，保留此参数以兼容旧场景数据。")]
    [Min(0f)]
    public float shooterProjectileGravity = 1.6f;
    [InspectorName("射击投射物贝塞尔曲线高度")]
    [Tooltip("投射物曲线控制点相对起点和终点连线的向上高度。数值越小，路线越平。")]
    [Min(0f)]
    public float shooterProjectileArcLift = 0.8f;
    [InspectorName("射击投射物飞行最小缩放")]
    [Tooltip("投射物上升到高处时缩小到原尺寸的比例。")]
    [Range(0.1f, 1f)]
    public float shooterProjectileMinScale = 0.65f;
    [InspectorName("射击投射物飞行最大缩放")]
    [Tooltip("投射物下落接近玩家时的最大尺寸。")]
    [Range(1f, 2f)]
    public float shooterProjectileMaxScale = 1.4f;
    [InspectorName("射击投射物飞行时间倍率")]
    [Tooltip("数值越大，投掷物沿贝塞尔曲线移动得越慢。")]
    [Min(0.1f)]
    public float shooterProjectileFlightDurationMultiplier = 2f;
    [InspectorName("射击投射物旋转速度")]
    [Tooltip("玩家在右侧时顺时针旋转，玩家在左侧时逆时针旋转。")]
    [Min(0f)]
    public float shooterProjectileSpinSpeed = 360f;
    [InspectorName("射击投射物图层顺序")]
    [Tooltip("投射物的显示图层，数值越大越靠上。")]
    public int shooterProjectileSortingOrder = 500;

    [Header("绿色冲刺敌人")]
    [InspectorName("挖洞狐狸生成区域")]
    public FoxSpawnRegion diggingFoxSpawnRegion = new FoxSpawnRegion();
    [InspectorName("冲刺敌人数量上限")]
    [Tooltip("场上最多同时存在的绿色冲刺敌人数。")]
    [Min(0)]
    public int dashEnemyMaxCount = 2;
    [InspectorName("冲刺狐狸开始回合")]
    [Min(0)]
    public int dashEnemyStartTurn = 12;
    [InspectorName("冲刺狐狸生命倍率")]
    [Tooltip("按基础狐狸生命值计算，例如 1 代表 100%。")]
    [Min(0f)]
    public float dashEnemyHealthMultiplier = 1f;
    [InspectorName("挖洞造型图层顺序")]
    [Tooltip("挖洞移动时使用的图层顺序，会暂时低于其他狐狸。")]
    public int diggingVisualSortingOrder = 20;
    [InspectorName("挖洞造型翻转间隔")]
    [Tooltip("挖洞造型左右翻转的时间间隔。")]
    [Min(0.01f)]
    public float diggingVisualFlipInterval = 0.2f;

    [Header("深蓝高血量敌人")]
    [InspectorName("高血量狐狸生成区域")]
    public FoxSpawnRegion tankFoxSpawnRegion = new FoxSpawnRegion();
    [InspectorName("高血量敌人数量上限")]
    [Tooltip("场上最多同时存在的深蓝高血量敌人数。")]
    [Min(0)]
    public int tankEnemyMaxCount = 2;
    [InspectorName("高血量狐狸开始回合")]
    [Min(0)]
    public int tankEnemyStartTurn = 4;
    [InspectorName("高血量狐狸生命倍率")]
    [Tooltip("按基础狐狸生命值计算，例如 2 代表 200%。")]
    [Min(0f)]
    public float tankEnemyHealthMultiplier = 2f;

    private Camera mainCamera;
    private Transform launcher;
    private Collider2D launcherCollider;
    private LineRenderer aimLine;
    private GameObject minimumAimGuide;
    private bool isLaunching;
    private float currentLives;
    private bool gameOver;
    private bool gameWon;
    private bool bossHasSpawnedThisGame;
    private bool bossDamageReductionActive;
    private bool bossVictoryPending;
    private float activeTurnTime;
    private float nextSpeedBoostTime;
    private readonly List<GameObject> aimSegments = new List<GameObject>();
    private readonly List<SpriteRenderer> aimSegmentRenderers = new List<SpriteRenderer>();
    private readonly List<Ball> activeBalls = new List<Ball>();
    private float launcherX;
    private bool isAiming;
    private bool isAdvancingTurn;
    private bool artifactTestHotkeyHeld;
    private int returnedBalls;
    private float firstReturnedX;
    private int activeEnemyProjectiles;
    private int completedTurns;
    private readonly HashSet<GameObject> burningFoxes = new HashSet<GameObject>();
    private readonly Dictionary<GameObject, GameObject> burningFlames = new Dictionary<GameObject, GameObject>();
    private readonly Dictionary<Transform, Coroutine> foxHitAnimations = new Dictionary<Transform, Coroutine>();
    private readonly Dictionary<Transform, Vector3> foxHitBaseScales = new Dictionary<Transform, Vector3>();
    private readonly Dictionary<Transform, Vector3> foxHitBasePositions = new Dictionary<Transform, Vector3>();
    private readonly List<GameObject> defeatedFoxes = new List<GameObject>();
    private readonly HashSet<GameObject> bossSpawnClearingObjects = new HashSet<GameObject>();
    private readonly Dictionary<Transform, GameObject> diggingVisuals = new Dictionary<Transform, GameObject>();
    private readonly Dictionary<Transform, List<SpriteRenderer>> diggingHiddenRenderers = new Dictionary<Transform, List<SpriteRenderer>>();
    private readonly List<EggType> ownedSpecialEggs = new List<EggType>();
    private GameObject turnProgressSliderRoot;
    private Transform turnProgressFill;
    private Transform turnProgressHandle;
    private float turnProgressBarWidth;
    private GameObject playerHeartsRoot;
    private readonly List<Transform> playerHeartFills = new List<Transform>();
    private readonly List<SpriteRenderer> playerHeartFillRenderers = new List<SpriteRenderer>();
    private Sprite playerHeartFullSprite;
    private Sprite playerHeart75Sprite;
    private Sprite playerHeart50Sprite;
    private Sprite playerHeart25Sprite;
    private bool showingArtifactChoices;
    private bool showingArtifactTestMenu;
    private bool gameStarted;
    private float pausedTimeScaleBeforeArtifact = 1f;
    private readonly List<string> artifactChoices = new List<string>();
    private string selectedArtifactMessage;

    public enum EggType
    {
        Normal,
        Fire,
        Snow,
        Iron,
        Lightning,
        Sun,
        Baby,
        Split
    }

    private static readonly Color PlayerColor = new Color(0.25f, 0.85f, 1f);
    private static readonly Color BallColor = new Color(1f, 0.9f, 0.35f);
    private static readonly Color BrickColor = new Color(0.95f, 0.35f, 0.45f);

    private void Awake()
    {
        if (!Application.isPlaying)
            return;

        Time.timeScale = 1f;
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            mainCamera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
        }

        mainCamera.orthographic = true;
        mainCamera.orthographicSize = 10f;
        mainCamera.transform.position = new Vector3(0f, 0f, -10f);
        launcherX = 0f;
        EnsureGameBackground();
        playerMaxHealth = Mathf.Max(1f, playerMaxHealth);
        currentLives = Mathf.Clamp(startingLives, 0.25f, playerMaxHealth);
        if (canvasUI == null)
            canvasUI = GetComponent<MobileBounceCanvasUI>();
        if (audio == null)
            audio = GetComponent<MobileBounceAudio>();
        if (audio != null)
        {
            audio.Initialize();
            audio.PlayCombatMusic();
        }
        if (canvasUI != null)
        {
            canvasUI.Initialize();
            canvasUI.SetTestMenuCallback(OpenArtifactTestMenu);
            canvasUI.SetHealth(currentLives, playerMaxHealth);
            canvasUI.SetTurnProgress(completedTurns, TurnProgressMaxValue);
            canvasUI.SetBossTurnMarker(bossStartTurn);
            canvasUI.SetGameOverMessage(false, false);
        }
        gameOver = false;
        gameWon = false;
        bossHasSpawnedThisGame = false;
        bossDamageReductionActive = false;
        bossVictoryPending = false;
        openedChestCount = 0;

        CreateBoardWalls();
        CreateLauncher();
        CreateAimLine();
        CreateMinimumAimGuide();
        CreateGrid();
        StartCoroutine(CreateInitialFoxesWithFence());
        for (int i = 0; i < initialChestCount; i++)
            SpawnChestInUpperArea();
        for (int i = 0; i < initialHealthPotionCount; i++)
            SpawnHealthPotionIfNeeded(true);

        gameStarted = false;
        if (canvasUI != null)
            canvasUI.ShowStartScreen(BeginGame);
    }

    private bool returningToMainMenu;

    public void ReturnToMainMenu()
    {
        if (returningToMainMenu || (!gameOver && !gameWon)) return;
        returningToMainMenu = true;
        StopAllCoroutines();
        Time.timeScale = 1f;
        // Reload the saved scene so every wave, projectile, upgrade and companion resets.
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(gameObject.scene.path);
    }

    public void BeginGame()
    {
        if (gameStarted)
            return;
        if (canvasUI != null) canvasUI.HideStartScreen();
        Time.timeScale = 1f;
        gameStarted = true;
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        bool artifactTestHotkeyPressed = Keyboard.current != null &&
            Keyboard.current.zKey.isPressed &&
            Keyboard.current.xKey.isPressed &&
            Keyboard.current.cKey.isPressed;
        if (artifactTestHotkeyPressed && !artifactTestHotkeyHeld && !gameOver && gameStarted)
            OpenArtifactTestMenu();
        artifactTestHotkeyHeld = artifactTestHotkeyPressed;

        if (!gameStarted)
            return;

        UpdateMinimumAimGuide();
        UpdateEnemySortingOrders();
        ApplyAimLineStyle();

        if (gameOver)
            return;

        // 宝箱神器界面是硬暂停：即使场上仍有鸡蛋，也不允许回合计时或整体加速恢复游戏。
        if (showingArtifactChoices || showingArtifactTestMenu)
        {
            if (Time.timeScale != 0f)
                Time.timeScale = 0f;
            return;
        }

        // 宝箱神器选择和测试神器窗口暂停时，不能让自动加速逻辑改写 Time.timeScale。
        if (activeBalls.Count > 0 || returnedBalls > 0)
        {
            CheckReturnedBalls();
            if (activeBalls.Count > 0)
            {
                // 用真实时间计时，避免整体加速后加速间隔也失去意义。
                activeTurnTime += Time.unscaledDeltaTime;
                if (activeTurnTime >= nextSpeedBoostTime)
                {
                    SpeedUpGameTime();
                    nextSpeedBoostTime += ballSpeedBoostInterval;
                }
            }
        }

        if (isLaunching || activeBalls.Count > 0 || activeEnemyProjectiles > 0 || isAdvancingTurn || showingArtifactChoices)
            return;

        Vector2 aim;
        bool validAim = TryGetAimDirection(out aim);
        bool pointerDown = (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                           (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);

        if (pointerDown && validAim)
        {
            isAiming = true;
            launcher.GetComponent<CreatureIdleFloat>()?.SetPlayerAimFacing(aim);
            SetAimVisible(true);
            DrawAimPreview(aim);
        }
        else if (pointerDown)
        {
            isAiming = false;
            SetAimVisible(false);
        }
        else if (isAiming)
        {
            isAiming = false;
            SetAimVisible(false);
            if (validAim)
                Fire(aim);
        }
    }

    private void OnDestroy()
    {
        if (topFenceBurrowMaterial != null) Destroy(topFenceBurrowMaterial);
        foreach (Sprite sprite in ownedFenceSprites)
            if (sprite != null) Destroy(sprite);
        if (aimDashMaterial != null) Destroy(aimDashMaterial);
        if (Application.isPlaying)
            Time.timeScale = 1f;
    }

    public void PlaySound(MobileBounceAudio.SoundEffect effect)
    {
        if (audio != null)
            audio.Play(effect);
    }

    private void UpdateEnemySortingOrders()
    {
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            UpdateEnemySortingOrder(bricks[i] != null ? bricks[i].gameObject : null);

        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            UpdateEnemySortingOrder(shooters[i] != null ? shooters[i].gameObject : null);

        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            UpdateEnemySortingOrder(dashEnemies[i] != null ? dashEnemies[i].gameObject : null);

        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tanks.Length; i++)
            UpdateEnemySortingOrder(tanks[i] != null ? tanks[i].gameObject : null);

        BossEnemy[] bosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < bosses.Length; i++)
            UpdateEnemySortingOrder(bosses[i] != null ? bosses[i].gameObject : null);

        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            UpdateBoardObjectSortingOrder(chests[i] != null ? chests[i].gameObject : null);

        HealthPotion[] potions = UnityEngine.Object.FindObjectsByType<HealthPotion>(FindObjectsSortMode.None);
        for (int i = 0; i < potions.Length; i++)
            UpdateBoardObjectSortingOrder(potions[i] != null ? potions[i].gameObject : null);
    }

    private void UpdateEnemySortingOrder(GameObject enemy)
    {
        if (enemy == null || defeatedFoxes.Contains(enemy))
            return;

        UpdateBoardObjectSortingOrder(enemy);
    }

    private void UpdateBoardObjectSortingOrder(GameObject boardObject)
    {
        if (boardObject == null)
            return;

        // 世界坐标越低代表越靠近玩家，显示顺序越高，避免前排被后排遮挡。
        int baseOrder = Mathf.Clamp(60 - Mathf.RoundToInt(boardObject.transform.position.y * 2f), 10, 90);
        SpriteRenderer[] renderers = boardObject.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer renderer = renderers[i];
            if (renderer == null)
                continue;

            if (renderer.transform == boardObject.transform)
            {
                renderer.sortingOrder = baseOrder;
                continue;
            }

            if (renderer.transform.name.Contains("Health Bar"))
            {
                renderer.sortingOrder = baseOrder + 3;
                continue;
            }

            bool isDiggingVisual = false;
            Transform current = renderer.transform;
            while (current != null && current != boardObject.transform)
            {
                if (current.name.Contains("Digging Fox Visual"))
                {
                    isDiggingVisual = true;
                    break;
                }
                current = current.parent;
            }

            renderer.sortingOrder = isDiggingVisual ? diggingVisualSortingOrder : baseOrder + 1;
        }
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            minimumAimGuide = safetyLineObject;
            UpdateMinimumAimGuide();
        }
        ApplyAimLineStyle();
    }

    private bool TryGetAimDirection(out Vector2 direction)
    {
        Vector3 pointer = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            pointer = Touchscreen.current.primaryTouch.position.ReadValue();

        Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, -mainCamera.transform.position.z));
        if (world.y < minimumAimY)
        {
            direction = Vector2.zero;
            return false;
        }

        direction = world - launcher.position;
        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.up;

        // 保证瞄准方向始终向上。
        direction.y = Mathf.Max(direction.y, 0.01f);
        direction = direction.normalized;
        return true;
    }

    private void DrawAimPreview(Vector2 direction)
    {
        Vector2 origin = (Vector2)launcher.position + Vector2.up * 0.3f;
        List<Vector3> points = new List<Vector3> { origin };
        Vector2 rayDirection = direction;
        float remaining = aimPreviewLength;

        for (int bounce = 0; bounce < aimBounces && remaining > 0f; bounce++)
        {
            RaycastHit2D hit = default;
            Vector2 ballCastSize = Vector2.one * (ballRadius * 2f);
            RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, ballCastSize, 0f, rayDirection, remaining);
            float nearestDistance = float.MaxValue;
            for (int hitIndex = 0; hitIndex < hits.Length; hitIndex++)
            {
                RaycastHit2D candidate = hits[hitIndex];
                if (candidate.collider == null || candidate.collider == launcherCollider || candidate.distance < 0.0001f)
                    continue;
                if (candidate.distance < nearestDistance)
                {
                    nearestDistance = candidate.distance;
                    hit = candidate;
                }
            }

            if (!hit)
            {
                points.Add(origin + rayDirection * remaining);
                break;
            }

            // CircleCast 的 hit.point 是球体边缘接触点，轨迹线需要画球心的位置。
            Vector2 centerAtImpact = origin + rayDirection * hit.distance;
            points.Add(centerAtImpact);
            remaining -= hit.distance;
            origin = centerAtImpact + hit.normal * 0.01f;
            rayDirection = Vector2.Reflect(rayDirection, hit.normal).normalized;
        }

        aimLine.positionCount = points.Count;
        aimLine.SetPositions(points.ToArray());
        if (fixedAimDots != null)
            fixedAimDots.Draw(points, aimDashLength, aimDashGap, aimLineWidth, aimDashFlowSpeed,
                Time.unscaledTime, aimLineStartColor, aimLineEndColor);

        for (int i = 0; i < aimSegments.Count; i++)
        {
            bool visible = i < points.Count - 1;
            aimSegments[i].SetActive(visible);
            if (!visible)
                continue;

            Vector3 start = points[i];
            Vector3 end = points[i + 1];
            Vector3 delta = end - start;
            GameObject segment = aimSegments[i];
            segment.transform.position = (start + end) * 0.5f;
            segment.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            segment.transform.localScale = new Vector3(delta.magnitude, 0.055f, 1f);
        }
    }

    private void SetAimVisible(bool visible)
    {
        aimLine.enabled = false;
        if (fixedAimDots != null) fixedAimDots.SetVisible(visible);
        for (int i = 0; i < aimSegments.Count; i++)
            aimSegments[i].SetActive(visible && i < aimLine.positionCount - 1);
    }

    private void Fire(Vector2 direction)
    {
        if (launcher != null)
            launcher.GetComponent<CreatureIdleFloat>()?.PlayPlayerFire();
        ResetGameTimeScale();
        returnedBalls = 0;
        firstReturnedX = launcherX;
        activeTurnTime = 0f;
        nextSpeedBoostTime = ballSpeedBoostDelay;
        StartCoroutine(FireSequence(direction));
    }

    private IEnumerator FireSequence(Vector2 direction)
    {
        isLaunching = true;
        int normalEggCount = Mathf.Max(1, ballsPerTurn);
        int specialEggCount = ownedSpecialEggs.Count;
        int totalEggCount = normalEggCount + specialEggCount;
        for (int i = 0; i < totalEggCount; i++)
        {
            Vector2 velocity = direction * ballSpeed;
            EggType eggType = i < specialEggCount ? ownedSpecialEggs[i] : EggType.Normal;
            Color eggColor = eggType == EggType.Fire ? new Color(1f, 0.28f, 0.05f) :
                eggType == EggType.Snow ? new Color(0.55f, 0.9f, 1f) :
                eggType == EggType.Iron ? new Color(0.55f, 0.58f, 0.64f) : BallColor;
            if (eggType == EggType.Lightning)
                eggColor = new Color(1f, 0.92f, 0.2f);
            if (eggType == EggType.Sun)
                eggColor = new Color(1f, 0.7f, 0.12f);
            if (eggType == EggType.Baby)
                eggColor = new Color(1f, 0.65f, 0.8f);
            if (eggType == EggType.Split)
                eggColor = new Color(1f, 0.45f, 0.75f);
            GameObject ballObject = CreateCircle("Egg", ballRadius, eggColor, launcher.position + Vector3.up * 0.3f, false);
            string eggTemplate = eggType == EggType.Fire ? "Fire Egg" :
                eggType == EggType.Snow ? "Snow Egg" :
                eggType == EggType.Iron ? "Iron Egg" :
                eggType == EggType.Lightning ? "Thunder Egg" :
                eggType == EggType.Sun ? "Sun Egg" :
                eggType == EggType.Baby ? "Baby Egg" :
                eggType == EggType.Split ? "Split Egg" : "Egg";
            var projectileDefinition = canvasUI != null && eggType != EggType.Normal
                ? canvasUI.GetArtifactDefinition(GetEggArtifactKey(eggType)) : null;
            ApplyVisualTemplate(ballObject, eggTemplate, Vector3.one * ballRadius * 2f,
                projectileDefinition != null ? projectileDefinition.projectileTemplate : null);
            Transform eggArtwork = CreateEggVisualRoot(ballObject);
            ApplyCompanionProjectileAppearance(eggArtwork, eggType);
            SpriteRenderer eggRenderer = ballObject.GetComponent<SpriteRenderer>();
            if (eggRenderer != null)
                eggRenderer.sortingOrder = EggSortingOrder;
            Ball ball = ballObject.AddComponent<Ball>();
            Physics2D.IgnoreCollision(ballObject.GetComponent<Collider2D>(), launcherCollider, true);
            Collider2D newBallCollider = ballObject.GetComponent<Collider2D>();
            for (int j = 0; j < activeBalls.Count; j++)
            {
                if (activeBalls[j] != null)
                    Physics2D.IgnoreCollision(newBallCollider, activeBalls[j].GetComponent<Collider2D>(), true);
            }
            ball.Initialize(this, velocity, eggType);
            activeBalls.Add(ball);

            if (i < totalEggCount - 1)
                yield return new WaitForSeconds(ballLaunchInterval);
        }
        isLaunching = false;
    }

    private void CheckReturnedBalls()
    {
        for (int i = activeBalls.Count - 1; i >= 0; i--)
        {
            Ball ball = activeBalls[i];
            if (ball == null)
            {
                activeBalls.RemoveAt(i);
                continue;
            }

            if (ball.transform.position.y <= playerY)
            {
                if (returnedBalls == 0)
                    firstReturnedX = ball.transform.position.x;
                returnedBalls++;
                activeBalls.RemoveAt(i);
                StartCoroutine(FadeReturnedEgg(ball));
            }
        }

        if (activeBalls.Count == 0 && returnedBalls > 0)
        {
            ResetGameTimeScale();
            launcherX = Mathf.Clamp(firstReturnedX, -boardHalfWidth + 0.7f, boardHalfWidth - 0.7f);
            completedTurns++;
            UpdateTurnProgressSlider();
            StartCoroutine(CompleteTurnSequence());
            activeTurnTime = 0f;
            nextSpeedBoostTime = 0f;
            returnedBalls = 0;
        }
    }

    private IEnumerator FadeReturnedEgg(Ball ball)
    {
        // Finish gameplay immediately; only the remaining artwork fades out.
        ball.enabled = false;
        foreach (Collider2D eggCollider in ball.GetComponentsInChildren<Collider2D>(true))
            eggCollider.enabled = false;
        Rigidbody2D body = ball.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.simulated = false;
        }

        SpriteRenderer[] sprites = ball.GetComponentsInChildren<SpriteRenderer>(true);
        Color[] originalColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            originalColors[i] = sprites[i].color;

        float duration = Mathf.Max(0f, eggReturnFadeDuration);
        float elapsed = 0f;
        while (ball != null && elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float opacity = 1f - Mathf.Clamp01(elapsed / duration);
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                Color color = originalColors[i];
                color.a *= opacity;
                sprites[i].color = color;
            }
            yield return null;
        }
        if (ball != null)
            Destroy(ball.gameObject);
    }

    public void NotifyBallFinished(Ball ball)
    {
        if (ball == null || !activeBalls.Remove(ball))
            return;

        if (returnedBalls == 0)
            firstReturnedX = launcherX;
        returnedBalls++;
    }

    private IEnumerator CompleteTurnSequence()
    {
        isAdvancingTurn = true;
        Vector3 startPosition = launcher.position;
        Vector3 targetPosition = new Vector3(launcherX, playerY, 0f);
        float duration = Mathf.Max(0f, playerMoveDuration);
        if (duration <= 0f)
        {
            launcher.position = targetPosition;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t);
                launcher.position = Vector3.Lerp(startPosition, targetPosition, t);
                yield return null;
            }
            launcher.position = targetPosition;
        }

        yield return StartCoroutine(AdvanceBricksOneRowAnimated());
    }

    private void SpeedUpGameTime()
    {
        float multiplier = Mathf.Max(1f, ballSpeedBoostMultiplier);
        float maximum = Mathf.Max(1f, gameTimeScaleMax);
        Time.timeScale = Mathf.Min(maximum, Mathf.Max(1f, Time.timeScale) * multiplier);
    }

    private void ResetGameTimeScale()
    {
        if (Application.isPlaying)
            Time.timeScale = 1f;
    }

    private IEnumerator AdvanceBricksOneRowAnimated()
    {
        isAdvancingTurn = true;
        yield return StartCoroutine(CleanupDefeatedFoxes());
        UpdateExistingFoxWaveHealth();

        if (bossVictoryPending)
        {
            DefeatAllRemainingEnemies();
            yield return StartCoroutine(CleanupDefeatedFoxes());
            bossVictoryPending = false;
            gameOver = true;
            if (canvasUI != null)
                canvasUI.SetGameOverMessage(true, true);
            PauseAtEndScreen();
            isAdvancingTurn = false;
            yield break;
        }

        float cellSize = GetGridCellSize();
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        TankEnemy[] tankEnemies = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        HashSet<GameObject> escapedFoxes = new HashSet<GameObject>();
        Dictionary<Transform, Vector3> targetPositions = new Dictionary<Transform, Vector3>();
        Dictionary<Transform, Vector3> startPositions = new Dictionary<Transform, Vector3>();
        Dictionary<Transform, Vector3> startScales = new Dictionary<Transform, Vector3>();
        HashSet<Transform> jumpingEnemies = new HashSet<Transform>();
        HashSet<int> reservedTargetCells = new HashSet<int>();

        for (int i = 0; i < bricks.Length; i++)
        {
            Brick brick = bricks[i];
            if (brick == null)
                continue;

            RegisterEnemyMovement(brick.transform, cellSize, 1, true, targetPositions, startPositions, startScales, jumpingEnemies, reservedTargetCells);
        }

        for (int i = 0; i < shooters.Length; i++)
        {
            ShooterEnemy shooter = shooters[i];
            if (shooter == null)
                continue;

            RegisterEnemyMovement(shooter.transform, cellSize, 1, true, targetPositions, startPositions, startScales, jumpingEnemies, reservedTargetCells);
        }

        for (int i = 0; i < dashEnemies.Length; i++)
        {
            DashEnemy dashEnemy = dashEnemies[i];
            if (dashEnemy == null)
                continue;

            RegisterEnemyMovement(dashEnemy.transform, cellSize, 1, false, targetPositions, startPositions, startScales, jumpingEnemies, reservedTargetCells);
        }

        for (int i = 0; i < dashEnemies.Length; i++)
        {
            DashEnemy dashEnemy = dashEnemies[i];
            if (dashEnemy != null)
                SetDiggingVisual(dashEnemy.transform, true);
        }

        for (int i = 0; i < tankEnemies.Length; i++)
        {
            TankEnemy tankEnemy = tankEnemies[i];
            if (tankEnemy == null)
                continue;

            RegisterEnemyMovement(tankEnemy.transform, cellSize, 1, true, targetPositions, startPositions, startScales, jumpingEnemies, reservedTargetCells);
        }

        // Start the attack from the current cell as soon as the planned move crosses the edge.
        foreach (var pair in targetPositions)
            if (pair.Key != null && WillFoxAttackFromPosition(pair.Value, cellSize))
                escapedFoxes.Add(pair.Key.gameObject);
        foreach (GameObject fox in escapedFoxes)
        {
            targetPositions.Remove(fox.transform);
            SetDiggingVisual(fox.transform, false);
        }
        if (escapedFoxes.Count > 0)
        {
            yield return AnimateFoxAttacks(escapedFoxes);
            escapedFoxes.Clear();
            yield return null;
            if (gameOver) { isAdvancingTurn = false; yield break; }
        }

        float duration = Mathf.Max(0f, enemyMoveDuration);
        if (duration <= 0f)
        {
            foreach (KeyValuePair<Transform, Vector3> pair in targetPositions)
                if (pair.Key != null)
                    pair.Key.transform.position = pair.Value;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t);
                UpdateDiggingVisualAnimation(elapsed);
                foreach (KeyValuePair<Transform, Vector3> pair in targetPositions)
                {
                    if (pair.Key != null)
                    {
                        Transform enemy = pair.Key;
                        enemy.position = Vector3.Lerp(startPositions[enemy], pair.Value, t);
                        if (jumpingEnemies.Contains(enemy))
                        {
                            float jumpProgress = Mathf.Sin(t * Mathf.PI);
                            enemy.position += Vector3.up * (jumpProgress * enemyJumpHeight);
                            enemy.localScale = startScales[enemy] * (1f + jumpProgress * 0.25f);
                        }
                    }
                }
                yield return null;
            }
        }

        foreach (KeyValuePair<Transform, Vector3> pair in targetPositions)
        {
            if (pair.Key == null)
                continue;

            pair.Key.position = pair.Value;
            if (startScales.ContainsKey(pair.Key))
                pair.Key.localScale = startScales[pair.Key];
        }

        Dictionary<Transform, Vector3> dashTargetPositions = new Dictionary<Transform, Vector3>();
        Dictionary<Transform, Vector3> dashStartPositions = new Dictionary<Transform, Vector3>();
        HashSet<Transform> dashJumpingEnemies = new HashSet<Transform>();
        HashSet<int> dashReservedTargetCells = new HashSet<int>();
        for (int i = 0; i < dashEnemies.Length; i++)
        {
            DashEnemy dashEnemy = dashEnemies[i];
            if (dashEnemy == null)
                continue;

            Transform enemy = dashEnemy.transform;
            Vector3 startPosition = enemy.position;
            dashStartPositions[enemy] = startPosition;
            Vector3 targetPosition = startPosition + Vector3.down * cellSize;
            int extraSteps = 0;
            while (IsOccupiedByEnemyOrChest(targetPosition, enemy) && extraSteps < 3)
            {
                if (IsJumpableObstacleAtWorldPosition(targetPosition))
                    dashJumpingEnemies.Add(enemy);
                targetPosition += Vector3.down * cellSize;
                extraSteps++;
            }

            if (WillFoxAttackFromPosition(targetPosition, cellSize))
            {
                escapedFoxes.Add(enemy.gameObject);
                SetDiggingVisual(enemy, false);
                continue;
            }
            if (!IsInsideGridCell(targetPosition, cellSize) || IsOccupiedByEnemyOrChest(targetPosition, enemy))
                targetPosition = startPosition;
            targetPosition = ReserveOrStayAtTarget(enemy, targetPosition, dashReservedTargetCells, cellSize);
            dashTargetPositions[enemy] = targetPosition;
        }

        if (escapedFoxes.Count > 0)
        {
            yield return AnimateFoxAttacks(escapedFoxes);
            escapedFoxes.Clear();
            yield return null;
            if (gameOver) { isAdvancingTurn = false; yield break; }
        }

        float secondMoveDuration = Mathf.Max(0f, enemyMoveDuration);
        if (secondMoveDuration > 0f && dashTargetPositions.Count > 0)
        {
            float elapsed = 0f;
            while (elapsed < secondMoveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / secondMoveDuration);
                t = t * t * (3f - 2f * t);
                UpdateDiggingVisualAnimation(elapsed);
                foreach (KeyValuePair<Transform, Vector3> pair in dashTargetPositions)
                {
                    if (pair.Key == null)
                        continue;

                    Transform enemy = pair.Key;
                    enemy.position = Vector3.Lerp(dashStartPositions[enemy], pair.Value, t);
                    if (dashJumpingEnemies.Contains(enemy))
                    {
                        float jumpProgress = Mathf.Sin(t * Mathf.PI);
                        enemy.position += Vector3.up * (jumpProgress * enemyJumpHeight);
                        enemy.localScale = startScales[enemy] * (1f + jumpProgress * 0.25f);
                    }
                }
                yield return null;
            }
        }

        foreach (KeyValuePair<Transform, Vector3> pair in dashTargetPositions)
        {
            if (pair.Key == null)
                continue;

            pair.Key.position = pair.Value;
            pair.Key.localScale = startScales[pair.Key];
            SetDiggingVisual(pair.Key, false);
        }

        foreach (KeyValuePair<Transform, Vector3> pair in targetPositions)
        {
            if (pair.Key != null && IsEnemyFullyOutsideBoard(pair.Key, cellSize))
            {
                escapedFoxes.Add(pair.Key.gameObject);
            }
        }
        foreach (KeyValuePair<Transform, Vector3> pair in dashTargetPositions)
        {
            if (pair.Key != null && IsEnemyFullyOutsideBoard(pair.Key, cellSize))
            {
                escapedFoxes.Add(pair.Key.gameObject);
            }
        }

        if (escapedFoxes.Count > 0)
            yield return AnimateFoxAttacks(escapedFoxes);
        if (gameOver)
        {
            isAdvancingTurn = false;
            yield break;
        }

        // 等待本回合移动和销毁真正完成，再重新扫描空格生成新狐狸。
        yield return null;

        yield return SlideTopFence(true);
        yield return StartCoroutine(TrySpawnBoss());
        if (completedTurns % Mathf.Max(1, chestSpawnEveryTurns) == 0)
            SpawnChestInUpperArea();
        RefillBricksIfNeeded();
        while (activeFoxSpawnAnimations > 0) yield return null;
        yield return SlideTopFence(false);
        FireShooterEnemies();
        while (activeEnemyProjectiles > 0 && !gameOver)
            yield return null;
        ResolveBurningFoxes();
        SpawnHealthPotionIfNeeded();
        isAdvancingTurn = false;
    }

    private IEnumerator AnimateFoxAttacks(HashSet<GameObject> escaped)
    {
        var starts = new Dictionary<GameObject, Vector3>();
        var retreats = new Dictionary<GameObject, Vector3>();
        var colors = new Dictionary<SpriteRenderer, Color>();
        Vector3 impact = launcher != null ? launcher.position : new Vector3(launcherX, playerY, 0f);
        foreach (GameObject fox in escaped)
        {
            if (fox == null || fox.GetComponent<BossEnemy>() != null || defeatedFoxes.Contains(fox)) continue;
            attackingFoxes.Add(fox);
            Coroutine hit;
            if (foxHitAnimations.TryGetValue(fox.transform, out hit))
            {
                if (hit != null) StopCoroutine(hit);
                foxHitAnimations.Remove(fox.transform);
                foxHitBasePositions.Remove(fox.transform);
                foxHitBaseScales.Remove(fox.transform);
            }
            foreach (Collider2D collider in fox.GetComponentsInChildren<Collider2D>()) collider.enabled = false;
            starts[fox] = fox.transform.position;
            Vector3 away = (fox.transform.position - impact).normalized;
            if (away.sqrMagnitude < 0.001f) away = Vector3.up;
            retreats[fox] = fox.transform.position + away * foxAttackRetreatDistance;
            foreach (SpriteRenderer renderer in fox.GetComponentsInChildren<SpriteRenderer>(true)) colors[renderer] = renderer.color;
        }
        foreach (HealthBarFollower bar in UnityEngine.Object.FindObjectsByType<HealthBarFollower>(FindObjectsSortMode.None))
            if (bar.Target != null && attackingFoxes.Contains(bar.Target.gameObject))
            {
                bar.gameObject.SetActive(false);
                Destroy(bar.gameObject);
            }
        float elapsed = 0f;
        while (elapsed < foxAttackRetreatDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, foxAttackRetreatDuration));
            foreach (var pair in starts) if (pair.Key != null)
                pair.Key.transform.position = Vector3.Lerp(pair.Value, retreats[pair.Key], t * t * (3f - 2f * t));
            yield return null;
        }
        if (starts.Count > 0) PlaySound(MobileBounceAudio.SoundEffect.FoxAttack);
        elapsed = 0f;
        while (elapsed < foxAttackDashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, foxAttackDashDuration));
            foreach (var pair in retreats) if (pair.Key != null)
                pair.Key.transform.position = Vector3.Lerp(pair.Value, impact, t * t);
            yield return null;
        }
        foreach (var pair in starts)
        {
            if (pair.Key == null) continue;
            pair.Key.transform.position = impact;
            LoseLife(); // Each individual attacker still deals damage, independent of visual effects.
        }
        elapsed = 0f;
        while (elapsed < foxAttackFadeDuration)
        {
            // Continue cleanup even when a lethal impact pauses the game.
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, foxAttackFadeDuration));
            foreach (var pair in colors) if (pair.Key != null)
            {
                Color color = pair.Value; color.a *= 1f - t; pair.Key.color = color;
            }
            yield return null;
        }
        foreach (var pair in starts)
        {
            attackingFoxes.Remove(pair.Key);
            if (pair.Key != null) Destroy(pair.Key);
        }
    }

    private void RegisterEnemyMovement(Transform enemy, float cellSize, int movementCells, bool canJumpChest, Dictionary<Transform, Vector3> targetPositions, Dictionary<Transform, Vector3> startPositions, Dictionary<Transform, Vector3> startScales, HashSet<Transform> jumpingEnemies, HashSet<int> reservedTargetCells)
    {
        Vector3 startPosition = enemy.position;
        Vector3 targetPosition = startPosition + Vector3.down * cellSize * movementCells;
        if (canJumpChest && IsJumpableObstacleAtWorldPosition(targetPosition))
        {
            targetPosition += Vector3.down * cellSize;
            jumpingEnemies.Add(enemy);
        }

        targetPosition = ReserveOrStayAtTarget(enemy, targetPosition, reservedTargetCells, cellSize);

        startPositions[enemy] = startPosition;
        startScales[enemy] = enemy.localScale;
        targetPositions[enemy] = targetPosition;
    }

    private void RegisterDashEnemyMovement(Transform enemy, float cellSize, Dictionary<Transform, Vector3> targetPositions, Dictionary<Transform, Vector3> startPositions, Dictionary<Transform, Vector3> startScales, HashSet<Transform> jumpingEnemies, HashSet<int> reservedTargetCells, ref bool removedBottomEnemy)
    {
        Vector3 startPosition = enemy.position;
        Vector3 targetPosition = startPosition + Vector3.down * cellSize * 2f;
        if (IsOccupiedByEnemyOrChest(targetPosition, enemy))
        {
            bool crossedChest = IsJumpableObstacleAtWorldPosition(targetPosition);
            targetPosition += Vector3.down * cellSize;
            if (IsOccupiedByEnemyOrChest(targetPosition, enemy))
            {
                crossedChest |= IsJumpableObstacleAtWorldPosition(targetPosition);
                targetPosition += Vector3.down * cellSize;
                if (IsOccupiedByEnemyOrChest(targetPosition, enemy))
                    targetPosition = startPosition;
            }

            if (crossedChest)
                jumpingEnemies.Add(enemy);
        }

        targetPosition = ReserveOrStayAtTarget(enemy, targetPosition, reservedTargetCells, cellSize);

        startPositions[enemy] = startPosition;
        startScales[enemy] = enemy.localScale;
        targetPositions[enemy] = targetPosition;
    }

    private Vector3 ReserveOrStayAtTarget(Transform enemy, Vector3 targetPosition, HashSet<int> reservedTargetCells, float cellSize)
    {
        int targetCell = GetGridCellKey(targetPosition, cellSize);
        if (targetCell < 0)
            return targetPosition;

        if (reservedTargetCells.Contains(targetCell))
            return enemy.position;

        reservedTargetCells.Add(targetCell);
        return targetPosition;
    }

    private int GetGridCellKey(Vector3 worldPosition, float cellSize)
    {
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        int column = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);
        if (row < 0 || row >= gridRows || column < 0 || column >= gridColumns)
            return -1;
        return row * gridColumns + column;
    }

    private bool IsEnemyFullyOutsideBoard(Transform enemy, float cellSize)
    {
        if (enemy == null)
            return false;

        // 只有整个敌人的底边越过棋盘底边，才算真正离开地图。
        return WillFoxAttackFromPosition(enemy.position, cellSize);
    }

    private bool WillFoxAttackFromPosition(Vector3 plannedPosition, float cellSize)
    {
        // A small tolerance prevents a bottom-row cell from attacking due to float rounding.
        return plannedPosition.y - cellSize * 0.5f < minimumAimY - 0.001f;
    }

    private void LoseLife()
    {
        ApplyPlayerDamage(1f);
    }

    private int GetCurrentMaxEnemyCount()
    {
        int difficultyStage = GetDifficultyStage();
        return Mathf.Max(0, maxEnemyCount + difficultyStage * maxEnemyCountIncreasePerLevel);
    }

    private int GetCurrentRefillEnemyCount()
    {
        return Mathf.CeilToInt(GetCurrentMaxEnemyCount() * Mathf.Clamp01(refillEnemyRatio));
    }

    private int GetCurrentSpecialEnemyMaxCount(int baseMaxCount)
    {
        int currentRound = completedTurns + 1;
        if (currentRound < specialEnemyMaxCountIncreaseStartTurn)
            return Mathf.Max(0, baseMaxCount);

        int roundsSinceStart = currentRound - specialEnemyMaxCountIncreaseStartTurn;
        int increaseStages = 1 + roundsSinceStart / Mathf.Max(1, difficultyIncreaseEveryTurns);
        return Mathf.Max(0, baseMaxCount + increaseStages * specialEnemyMaxCountIncreasePerLevel);
    }

    private int GetDifficultyStage()
    {
        return Mathf.Max(0, completedTurns / Mathf.Max(1, difficultyIncreaseEveryTurns));
    }

    private int GetCurrentEnemySpawnFirstRow()
    {
        // Legacy call sites pass full bounds; each concrete spawn method applies its own region.
        return 0;
    }

    private void GetFoxSpawnBounds(FoxSpawnRegion region, out int firstRow, out int lastRowExclusive)
    {
        region = region ?? new FoxSpawnRegion();
        int topStart = Mathf.Clamp(Mathf.Min(region.firstRowFromTop, region.lastRowFromTop), 1, gridRows);
        int topEnd = Mathf.Clamp(Mathf.Max(region.firstRowFromTop, region.lastRowFromTop), topStart, gridRows);
        if (region.expandOverTurns)
        {
            int extension = completedTurns / Mathf.Max(1, region.expansionEveryTurns);
            int deepest = Mathf.Clamp(region.deepestRowFromTop, topEnd, gridRows);
            topEnd = Mathf.Min(deepest, topEnd + extension);
        }
        firstRow = gridRows - topEnd;
        lastRowExclusive = gridRows - topStart + 1;
    }

    private void ApplyPlayerDamage(float damage)
    {
        if (damage > 0f && currentLives > 0f && foxImpactScreenShakeEnabled && mainCamera != null)
        {
            CameraImpactJuice cameraJuice = mainCamera.GetComponent<CameraImpactJuice>();
            if (cameraJuice == null) cameraJuice = mainCamera.gameObject.AddComponent<CameraImpactJuice>();
            float strength = Mathf.Min(playerImpactScreenShakeMaxAmplitude, foxImpactScreenShakeAmplitude * damage);
            cameraJuice.Play(strength, foxImpactScreenShakeDuration, foxImpactScreenShakeFrequency);
        }
        if (damage > 0f && currentLives > 0f && launcher != null)
        {
            CreatureIdleFloat visual = launcher.GetComponent<CreatureIdleFloat>();
            if (visual != null) visual.PlayPlayerHit();
        }
        if (damage > 0f && currentLives > 0f)
            PlaySound(MobileBounceAudio.SoundEffect.HenHit);
        currentLives = Mathf.Max(0f, currentLives - Mathf.Max(0f, damage));
        UpdatePlayerHealthHearts();
        if (currentLives <= 0f)
        {
            gameOver = true;
            PlaySound(MobileBounceAudio.SoundEffect.HenDead);
            PlaySound(MobileBounceAudio.SoundEffect.GameOver);
            if (canvasUI != null)
                canvasUI.SetGameOverMessage(true, false);
            SetAimVisible(false);
            PauseAtEndScreen();
        }
    }

    private void PauseAtEndScreen()
    {
        if (Application.isPlaying)
            Time.timeScale = 0f;
    }

    public void RestorePlayerHealth(float amount)
    {
        currentLives = Mathf.Min(playerMaxHealth, currentLives + Mathf.Max(0f, amount));
        if (amount > 0f)
            PlaySound(MobileBounceAudio.SoundEffect.Heal);
        UpdatePlayerHealthHearts();
    }

    public void ShowHealthGainEffect(Vector3 worldPosition, float amount)
    {
        GameObject iconObject = CreateRectangle("Health Gain Icon", new Vector2(0.38f, 0.22f), new Color(0.2f, 1f, 0.35f), worldPosition + Vector3.up * 0.2f);
        SpriteRenderer renderer = iconObject.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = new Color(renderer.color.r, renderer.color.g, renderer.color.b, 1f);
            renderer.sortingOrder = 250;
        }
        StartCoroutine(AnimateHealthGainEffect(iconObject, renderer));
    }

    private IEnumerator AnimateHealthGainEffect(GameObject iconObject, SpriteRenderer renderer)
    {
        float duration = 0.8f;
        float elapsed = 0f;
        Vector3 startPosition = iconObject.transform.position;
        while (elapsed < duration && iconObject != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            iconObject.transform.position = startPosition + Vector3.up * (0.65f * t);
            if (renderer != null)
            {
                Color color = renderer.color;
                color.a = 1f - t;
                renderer.color = color;
            }
            yield return null;
        }

        if (iconObject != null)
            Destroy(iconObject);
    }

    private int GetEnemyHealth(float healthMultiplier)
    {
        return Mathf.Max(1, Mathf.RoundToInt(brickMaxHealth * Mathf.Max(0f, healthMultiplier) * GetFoxWaveHealthMultiplier()));
    }

    private float appliedFoxWaveHealthMultiplier = 1f;

    private float GetFoxWaveHealthMultiplier()
    {
        int stage = Mathf.Max(0, completedTurns) / Mathf.Max(1, foxHealthIncreaseEveryWaves);
        return Mathf.Pow(1f + Mathf.Max(0f, foxHealthIncreaseRatio), stage);
    }

    private void UpdateExistingFoxWaveHealth()
    {
        float multiplier = GetFoxWaveHealthMultiplier();
        if (Mathf.Approximately(multiplier, appliedFoxWaveHealthMultiplier)) return;
        float factor = multiplier / Mathf.Max(0.001f, appliedFoxWaveHealthMultiplier);
        foreach (Brick fox in UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None))
            if (!defeatedFoxes.Contains(fox.gameObject)) fox.ScaleWaveHealth(factor);
        foreach (ShooterEnemy fox in UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None))
            if (!defeatedFoxes.Contains(fox.gameObject)) fox.ScaleWaveHealth(factor);
        foreach (DashEnemy fox in UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None))
            if (!defeatedFoxes.Contains(fox.gameObject)) fox.ScaleWaveHealth(factor);
        foreach (TankEnemy fox in UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None))
            if (!defeatedFoxes.Contains(fox.gameObject)) fox.ScaleWaveHealth(factor);
        appliedFoxWaveHealthMultiplier = multiplier;
    }

    private float GetPlayerDamageMultiplier()
    {
        return bossDamageReductionActive ? Mathf.Clamp01(bossPlayerDamageMultiplier) : 1f;
    }

    private int GetPlayerBaseDamage()
    {
        return Mathf.Max(1, Mathf.RoundToInt(brickDamagePerHit * GetPlayerDamageMultiplier()));
    }

    private IEnumerator TrySpawnBoss()
    {
        if (bossHasSpawnedThisGame || bossStartTurn <= 0 || completedTurns < bossStartTurn)
            yield break;

        BossEnemy[] existingBosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        if (existingBosses.Length > 0)
            yield break;

        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        int row = bossSpawnRow >= 0 ? bossSpawnRow : Mathf.Max(0, gridRows / 2);
        int width = Mathf.Clamp(bossWidthCells, 1, gridColumns);
        int centerColumn = gridColumns / 2;
        int firstColumn = Mathf.Clamp(centerColumn - width / 2, 0, gridColumns - width);
        row = Mathf.Clamp(row, 0, gridRows - 1);

        // Boss 落地前清理中央三格里的敌人，并使用正常的压扁、缩小死亡动画。
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            TryMarkBossSpawnVictim(bricks[i] != null ? bricks[i].gameObject : null, row, firstColumn, width, gridLeft, gridBottom, cellSize);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            TryMarkBossSpawnVictim(shooters[i] != null ? shooters[i].gameObject : null, row, firstColumn, width, gridLeft, gridBottom, cellSize);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            TryMarkBossSpawnVictim(dashEnemies[i] != null ? dashEnemies[i].gameObject : null, row, firstColumn, width, gridLeft, gridBottom, cellSize);
        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tanks.Length; i++)
            TryMarkBossSpawnVictim(tanks[i] != null ? tanks[i].gameObject : null, row, firstColumn, width, gridLeft, gridBottom, cellSize);

        // 宝箱和回血物不是狐狸，不能走 MarkFoxDefeated；Boss 占格前也必须把它们清出占用格。
        ClearBossSpawnObstacles(row, firstColumn, width, gridLeft, gridBottom, cellSize);

        if (defeatedFoxes.Count > 0)
            StartCoroutine(CleanupDefeatedFoxes());

        for (int column = firstColumn; column < firstColumn + width; column++)
        {
            Vector3 cellPosition = new Vector3(
                gridLeft + (column + 0.5f) * cellSize,
                gridBottom + (row + 0.5f) * cellSize,
                0f);
            if (IsNonEnemyObjectAtWorldPosition(cellPosition))
                yield break;
        }

        float x = gridLeft + (firstColumn + width * 0.5f) * cellSize;
        float y = gridBottom + (row + 0.5f) * cellSize;
        float visualWidth = cellSize * width * 0.92f;
        float visualHeight = cellSize * 0.92f;
        GameObject boss = CreateRectangle("Boss", new Vector2(visualWidth, visualHeight), new Color(0.8f, 0.12f, 0.2f), new Vector2(x, y));
        SpriteRenderer renderer = boss.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.sortingOrder = 36;

        BoxCollider2D collider = boss.AddComponent<BoxCollider2D>();
        Vector3 bossScale = boss.transform.localScale;
        collider.size = new Vector2(
            (cellSize * width + brickColliderPadding) / Mathf.Max(0.01f, Mathf.Abs(bossScale.x)),
            (cellSize + brickColliderPadding) / Mathf.Max(0.01f, Mathf.Abs(bossScale.y)));
        BossEnemy bossComponent = boss.AddComponent<BossEnemy>();
        bossComponent.Initialize(this, Mathf.Max(1, bossMaxHealth), brickDamagePerHit, visualWidth, visualHeight);
        bossHasSpawnedThisGame = true;
        bossDamageReductionActive = true;
        PlaySound(MobileBounceAudio.SoundEffect.BossArrive);
        if (audio != null)
            audio.PlayBossMusic();
        StartCoroutine(AnimateBossLanding(boss, new Vector3(x, y, 0f), cellSize));
    }

    private void TryMarkBossSpawnVictim(GameObject candidate, int bossRow, int firstColumn, int width, float gridLeft, float gridBottom, float cellSize)
    {
        if (!IsFox(candidate) || candidate.GetComponent<BossEnemy>() != null || defeatedFoxes.Contains(candidate))
            return;

        int column = Mathf.RoundToInt((candidate.transform.position.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((candidate.transform.position.y - gridBottom) / cellSize - 0.5f);
        if (row == bossRow && column >= firstColumn && column < firstColumn + width)
            MarkFoxDefeated(candidate);
    }

    private bool IsNonEnemyObjectAtWorldPosition(Vector3 worldPosition)
    {
        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        int column = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);

        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            if (chests[i] != null && !bossSpawnClearingObjects.Contains(chests[i].gameObject) && IsSameGridCell(chests[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        HealthPotion[] potions = UnityEngine.Object.FindObjectsByType<HealthPotion>(FindObjectsSortMode.None);
        for (int i = 0; i < potions.Length; i++)
            if (potions[i] != null && !bossSpawnClearingObjects.Contains(potions[i].gameObject) && IsSameGridCell(potions[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        return false;
    }

    private void ClearBossSpawnObstacles(int bossRow, int firstColumn, int width, float gridLeft, float gridBottom, float cellSize)
    {
        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
        {
            Chest chest = chests[i];
            if (chest != null && IsBossSpawnCell(chest.transform.position, bossRow, firstColumn, width, gridLeft, gridBottom, cellSize))
                MarkBossSpawnObstacleForRemoval(chest.gameObject);
        }

        HealthPotion[] potions = UnityEngine.Object.FindObjectsByType<HealthPotion>(FindObjectsSortMode.None);
        for (int i = 0; i < potions.Length; i++)
        {
            HealthPotion potion = potions[i];
            if (potion != null && IsBossSpawnCell(potion.transform.position, bossRow, firstColumn, width, gridLeft, gridBottom, cellSize))
                MarkBossSpawnObstacleForRemoval(potion.gameObject);
        }
    }

    private bool IsBossSpawnCell(Vector3 position, int bossRow, int firstColumn, int width, float gridLeft, float gridBottom, float cellSize)
    {
        int column = Mathf.RoundToInt((position.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((position.y - gridBottom) / cellSize - 0.5f);
        return row == bossRow && column >= firstColumn && column < firstColumn + width;
    }

    private void MarkBossSpawnObstacleForRemoval(GameObject obstacle)
    {
        if (obstacle == null || bossSpawnClearingObjects.Contains(obstacle))
            return;

        bossSpawnClearingObjects.Add(obstacle);
        Collider2D collider = obstacle.GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;

        SpriteRenderer[] renderers = obstacle.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].gameObject.name.Contains("Health Bar"))
                renderers[i].enabled = false;
        }

        StartCoroutine(AnimateBossSpawnObstacleRemoval(obstacle));
    }

    private IEnumerator AnimateBossSpawnObstacleRemoval(GameObject obstacle)
    {
        if (obstacle == null)
            yield break;

        Vector3 startScale = obstacle.transform.localScale;
        Vector3 startPosition = obstacle.transform.position;
        Vector3 targetScale = new Vector3(startScale.x, startScale.y * 0.5f, startScale.z);
        float duration = Mathf.Max(0.08f, enemyDeathSquashDuration);
        float elapsed = 0f;
        while (elapsed < duration && obstacle != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            obstacle.transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            obstacle.transform.position = Vector3.Lerp(startPosition, startPosition + Vector3.down * 0.12f, t);
            yield return null;
        }

        if (obstacle != null)
            Destroy(obstacle);
        bossSpawnClearingObjects.Remove(obstacle);
    }

    private IEnumerator AnimateBossLanding(GameObject boss, Vector3 targetPosition, float cellSize)
    {
        activeFoxSpawnAnimations++;
        try { yield return AnimateBossLandingCore(boss, targetPosition, cellSize); }
        finally { activeFoxSpawnAnimations--; }
    }

    private IEnumerator AnimateBossLandingCore(GameObject boss, Vector3 targetPosition, float cellSize)
    {
        if (boss == null)
            yield break;

        Vector3 targetScale = boss.transform.localScale;
        Vector3 startPosition = targetPosition + Vector3.up * (cellSize * 4f);
        boss.transform.position = startPosition;
        boss.transform.localScale = targetScale * 0.72f;
        SpriteRenderer[] bossRenderers = boss.GetComponentsInChildren<SpriteRenderer>(true);
        float[] bossAlphas = new float[bossRenderers.Length];
        for (int i = 0; i < bossRenderers.Length; i++)
        {
            bossAlphas[i] = bossRenderers[i] != null ? bossRenderers[i].color.a : 0f;
            if (bossRenderers[i] != null)
            {
                Color color = bossRenderers[i].color;
                color.a = bossAlphas[i] * 0.12f;
                bossRenderers[i].color = color;
            }
        }

        float dropDuration = 0.38f;
        float elapsed = 0f;
        while (elapsed < dropDuration && boss != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dropDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            boss.transform.position = Vector3.Lerp(startPosition, targetPosition, eased);
            boss.transform.localScale = Vector3.Lerp(targetScale * 0.72f, targetScale, eased);
            for (int i = 0; i < bossRenderers.Length; i++)
            {
                if (bossRenderers[i] == null)
                    continue;
                Color color = bossRenderers[i].color;
                color.a = Mathf.Lerp(bossAlphas[i] * 0.12f, bossAlphas[i], eased);
                bossRenderers[i].color = color;
            }
            yield return null;
        }

        if (boss == null)
            yield break;

        CreateBossLandingEffect(targetPosition, cellSize);
        float impactDuration = 0.1f;
        elapsed = 0f;
        Vector3 impactScale = new Vector3(targetScale.x * 1.12f, targetScale.y * 0.82f, targetScale.z);
        while (elapsed < impactDuration && boss != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / impactDuration);
            boss.transform.position = targetPosition;
            boss.transform.localScale = Vector3.Lerp(impactScale, targetScale, t);
            yield return null;
        }

        float reboundDuration = 0.08f;
        elapsed = 0f;
        Vector3 reboundScale = new Vector3(targetScale.x * 0.96f, targetScale.y * 1.05f, targetScale.z);
        while (elapsed < reboundDuration && boss != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / reboundDuration);
            boss.transform.position = targetPosition;
            boss.transform.localScale = Vector3.Lerp(reboundScale, targetScale, t);
            yield return null;
        }

        if (boss != null)
        {
            boss.transform.position = targetPosition;
            boss.transform.localScale = targetScale;
        }
    }

    private void CreateBossLandingEffect(Vector3 position, float cellSize)
    {
        GameObject effect = new GameObject("Boss Landing Effect");
        effect.transform.position = position;
        SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
        renderer.sprite = CreateSprite(new Color(0.75f, 0.75f, 0.78f, 0.75f));
        ApplyVisualTemplate(effect, "Boss Landing Effect", Vector3.one * cellSize);
        renderer = effect.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.sortingOrder = 340;
        StartCoroutine(AnimateBossLandingEffect(effect));
    }

    private IEnumerator AnimateBossLandingEffect(GameObject effect)
    {
        if (effect == null)
            yield break;

        Vector3 startScale = effect.transform.localScale * 0.35f;
        Vector3 endScale = effect.transform.localScale * 1.35f;
        effect.transform.localScale = startScale;
        SpriteRenderer[] renderers = effect.GetComponentsInChildren<SpriteRenderer>(true);
        float[] originalAlphas = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originalAlphas[i] = renderers[i] != null ? renderers[i].color.a : 0f;

        float duration = Mathf.Max(0.01f, bossLandingEffectDuration);
        float elapsed = 0f;
        while (elapsed < duration && effect != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            effect.transform.localScale = Vector3.Lerp(startScale, endScale, eased);
            float alphaMultiplier = 1f - eased;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;
                Color color = renderers[i].color;
                color.a = originalAlphas[i] * alphaMultiplier;
                renderers[i].color = color;
            }
            yield return null;
        }

        if (effect != null)
            Destroy(effect);
    }

    private void FireShooterEnemies()
    {
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        float lowerHalfTopY = GetEffectiveGridBottomY() + GetGridCellSize() * Mathf.Min(gridRows, shooterFireBottomRows);
        for (int i = 0; i < shooters.Length; i++)
        {
            if (shooters[i] != null && shooters[i].transform.position.y < lowerHalfTopY)
            {
                activeEnemyProjectiles++;
                shooters[i].FireAtPlayer(this, launcher.position);
            }
        }
    }

    private void SpawnAdditionalShooterEnemyIfNeeded()
    {
        if (GetCurrentSpecialEnemyMaxCount(shooterEnemyMaxCount) <= 0 || completedTurns < shooterEnemyStartTurn)
            return;

        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        int liveShooterCount = 0;
        for (int i = 0; i < shooters.Length; i++)
        {
            if (shooters[i] != null)
                liveShooterCount++;
        }

        int totalEnemyCount = GetLiveEnemyCount();
        int availableEnemySlots = Mathf.Max(0, GetCurrentMaxEnemyCount() - totalEnemyCount);
        int availableShooterSlots = Mathf.Max(0, GetCurrentSpecialEnemyMaxCount(shooterEnemyMaxCount) - liveShooterCount);
        int spawnCount = Mathf.Min(1, Mathf.Min(availableEnemySlots, availableShooterSlots));
        if (spawnCount <= 0)
            return;

        int firstTopRow = GetCurrentEnemySpawnFirstRow();
        SpawnRandomShooterEnemies(spawnCount, firstTopRow, gridRows);
    }

    private void OnEnemyProjectileDestroyed()
    {
        activeEnemyProjectiles = Mathf.Max(0, activeEnemyProjectiles - 1);
    }

    private void SpawnChestInUpperArea()
    {
        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        bool[,] occupied = new bool[gridRows, gridColumns];
        MarkAllBossOccupiedCells(occupied);

        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            MarkOccupiedCell(bricks[i] != null ? bricks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);

        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            MarkOccupiedCell(chests[i] != null ? chests[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            MarkOccupiedCell(shooters[i] != null ? shooters[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            MarkOccupiedCell(dashEnemies[i] != null ? dashEnemies[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        TankEnemy[] tankEnemies = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tankEnemies.Length; i++)
            MarkOccupiedCell(tankEnemies[i] != null ? tankEnemies[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);

        List<int> availableCells = new List<int>();
        int topFirstRow = Mathf.Clamp(Mathf.Min(chestSpawnFirstRow, chestSpawnLastRow), 1, gridRows);
        int topLastRow = Mathf.Clamp(Mathf.Max(chestSpawnFirstRow, chestSpawnLastRow), topFirstRow, gridRows);
        int firstChestRow = Mathf.Clamp(gridRows - topLastRow, 0, gridRows - 1);
        int lastChestRowExclusive = Mathf.Clamp(gridRows - topFirstRow + 1, firstChestRow + 1, gridRows);
        for (int row = firstChestRow; row < lastChestRowExclusive; row++)
        for (int column = 0; column < gridColumns; column++)
        {
            if (!occupied[row, column])
                availableCells.Add(row * gridColumns + column);
        }

        if (availableCells.Count == 0)
            return;

        int selectedCell = availableCells[Random.Range(0, availableCells.Count)];
        int selectedRow = selectedCell / gridColumns;
        int selectedColumn = selectedCell % gridColumns;
        float x = gridLeft + (selectedColumn + 0.5f) * cellSize;
        float y = gridBottom + (selectedRow + 0.5f) * cellSize;
        float visualSize = cellSize * 0.72f;
        GameObject chest = CreateRectangle("Chest", new Vector2(visualSize, visualSize), new Color(1f, 0.65f, 0.12f), new Vector2(x, y));
        chest.GetComponent<SpriteRenderer>().sortingOrder = 20;
        BoxCollider2D collider = chest.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(cellSize, cellSize);
        Chest chestComponent = chest.AddComponent<Chest>();
        chestComponent.Initialize(this, chestMaxHealth, chestDamagePerHit, visualSize);
        StartCoroutine(AnimateChestSpawn(chest));
    }

    private IEnumerator AnimateChestSpawn(GameObject chest)
    {
        if (chest == null)
            yield break;

        Vector3 targetScale = chest.transform.localScale;
        float duration = Mathf.Max(0f, enemySpawnDuration);
        chest.transform.localScale = targetScale * 0.08f;
        if (duration <= 0f)
        {
            chest.transform.localScale = targetScale;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration && chest != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float overshoot = Mathf.Sin(t * Mathf.PI) * 0.12f;
            chest.transform.localScale = targetScale * Mathf.Lerp(0.08f, 1f, t) * (1f + overshoot);
            yield return null;
        }

        if (chest != null)
            chest.transform.localScale = targetScale;
    }

    private void SpawnHealthPotionIfNeeded(bool force = false)
    {
        if (!force && currentLives >= healthPotionTriggerHealth)
            return;

        float spawnChance = currentLives < 2f
                ? healthPotionChanceBelow2
                : currentLives < 3f
                    ? healthPotionChanceBelow3
                    : healthPotionChanceBelow4;
        if (!force && Random.value > spawnChance)
            return;

        HealthPotion[] existingPotions = UnityEngine.Object.FindObjectsByType<HealthPotion>(FindObjectsSortMode.None);
        if (existingPotions.Length > 0)
            return;

        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        bool[,] occupied = new bool[gridRows, gridColumns];
        MarkAllBossOccupiedCells(occupied);
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            MarkOccupiedCell(bricks[i] != null ? bricks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            MarkOccupiedCell(chests[i] != null ? chests[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            MarkOccupiedCell(shooters[i] != null ? shooters[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            MarkOccupiedCell(dashEnemies[i] != null ? dashEnemies[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tanks.Length; i++)
            MarkOccupiedCell(tanks[i] != null ? tanks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);

        List<int> availableCells = new List<int>();
        int firstPotionRow = 1;
        int lastPotionRowExclusive = Mathf.Min(Mathf.Max(1, gridRows / 2), gridRows - 1);
        if (lastPotionRowExclusive <= firstPotionRow)
            return;

        for (int row = firstPotionRow; row < lastPotionRowExclusive; row++)
        for (int column = 0; column < gridColumns; column++)
            if (!occupied[row, column])
                availableCells.Add(row * gridColumns + column);

        if (availableCells.Count == 0)
            return;

        int selectedCell = availableCells[Random.Range(0, availableCells.Count)];
        int selectedRow = selectedCell / gridColumns;
        int selectedColumn = selectedCell % gridColumns;
        float x = gridLeft + (selectedColumn + 0.5f) * cellSize;
        float y = gridBottom + (selectedRow + 0.5f) * cellSize;
        float visualSize = cellSize * 0.72f;
        GameObject potion = CreateRectangle("Health Potion", new Vector2(visualSize, visualSize), new Color(0.2f, 1f, 0.35f), new Vector2(x, y));
        potion.GetComponent<SpriteRenderer>().sortingOrder = 25;
        BoxCollider2D collider = potion.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(cellSize, cellSize);
        HealthPotion potionComponent = potion.AddComponent<HealthPotion>();
        potionComponent.Initialize(this, brickMaxHealth, healthPotionDamagePerHit, visualSize);
        StartCoroutine(AnimateChestSpawn(potion));
    }

    private bool IsJumpableObstacleAtWorldPosition(Vector3 worldPosition)
    {
        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        int column = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);
        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
        {
            if (chests[i] == null)
                continue;

            int chestColumn = Mathf.RoundToInt((chests[i].transform.position.x - gridLeft) / cellSize - 0.5f);
            int chestRow = Mathf.RoundToInt((chests[i].transform.position.y - gridBottom) / cellSize - 0.5f);
            if (row == chestRow && column == chestColumn)
                return true;
        }

        HealthPotion[] potions = UnityEngine.Object.FindObjectsByType<HealthPotion>(FindObjectsSortMode.None);
        for (int i = 0; i < potions.Length; i++)
        {
            if (potions[i] == null)
                continue;

            int potionColumn = Mathf.RoundToInt((potions[i].transform.position.x - gridLeft) / cellSize - 0.5f);
            int potionRow = Mathf.RoundToInt((potions[i].transform.position.y - gridBottom) / cellSize - 0.5f);
            if (row == potionRow && column == potionColumn)
                return true;
        }

        BossEnemy[] bosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < bosses.Length; i++)
        {
            if (bosses[i] == null)
                continue;

            if (IsBossCellAtWorldPosition(bosses[i].transform.position, worldPosition))
                return true;
        }

        return false;
    }

    private bool IsOccupiedByEnemyOrChest(Vector3 worldPosition, Transform ignoredEnemy)
    {
        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        int column = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);

        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            if (bricks[i] != null && bricks[i].transform != ignoredEnemy && IsSameGridCell(bricks[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            if (shooters[i] != null && shooters[i].transform != ignoredEnemy && IsSameGridCell(shooters[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            if (dashEnemies[i] != null && dashEnemies[i].transform != ignoredEnemy && IsSameGridCell(dashEnemies[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        TankEnemy[] tankEnemies = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tankEnemies.Length; i++)
            if (tankEnemies[i] != null && tankEnemies[i].transform != ignoredEnemy && IsSameGridCell(tankEnemies[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        BossEnemy[] bosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < bosses.Length; i++)
            if (bosses[i] != null && bosses[i].transform != ignoredEnemy && IsBossCellAtWorldPosition(bosses[i].transform.position, worldPosition))
                return true;

        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            if (chests[i] != null && IsSameGridCell(chests[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        HealthPotion[] potions = UnityEngine.Object.FindObjectsByType<HealthPotion>(FindObjectsSortMode.None);
        for (int i = 0; i < potions.Length; i++)
            if (potions[i] != null && IsSameGridCell(potions[i].transform.position, row, column, gridLeft, gridBottom, cellSize))
                return true;

        return false;
    }

    private bool IsInsideGridCell(Vector3 worldPosition, float cellSize)
    {
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        int column = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);
        return row >= 0 && row < gridRows && column >= 0 && column < gridColumns;
    }

    private bool IsSameGridCell(Vector3 worldPosition, int row, int column, float gridLeft, float gridBottom, float cellSize)
    {
        int otherColumn = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int otherRow = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);
        return otherRow == row && otherColumn == column;
    }

    private bool IsBossCellAtWorldPosition(Vector3 bossPosition, Vector3 worldPosition)
    {
        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        int bossColumn = Mathf.RoundToInt((bossPosition.x - gridLeft) / cellSize - 0.5f);
        int bossRow = Mathf.RoundToInt((bossPosition.y - gridBottom) / cellSize - 0.5f);
        int column = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);
        int width = Mathf.Max(1, bossWidthCells);
        int firstColumn = bossColumn - width / 2;
        return row == bossRow && column >= firstColumn && column < firstColumn + width;
    }

    private void MarkOccupiedCell(Vector3 worldPosition, bool[,] occupied, float gridLeft, float gridBottom, float cellSize)
    {
        int column = Mathf.RoundToInt((worldPosition.x - gridLeft) / cellSize - 0.5f);
        int row = Mathf.RoundToInt((worldPosition.y - gridBottom) / cellSize - 0.5f);
        if (row >= 0 && row < gridRows && column >= 0 && column < gridColumns)
            occupied[row, column] = true;
    }

    private void MarkAllBossOccupiedCells(bool[,] occupied)
    {
        BossEnemy[] bosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        for (int i = 0; i < bosses.Length; i++)
        {
            BossEnemy boss = bosses[i];
            if (boss == null)
                continue;

            int bossColumn = Mathf.RoundToInt((boss.transform.position.x - gridLeft) / cellSize - 0.5f);
            int bossRow = Mathf.RoundToInt((boss.transform.position.y - gridBottom) / cellSize - 0.5f);
            int width = Mathf.Clamp(bossWidthCells, 1, gridColumns);
            int firstColumn = Mathf.Clamp(bossColumn - width / 2, 0, gridColumns - width);
            for (int column = firstColumn; column < firstColumn + width; column++)
            {
                if (bossRow >= 0 && bossRow < gridRows && column >= 0 && column < gridColumns)
                    occupied[bossRow, column] = true;
            }
        }
    }

    private void ShowArtifactChoices()
    {
        artifactChoices.Clear();
        List<string> pool = GetAllArtifactNames();
        for (int i = pool.Count - 1; i >= 0; i--)
        {
            if (openedChestCount < GetArtifactUnlockChestCount(pool[i]))
                pool.RemoveAt(i);
        }

        // 宝宝蛋每局只允许获得一次；已经在背包中时，不再从普通宝箱候选池出现。
        if (ownedSpecialEggs.Contains(EggType.Baby))
            pool.Remove("宝宝蛋");

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            string temp = pool[i];
            pool[i] = pool[swapIndex];
            pool[swapIndex] = temp;
        }

        for (int i = 0; i < Mathf.Min(3, pool.Count); i++)
            artifactChoices.Add(pool[i]);
        showingArtifactChoices = true;
        selectedArtifactMessage = null;
        PlaySound(MobileBounceAudio.SoundEffect.ArtifactChoice);
        if (canvasUI != null)
            canvasUI.ShowArtifactChoices(artifactChoices, "选择一件神器", ChooseArtifact);
        pausedTimeScaleBeforeArtifact = Mathf.Max(1f, Time.timeScale);
        Time.timeScale = 0f;
    }

    private int GetArtifactUnlockChestCount(string artifactName)
    {
        switch (artifactName)
        {
            case "宝宝蛋":
            case "铁蛋":
            case "火焰煎蛋":
                return 1;
            case "雪球鸡蛋":
            case "分裂鸡蛋":
                return 2;
            case "雷电鸡蛋":
            case "太阳蛋":
                return 4;
            default:
                return 1;
        }
    }

    private List<string> GetAllArtifactNames()
    {
        return new List<string> { "火焰煎蛋", "雪球鸡蛋", "铁蛋", "雷电鸡蛋", "太阳蛋", "宝宝蛋", "分裂鸡蛋" };
    }

    private void OpenArtifactTestMenu()
    {
        artifactChoices.Clear();
        artifactChoices.AddRange(GetAllArtifactNames());
        showingArtifactTestMenu = true;
        selectedArtifactMessage = null;
        PlaySound(MobileBounceAudio.SoundEffect.Click);
        if (canvasUI != null)
            canvasUI.ShowArtifactTestMenu(artifactChoices, ChooseArtifact, CloseArtifactTestMenu);
        pausedTimeScaleBeforeArtifact = Mathf.Max(1f, Time.timeScale);
        Time.timeScale = 0f;
    }

    private void CloseArtifactTestMenu()
    {
        PlaySound(MobileBounceAudio.SoundEffect.Click);
        showingArtifactTestMenu = false;
        if (canvasUI != null)
            canvasUI.HideArtifactPanel();
        Time.timeScale = pausedTimeScaleBeforeArtifact;
    }

    private void ChooseArtifact(string artifactName)
    {
        if (canvasUI == null || !canvasUI.ConsumeSelectionClickSound())
            PlaySound(MobileBounceAudio.SoundEffect.Click);
        if (artifactName == "火焰煎蛋")
        {
            ownedSpecialEggs.Insert(0, EggType.Fire);
        }
        else if (artifactName == "雪球鸡蛋")
        {
            ownedSpecialEggs.Insert(0, EggType.Snow);
        }
        else if (artifactName == "铁蛋")
        {
            ownedSpecialEggs.Insert(0, EggType.Iron);
        }
        else if (artifactName == "雷电鸡蛋")
        {
            ownedSpecialEggs.Insert(0, EggType.Lightning);
        }
        else if (artifactName == "太阳蛋")
        {
            ownedSpecialEggs.Insert(0, EggType.Sun);
        }
        else if (artifactName == "宝宝蛋")
        {
            ownedSpecialEggs.Insert(0, EggType.Baby);
        }
        else if (artifactName == "分裂鸡蛋")
        {
            ownedSpecialEggs.Insert(0, EggType.Split);
        }
        ShowSelectedEggDisplay(artifactName);
        selectedArtifactMessage = "已获得神器：" + artifactName;
        showingArtifactChoices = false;
        showingArtifactTestMenu = false;
        if (canvasUI != null)
            canvasUI.HideArtifactPanel();
        Time.timeScale = pausedTimeScaleBeforeArtifact;
    }

    [Header("三选一图标跳到母鸡身侧 仅视觉")]
    [InspectorName("图标跳跃时间")]
    [Min(0.01f)] public float selectedEggArrivalDuration = 0.45f;
    [InspectorName("图标跳跃高度")]
    [Tooltip("抛物线高度，使用 Canvas 坐标单位；不影响小鸡的尺寸与排列。")]
    [Min(0f)] public float selectedEggArrivalArcHeight = 100f;

    private void ShowSelectedEggDisplay(string artifactName)
    {
        if (launcher == null)
            return;
        int slotIndex = launcher.GetComponentsInChildren<SelectedEggDisplay>(true).Length;
        GameObject displayObject = new GameObject("Selected Egg Display " + (slotIndex + 1) + " " + artifactName);
        displayObject.transform.SetParent(launcher, false);
        SelectedEggDisplay display = displayObject.AddComponent<SelectedEggDisplay>();
        Sprite sprite = null;
        if (canvasUI != null && canvasUI.artifactDefinitions != null)
            foreach (var definition in canvasUI.artifactDefinitions)
                if (definition != null && definition.GameplayKey == artifactName)
                    sprite = definition.icon;
        string templateName = "Egg";
        switch (artifactName)
        {
            case "火焰煎蛋": templateName = "Fire Egg"; break;
            case "雪球鸡蛋": templateName = "Snow Egg"; break;
            case "铁蛋": templateName = "Iron Egg"; break;
            case "雷电鸡蛋": templateName = "Thunder Egg"; break;
            case "太阳蛋": templateName = "Sun Egg"; break;
            case "宝宝蛋": templateName = "Baby Egg"; break;
            case "分裂鸡蛋": templateName = "Split Egg"; break;
        }
        Transform template = FindVisualTemplate(templateName);
        SpriteRenderer source = template != null ? template.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (sprite == null && source != null)
            sprite = source.sprite;
        var companionDefinition = canvasUI != null ? canvasUI.GetArtifactDefinition(artifactName) : null;
        display.Initialize(this, launcher, sprite, slotIndex, companionDefinition);
        if (canvasUI != null)
            canvasUI.FlySelectedIconTo(display, selectedEggArrivalDuration, selectedEggArrivalArcHeight);
    }

    private void ApplyCompanionProjectileAppearance(Transform artwork, EggType type)
    {
        if (artwork == null || canvasUI == null || type == EggType.Normal) return;
        string key = GetEggArtifactKey(type);
        var definition = canvasUI.GetArtifactDefinition(key);
        SpriteRenderer renderer = artwork.GetComponent<SpriteRenderer>();
        if (renderer == null) return;
        SpriteRenderer template = definition.projectileTemplate != null
            ? definition.projectileTemplate.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (definition.projectileSprite != null)
        {
            renderer.sprite = definition.projectileSprite;
            renderer.color = definition.projectileColor;
        }
        else if (template != null)
        {
            renderer.sprite = template.sprite;
            renderer.color = template.color * definition.projectileColor;
        }
        artwork.localScale = new Vector3(definition.projectileVisualScale.x, definition.projectileVisualScale.y, 1f);
        artwork.localPosition = definition.projectileVisualOffset;
    }

    private static string GetEggArtifactKey(EggType type)
    {
        switch (type)
        {
            case EggType.Fire: return "火焰煎蛋";
            case EggType.Snow: return "雪球鸡蛋";
            case EggType.Iron: return "铁蛋";
            case EggType.Lightning: return "雷电鸡蛋";
            case EggType.Sun: return "太阳蛋";
            case EggType.Baby: return "宝宝蛋";
            case EggType.Split: return "分裂鸡蛋";
            default: return "普通鸡蛋";
        }
    }

    private bool IsFox(GameObject candidate)
    {
        return candidate != null && (candidate.GetComponent<Brick>() != null ||
            candidate.GetComponent<ShooterEnemy>() != null ||
            candidate.GetComponent<DashEnemy>() != null ||
            candidate.GetComponent<TankEnemy>() != null ||
            candidate.GetComponent<BossEnemy>() != null);
    }

    public bool IsFoxBurning(GameObject fox)
    {
        // Burn resolution clears the set before dealing damage; include that damage source.
        return fox != null && (burningFoxes.Contains(fox) || burningDamageTarget == fox);
    }

    public void RegisterBurningFox(GameObject fox)
    {
        if (!IsFox(fox) || defeatedFoxes.Contains(fox))
            return;

        if (!burningFoxes.Contains(fox))
        {
            FoxBurnTint tint = fox.GetComponent<FoxBurnTint>();
            if (tint == null) tint = fox.AddComponent<FoxBurnTint>();
            tint.enabled = true;
            tint.Initialize(this);

            GameObject flame = new GameObject("Burning Flame");
            flame.transform.SetParent(fox.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            SpriteRenderer flameRenderer = flame.AddComponent<SpriteRenderer>();
            flameRenderer.sprite = CreateFlameSprite();
            flameRenderer.color = new Color(1f, 0.35f, 0.05f, 0.95f);
            flameRenderer.sortingOrder = -2;
            ApplyVisualTemplate(flame, "Burning Flame", Vector3.one * 1.35f);
            burningFlames[fox] = flame;
            StartCoroutine(AnimateBurningFlame(flame));
        }

        burningFoxes.Add(fox);
        fox.GetComponent<FoxHitTint>()?.Clear();
    }

    private void RestoreFoxColor(GameObject fox)
    {
        if (fox != null)
        {
            FoxBurnTint tint = fox.GetComponent<FoxBurnTint>();
            if (tint != null) tint.Clear();
        }

        if (fox != null && burningFlames.TryGetValue(fox, out GameObject flame))
        {
            if (flame != null)
                Destroy(flame);
            burningFlames.Remove(fox);
        }
    }

    private IEnumerator AnimateBurningFlame(GameObject flame)
    {
        float elapsed = 0f;
        while (flame != null)
        {
            elapsed += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(elapsed * 12f) * 0.12f;
            flame.transform.localScale = Vector3.one * (1.35f * pulse);
            yield return null;
        }
    }

    private void ResolveBurningFoxes()
    {
        if (burningFoxes.Count == 0)
            return;

        List<GameObject> burning = new List<GameObject>(burningFoxes);
        burningFoxes.Clear();
        for (int i = 0; i < burning.Count; i++)
        {
            GameObject fox = burning[i];
            if (!IsFox(fox))
            {
                continue;
            }

            RestoreFoxColor(fox);
            if (defeatedFoxes.Contains(fox)) continue;
            burningDamageTarget = fox;
            try
            {
                ApplyFoxDamage(fox, GetPlayerBaseDamage());
            }
            finally { burningDamageTarget = null; }
        }
    }

    private void ApplyFoxDamage(GameObject fox, int damage)
    {
        if (fox == null)
            return;

        Brick brick = fox.GetComponent<Brick>();
        if (brick != null) { brick.TakeDamage(damage); return; }
        ShooterEnemy shooter = fox.GetComponent<ShooterEnemy>();
        if (shooter != null) { shooter.TakeDamage(damage); return; }
        DashEnemy dash = fox.GetComponent<DashEnemy>();
        if (dash != null) { dash.TakeDamage(damage); return; }
        TankEnemy tank = fox.GetComponent<TankEnemy>();
        if (tank != null) tank.TakeDamage(damage);
        BossEnemy boss = fox.GetComponent<BossEnemy>();
        if (boss != null) boss.TakeDamage(damage);
    }

    public void PlayFoxDamageFlash(GameObject fox)
    {
        if (fox == null || !IsFox(fox) || defeatedFoxes.Contains(fox)) return;
        FoxHitTint tint = fox.GetComponent<FoxHitTint>();
        if (tint == null) tint = fox.AddComponent<FoxHitTint>();
        tint.Play(this);
    }

    public void PlayFoxHitAnimation(GameObject fox)
    {
        if (fox == null || defeatedFoxes.Contains(fox))
            return;

        Transform foxTransform = fox.transform;
        if (foxHitAnimations.TryGetValue(foxTransform, out Coroutine previous) && previous != null)
            StopCoroutine(previous);

        if (!foxHitBaseScales.ContainsKey(foxTransform))
        {
            foxHitBaseScales[foxTransform] = foxTransform.localScale;
            foxHitBasePositions[foxTransform] = foxTransform.localPosition;
        }

        foxHitAnimations[foxTransform] = StartCoroutine(AnimateFoxHit(
            foxTransform,
            foxHitBaseScales[foxTransform],
            foxHitBasePositions[foxTransform]));
    }

    public void PlayObjectHitAnimation(GameObject target)
    {
        PlayFoxHitAnimation(target);
    }

    private IEnumerator AnimateFoxHit(Transform foxTransform, Vector3 baseScale, Vector3 basePosition)
    {
        if (foxTransform == null)
            yield break;

        const float jumpDuration = 0.08f;
        const float settleDuration = 0.1f;

        float elapsed = 0f;
        while (elapsed < jumpDuration && foxTransform != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / jumpDuration);
            foxTransform.localScale = Vector3.Lerp(baseScale, new Vector3(baseScale.x * 0.82f, baseScale.y * 1.16f, baseScale.z), t);
            foxTransform.localPosition = basePosition + Vector3.up * (0.08f * Mathf.Sin(t * Mathf.PI * 0.5f));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < settleDuration && foxTransform != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / settleDuration);
            foxTransform.localScale = Vector3.Lerp(new Vector3(baseScale.x * 0.82f, baseScale.y * 1.16f, baseScale.z), new Vector3(baseScale.x * 1.08f, baseScale.y * 0.92f, baseScale.z), t);
            foxTransform.localPosition = Vector3.Lerp(basePosition + Vector3.up * 0.08f, basePosition, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < enemyHitRecoveryDelay && foxTransform != null)
        {
            elapsed += Time.deltaTime;
            foxTransform.localScale = new Vector3(baseScale.x * 1.08f, baseScale.y * 0.92f, baseScale.z);
            foxTransform.localPosition = basePosition;
            yield return null;
        }

        float recoverDuration = Mathf.Max(0.01f, enemyHitRecoveryDuration);
        elapsed = 0f;
        while (elapsed < recoverDuration && foxTransform != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / recoverDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            foxTransform.localScale = Vector3.Lerp(new Vector3(baseScale.x * 1.08f, baseScale.y * 0.92f, baseScale.z), baseScale, eased);
            foxTransform.localPosition = basePosition;
            yield return null;
        }

        if (foxTransform != null)
        {
            foxTransform.localScale = baseScale;
            foxTransform.localPosition = basePosition;
            foxHitAnimations.Remove(foxTransform);
            foxHitBaseScales.Remove(foxTransform);
            foxHitBasePositions.Remove(foxTransform);
        }
    }

    private void ApplyLightningChain(GameObject sourceFox)
    {
        if (sourceFox == null)
            return;

        List<GameObject> nearbyFoxes = new List<GameObject>();
        float lightningRangeWorld = lightningRange * GetGridCellSize();
        float nearestDistance = lightningRangeWorld * lightningRangeWorld;
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            AddLightningTarget(bricks[i] != null ? bricks[i].gameObject : null, sourceFox, nearestDistance, nearbyFoxes);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            AddLightningTarget(shooters[i] != null ? shooters[i].gameObject : null, sourceFox, nearestDistance, nearbyFoxes);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            AddLightningTarget(dashEnemies[i] != null ? dashEnemies[i].gameObject : null, sourceFox, nearestDistance, nearbyFoxes);
        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tanks.Length; i++)
            AddLightningTarget(tanks[i] != null ? tanks[i].gameObject : null, sourceFox, nearestDistance, nearbyFoxes);
        BossEnemy[] bosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < bosses.Length; i++)
            AddLightningTarget(bosses[i] != null ? bosses[i].gameObject : null, sourceFox, nearestDistance, nearbyFoxes);

        if (nearbyFoxes.Count > 0)
        {
            GameObject chainedFox = nearbyFoxes[Random.Range(0, nearbyFoxes.Count)];
            int chainDamage = Mathf.Max(1, Mathf.RoundToInt(GetPlayerBaseDamage() * lightningDamageMultiplier));
            CreateThunderArcEffect(sourceFox.transform.position, chainedFox.transform.position);
            PlaySound(MobileBounceAudio.SoundEffect.ThunderChain);
            ApplyFoxDamage(chainedFox, chainDamage);
        }
    }

    private void CreateThunderArcEffect(Vector3 start, Vector3 end)
    {
        Vector2 delta = end - start;
        float distance = delta.magnitude;
        if (distance <= 0.01f)
            return;

        GameObject arc = new GameObject("Thunder Arc");
        arc.transform.position = (start + end) * 0.5f;
        arc.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        SpriteRenderer renderer = arc.AddComponent<SpriteRenderer>();
        renderer.sprite = CreateSprite(new Color(1f, 0.92f, 0.2f, 1f));
        ApplyVisualTemplate(arc, "Thunder Arc", Vector3.one);
        Vector3 arcScale = GetConfiguredVisualTemplateScale("Thunder Arc", new Vector3(1f, 0.12f, 1f));
        arcScale.x = Mathf.Max(0.001f, Mathf.Abs(arcScale.x));
        arcScale.y = Mathf.Max(0.001f, Mathf.Abs(arcScale.y));
        arc.transform.localScale = arcScale;
        Transform arcTemplate = FindVisualTemplate("Thunder Arc");
        SpriteRenderer templateRenderer = arcTemplate != null ? arcTemplate.GetComponent<SpriteRenderer>() : null;
        renderer.drawMode = templateRenderer != null ? templateRenderer.drawMode : SpriteDrawMode.Tiled;
        if (renderer.drawMode != SpriteDrawMode.Tiled && renderer.drawMode != SpriteDrawMode.Sliced)
            renderer.drawMode = SpriteDrawMode.Tiled;
        if (templateRenderer != null)
        {
            renderer.tileMode = templateRenderer.tileMode;
            renderer.adaptiveModeThreshold = templateRenderer.adaptiveModeThreshold;
        }
        // 保留素材库的 Scale；Width 只负责把 Tiled 闪电铺满两只狐狸之间的距离。
        renderer.size = new Vector2(distance / arcScale.x, 1f);
        renderer.sortingOrder = 350;
        StartCoroutine(AnimateThunderArc(arc));
    }

    private IEnumerator AnimateThunderArc(GameObject arc)
    {
        float duration = Mathf.Max(0.01f, thunderArcDuration);
        int flipCount = Mathf.Max(0, thunderArcFlipCount);
        float interval = duration / Mathf.Max(1, flipCount + 1);
        SpriteRenderer renderer = arc != null ? arc.GetComponent<SpriteRenderer>() : null;

        for (int i = 0; i < flipCount + 1; i++)
        {
            yield return new WaitForSecondsRealtime(interval);
            if (arc == null)
                yield break;

            if (renderer != null && i < flipCount)
                renderer.flipX = !renderer.flipX;
        }

        if (arc != null)
            Destroy(arc);
    }

    private void AddLightningTarget(GameObject candidate, GameObject sourceFox, float maxDistance, List<GameObject> nearbyFoxes)
    {
        if (candidate == null || candidate == sourceFox || candidate.GetComponent<BossEnemy>() != null || defeatedFoxes.Contains(candidate))
            return;

        float distance = (candidate.transform.position - sourceFox.transform.position).sqrMagnitude;
        if (distance <= maxDistance)
            nearbyFoxes.Add(candidate);
    }

    private void TryCreateSunlight(GameObject sourceFox)
    {
        if (sourceFox == null || Random.value > sunlightTriggerChance)
            return;

        float cellSize = GetGridCellSize();
        float beamWidth = Mathf.Max(0.01f, sunlightWidth) * cellSize;
        float sourceX = sourceFox.transform.position.x;
        float gridBottom = GetEffectiveGridBottomY();
        float gridTop = gridBottom + cellSize * gridRows;
        float beamHeight = Mathf.Max(cellSize, gridTop - gridBottom);
        CreateSunlightEffect(sourceX, gridBottom + beamHeight * 0.5f, beamHeight, beamWidth);
        PlaySound(MobileBounceAudio.SoundEffect.SunLaser);

        int sunlightDamage = Mathf.Max(1, Mathf.RoundToInt(GetPlayerBaseDamage() * sunlightDamageMultiplier));
        ApplySunlightDamage(sourceX, beamWidth, gridBottom, gridTop, sunlightDamage);
    }

    private void ApplySunlightDamage(float sourceX, float beamWidth, float gridBottom, float gridTop, int damage)
    {
        List<GameObject> targets = new List<GameObject>();
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            AddSunlightTarget(bricks[i] != null ? bricks[i].gameObject : null, sourceX, beamWidth, gridBottom, gridTop, targets);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            AddSunlightTarget(shooters[i] != null ? shooters[i].gameObject : null, sourceX, beamWidth, gridBottom, gridTop, targets);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            AddSunlightTarget(dashEnemies[i] != null ? dashEnemies[i].gameObject : null, sourceX, beamWidth, gridBottom, gridTop, targets);
        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tanks.Length; i++)
            AddSunlightTarget(tanks[i] != null ? tanks[i].gameObject : null, sourceX, beamWidth, gridBottom, gridTop, targets);
        BossEnemy[] bosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < bosses.Length; i++)
            AddSunlightTarget(bosses[i] != null ? bosses[i].gameObject : null, sourceX, beamWidth, gridBottom, gridTop, targets);

        for (int i = 0; i < targets.Count; i++)
            ApplyFoxDamage(targets[i], damage);
    }

    private void AddSunlightTarget(GameObject candidate, float sourceX, float beamWidth, float gridBottom, float gridTop, List<GameObject> targets)
    {
        if (candidate == null || candidate.GetComponent<BossEnemy>() != null || defeatedFoxes.Contains(candidate))
            return;

        Vector3 position = candidate.transform.position;
        if (position.y >= gridBottom && position.y <= gridTop && Mathf.Abs(position.x - sourceX) <= beamWidth * 0.5f)
            targets.Add(candidate);
    }

    private void CreateSunlightEffect(float x, float centerY, float height, float width)
    {
        GameObject beam = new GameObject("Sunlight Beam");
        beam.transform.position = new Vector3(x, centerY, 0f);
        SpriteRenderer renderer = beam.AddComponent<SpriteRenderer>();
        renderer.sprite = CreateSprite(new Color(1f, 0.85f, 0.2f, 0.7f));
        ApplyVisualTemplate(beam, "Sunlight Beam", Vector3.one);
        Vector2 librarySize = renderer.size;
        if (librarySize.x <= 0.001f || librarySize.y <= 0.001f)
            librarySize = Vector2.one;
        renderer.drawMode = SpriteDrawMode.Tiled;
        // 把素材库根物体和所有子物体当成一个整体缩放，子图的位置、大小和动画都会同步变化。
        beam.transform.localScale = new Vector3(
            width / librarySize.x,
            height / librarySize.y,
            1f);
        renderer.sortingOrder = 250;
        StartCoroutine(AnimateSunlightEffect(beam));
    }

    private IEnumerator AnimateSunlightEffect(GameObject beam)
    {
        float duration = Mathf.Max(0.01f, sunlightDuration);
        float growDuration = Mathf.Min(duration, Mathf.Max(0.01f, sunlightGrowDuration));
        Vector3 targetScale = beam.transform.localScale;
        beam.transform.localScale = new Vector3(targetScale.x, targetScale.y * 0.05f, targetScale.z);
        SpriteRenderer[] renderers = beam.GetComponentsInChildren<SpriteRenderer>(true);
        float[] originalAlphas = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originalAlphas[i] = renderers[i].color.a;

        float elapsed = 0f;
        while (elapsed < duration && beam != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float growT = Mathf.Clamp01(elapsed / growDuration);
            growT = growT * growT * (3f - 2f * growT);
            beam.transform.localScale = new Vector3(targetScale.x, Mathf.Lerp(targetScale.y * 0.05f, targetScale.y, growT), targetScale.z);

            float alphaMultiplier = elapsed < growDuration
                ? Mathf.Lerp(0.35f, 1f, growT)
                : 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(elapsed * sunlightFlashSpeed));
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;
                Color color = renderers[i].color;
                color.a = originalAlphas[i] * alphaMultiplier;
                renderers[i].color = color;
            }

            yield return null;
        }

        if (beam != null)
            Destroy(beam);
    }

    public void MarkFoxDefeated(GameObject fox)
    {
        if (!IsFox(fox) || defeatedFoxes.Contains(fox))
            return;

        RestoreFoxColor(fox);
        burningFoxes.Remove(fox);

        PlaySound(MobileBounceAudio.SoundEffect.FoxDead);

        bool defeatedBoss = fox.GetComponent<BossEnemy>() != null;
        if (defeatedBoss)
        {
            gameWon = true;
            bossVictoryPending = true;
            if (canvasUI != null)
                canvasUI.SetGameOverMessage(true, true);
            SetAimVisible(false);
        }

        defeatedFoxes.Add(fox);

        // Stop hit recovery before starting the independent death flight.
        Transform foxTransform = fox.transform;
        if (foxHitAnimations.TryGetValue(foxTransform, out Coroutine hitAnimation) && hitAnimation != null)
            StopCoroutine(hitAnimation);
        foxHitAnimations.Remove(foxTransform);
        if (foxHitBaseScales.TryGetValue(foxTransform, out Vector3 restingScale))
            foxTransform.localScale = restingScale;
        if (foxHitBasePositions.TryGetValue(foxTransform, out Vector3 restingPosition))
            foxTransform.localPosition = restingPosition;
        foxHitBaseScales.Remove(foxTransform);
        foxHitBasePositions.Remove(foxTransform);

        Collider2D collider = fox.GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;

        SpriteRenderer renderer = fox.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.sortingOrder = EggSortingOrder - 1;
        }

        SpriteRenderer[] childRenderers = fox.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < childRenderers.Length; i++)
        {
            if (childRenderers[i] == null || childRenderers[i] == renderer)
                continue;

            // Keep custom artwork, but hide all legacy child health bars.
            if (childRenderers[i].gameObject.name.Contains("Health Bar"))
            {
                childRenderers[i].enabled = false;
                continue;
            }

            childRenderers[i].sortingOrder = EggSortingOrder - 1;
        }

        foreach (Collider2D part in fox.GetComponentsInChildren<Collider2D>(true))
            part.enabled = false;
        foreach (HealthBarFollower bar in UnityEngine.Object.FindObjectsByType<HealthBarFollower>(FindObjectsSortMode.None))
            if (bar.Target == fox.transform)
            {
                bar.gameObject.SetActive(false);
                Destroy(bar.gameObject);
            }
        Vector2 flightDirection = foxImpactDirections.TryGetValue(fox, out Vector2 incoming) ? incoming : Vector2.up;
        foxImpactDirections.Remove(fox);
        if (burningDamageTarget == fox)
        {
            fox.AddComponent<FoxBurnDeath>().Initialize(foxBurnBlockColor, foxBurnBlockSize,
                foxBurnDissolveDuration, foxBurnBlockRiseSpeed, foxBurnBlockSpread);
            return;
        }
        fox.AddComponent<FoxDeathFlight>().Initialize(flightDirection, foxDeathFlySpeed,
            foxDeathFlyAcceleration, foxDeathSpinSpeed, foxDeathMaxFlightTime,
            foxDeathFadeDelay, foxDeathFadeDuration);
    }

    private void DefeatAllRemainingEnemies()
    {
        const int lethalDamage = int.MaxValue;

        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            if (bricks[i] != null)
                bricks[i].TakeDamage(lethalDamage);

        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            if (shooters[i] != null)
                shooters[i].TakeDamage(lethalDamage);

        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            if (dashEnemies[i] != null)
                dashEnemies[i].TakeDamage(lethalDamage);

        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tanks.Length; i++)
            if (tanks[i] != null)
                tanks[i].TakeDamage(lethalDamage);
    }

    private IEnumerator AnimateFoxSquash(GameObject fox, Vector3 originalScale, Vector3 originalPosition)
    {
        float duration = Mathf.Max(0f, enemyDeathSquashDuration);
        Vector3 targetScale = new Vector3(originalScale.x, originalScale.y * 0.5f, originalScale.z);
        Vector3 targetPosition = originalPosition + Vector3.down * Mathf.Abs(originalScale.y) * 0.25f;
        if (duration <= 0f)
        {
            if (fox != null)
            {
                fox.transform.localScale = targetScale;
                fox.transform.position = targetPosition;
            }
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration && fox != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            fox.transform.localScale = Vector3.Lerp(originalScale, targetScale, t);
            fox.transform.position = Vector3.Lerp(originalPosition, targetPosition, t);
            yield return null;
        }

        if (fox != null)
        {
            fox.transform.localScale = targetScale;
            fox.transform.position = targetPosition;
        }
    }

    private IEnumerator CleanupDefeatedFoxes()
    {
        float duration = Mathf.Max(0f, enemyDeathShrinkDuration);
        List<GameObject> corpses = new List<GameObject>(defeatedFoxes);
        corpses.RemoveAll(corpse => corpse != null && (corpse.GetComponent<FoxDeathFlight>() != null
            || corpse.GetComponent<FoxBurnDeath>() != null));
        Dictionary<GameObject, Vector3> startScales = new Dictionary<GameObject, Vector3>();
        Dictionary<GameObject, Vector3> startPositions = new Dictionary<GameObject, Vector3>();
        for (int i = 0; i < corpses.Count; i++)
        {
            if (corpses[i] != null)
            {
                startScales[corpses[i]] = corpses[i].transform.localScale;
                startPositions[corpses[i]] = corpses[i].transform.position;
            }
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            for (int i = 0; i < corpses.Count; i++)
            {
                GameObject corpse = corpses[i];
                if (corpse == null || !startScales.ContainsKey(corpse))
                    continue;

                corpse.transform.localScale = Vector3.Lerp(startScales[corpse], Vector3.zero, t);
                corpse.transform.position = startPositions[corpse] + Vector3.down * (t * 0.15f);
            }
            yield return null;
        }

        for (int i = 0; i < corpses.Count; i++)
        {
            if (corpses[i] != null)
                Destroy(corpses[i]);
        }
        defeatedFoxes.RemoveAll(corpse => corpse == null || corpses.Contains(corpse));
    }

    private IEnumerator AnimateFoxShrinkAndDestroy(GameObject fox)
    {
        if (fox == null)
            yield break;

        Vector3 startScale = fox.transform.localScale;
        Vector3 startPosition = fox.transform.position;
        float duration = Mathf.Max(0f, enemyDeathShrinkDuration);
        float elapsed = 0f;
        while (elapsed < duration && fox != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            fox.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            fox.transform.position = startPosition + Vector3.down * (t * 0.15f);
            yield return null;
        }

        if (fox != null)
            Destroy(fox);
    }

    private void EnsureGameBackground()
    {
        GameObject backgroundObject = GameObject.Find("Game Background Runtime");
        if (backgroundObject == null)
            backgroundObject = new GameObject("Game Background Runtime");

        SpriteRenderer renderer = backgroundObject.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = backgroundObject.AddComponent<SpriteRenderer>();

        SpriteRenderer libraryRenderer = null;
        if (gameBackgroundSprite == null)
        {
            MobileBounceVisualLibrary library = visualLibrary != null
                ? visualLibrary
                : FindFirstObjectByType<MobileBounceVisualLibrary>();
            Transform template = library != null ? library.transform.Find("Game Background") : null;
            libraryRenderer = template != null ? template.GetComponent<SpriteRenderer>() : null;
            if (libraryRenderer != null)
                renderer.sprite = libraryRenderer.sprite;
        }
        else
        {
            renderer.sprite = gameBackgroundSprite;
        }

        if (renderer.sprite == null)
            renderer.sprite = CreateSprite(Color.white);

        renderer.color = gameBackgroundSprite == null && libraryRenderer != null
            ? libraryRenderer.color
            : gameBackgroundColor;
        renderer.sortingOrder = gameBackgroundSortingOrder;
        backgroundObject.transform.position = gameBackgroundPosition;

        Vector2 targetSize = new Vector2(Mathf.Max(0.01f, gameBackgroundSize.x), Mathf.Max(0.01f, gameBackgroundSize.y));
        Vector2 sourceSize = renderer.sprite.bounds.size;
        backgroundObject.transform.localScale = new Vector3(
            targetSize.x / Mathf.Max(0.01f, sourceSize.x),
            targetSize.y / Mathf.Max(0.01f, sourceSize.y),
            1f);
        BindBattleArtwork(backgroundObject, "Game Background");
        BattleSceneLayout layout = GetComponentInChildren<BattleSceneLayout>(true);
        if (layout != null) ApplySceneArtHandle(backgroundObject.transform, layout.background);
    }

    private void CreateBoardWalls()
    {
        float effectiveGridBottomY = GetEffectiveGridBottomY();
        float gridHeight = GetGridCellSize() * gridRows;
        float gridTop = effectiveGridBottomY + gridHeight;
        float gridCenterY = effectiveGridBottomY + gridHeight * 0.5f;
        CreateWall("Left Wall", new Vector2(-boardHalfWidth, gridCenterY), new Vector2(Mathf.Max(0.01f, sideWallThickness), gridHeight));
        CreateWall("Right Wall", new Vector2(boardHalfWidth, gridCenterY), new Vector2(Mathf.Max(0.01f, sideWallThickness), gridHeight));
        // The top remains a physical boundary without visible fence artwork.
        CreateWall("Top Wall", new Vector2(0f, gridTop), new Vector2(boardHalfWidth * 2f, Mathf.Max(0.01f, topWallThickness)));
    }

    private void CreateWall(string name, Vector2 position, Vector2 size, FenceSettings fence = null, string templateName = null)
    {
        // Physics stays at unit scale; artwork is a separate child.
        GameObject wall = new GameObject(name);
        wall.transform.position = position;
        BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
        collider.size = size;
        PhysicsMaterial2D material = new PhysicsMaterial2D(name + " Bouncy Material") { bounciness = 1f, friction = 0f };
        collider.sharedMaterial = material;
        if (fence == null) return;
        BattleSceneLayout sceneLayout = GetComponentInChildren<BattleSceneLayout>(true);
        Transform sceneFence = sceneLayout != null
            ? (templateName == "Left Fence" ? sceneLayout.leftFence : templateName == "Right Fence" ? sceneLayout.rightFence : null)
            : null;
        Transform sceneArtwork = sceneFence != null ? sceneFence.Find("Preview Artwork") : null;
        SpriteRenderer sceneRenderer = sceneArtwork != null ? sceneArtwork.GetComponent<SpriteRenderer>() : null;
        if (sceneRenderer != null && sceneRenderer.sprite != null)
        {
            // Copy the authored Scene appearance in world space, including its exact
            // scale and rotation. Do not tile it or fit it to the collision bounds again.
            GameObject sceneCopy = Instantiate(sceneArtwork.gameObject, wall.transform, true);
            sceneCopy.name = "Artwork";
            sceneCopy.SetActive(true);
            sceneCopy.GetComponent<SpriteRenderer>().enabled = true;
            return;
        }
        Transform template = FindVisualTemplate(templateName);
        SpriteRenderer source = template != null ? template.GetComponent<SpriteRenderer>() : null;
        GameObject art = new GameObject("Artwork");
        art.transform.SetParent(wall.transform, false);
        SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
        renderer.sprite = fence.sprite != null ? fence.sprite : source != null ? source.sprite : CreateSprite(Color.white);
        renderer.color = fence.sprite == null && source != null ? source.color * fence.color : fence.color;
        renderer.flipX = fence.flipX;
        renderer.sortingOrder = fence.sortingOrder;
        Vector2 displaySize = new Vector2(fence.visualSize.x > 0f ? fence.visualSize.x : size.x, fence.visualSize.y > 0f ? fence.visualSize.y : size.y);
        Bounds visibleBounds = GetFenceVisibleBounds(renderer.sprite);
        bool top = templateName == "Top Fence";
        bool horizontalSource = visibleBounds.size.x >= visibleBounds.size.y;
        float angle = autoOrientFences ? (top == horizontalSource ? 0f : 90f) : (top ? topFenceRotation : 0f);
        bool quarterTurn = Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)) > 0.999f;
        if (quarterTurn)
            displaySize = new Vector2(displaySize.y, displaySize.x);
        Vector2 nativeSize = visibleBounds.size;
        if (fence.preserveAspect)
        {
            float length = top ? (fence.visualSize.x > 0f ? fence.visualSize.x : size.x)
                : (fence.visualSize.y > 0f ? fence.visualSize.y : size.y);
            float nativeLength = (top != quarterTurn) ? nativeSize.x : nativeSize.y;
            float uniformScale = length / Mathf.Max(0.001f, nativeLength);
            displaySize = nativeSize * uniformScale;
        }
        art.transform.localScale = new Vector3(displaySize.x / Mathf.Max(0.001f, nativeSize.x), displaySize.y / Mathf.Max(0.001f, nativeSize.y), 1f);
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        art.transform.localRotation = rotation;
        Vector3 center = visibleBounds.center;
        if (renderer.flipX) center.x = -center.x;
        art.transform.localPosition = (Vector3)fence.visualOffset - rotation * Vector3.Scale(center, art.transform.localScale);
        if (!top && fence.preserveAspect && !renderer.sprite.packed)
            TileSideFence(renderer, visibleBounds, fence, size.y, quarterTurn);
        var fenceArtSettings = visualLibrary != null ? visualLibrary.GetBattleArt(templateName) : null;
        if (fenceArtSettings != null)
        {
            art.transform.localPosition += fenceArtSettings.visualOffset;
            art.transform.localScale = Vector3.Scale(art.transform.localScale,
                new Vector3(Mathf.Max(0.001f, fenceArtSettings.sizeMultiplier.x), Mathf.Max(0.001f, fenceArtSettings.sizeMultiplier.y), 1f));
        }
        BattleSceneLayout layout = GetComponentInChildren<BattleSceneLayout>(true);
        if (layout != null) ApplySceneArtHandle(art.transform, top ? layout.topFence : templateName == "Left Fence" ? layout.leftFence : layout.rightFence);
        if (top) SetupTopFenceBurrow(renderer, visibleBounds);
    }

    // Scale the artwork, then repeat the strip to retain full wall coverage.
    // Repeat one post cell with adjoining edges, never overlapping complete strips.
    private void TileSideFence(SpriteRenderer original, Bounds bounds, FenceSettings settings, float wallHeight, bool quarterTurn)
    {
        Sprite source = original.sprite;
        Transform root = original.transform;
        float scale = Mathf.Max(0.01f, root.localScale.x * sideFenceArtworkScale);
        float ppu = source.pixelsPerUnit;
        Vector2 pixelMin = (Vector2)bounds.min * ppu + source.pivot + source.rect.position;
        Vector2 pixelSize = (Vector2)bounds.size * ppu;
        Rect strip = new Rect(pixelMin, pixelSize);
        float nativeLength = quarterTurn ? bounds.size.x : bounds.size.y;
        int sourcePosts = Mathf.Max(1, sideFenceSourcePostCount);
        float cellNativeLength = nativeLength / sourcePosts;
        float desiredHeight = cellNativeLength * scale;
        float coverage = settings.visualSize.y > 0f ? settings.visualSize.y : wallHeight;
        int count = Mathf.Clamp(Mathf.RoundToInt(coverage / Mathf.Max(0.001f, desiredHeight)), 1, 256);
        float sectionHeight = coverage / count;
        // Choose an interior cell so the source's first/last post padding is excluded.
        Rect cell = strip;
        int sourceIndex = sourcePosts / 2;
        if (quarterTurn)
        {
            cell.width = strip.width / sourcePosts;
            cell.x += sourceIndex * cell.width;
        }
        else
        {
            cell.height = strip.height / sourcePosts;
            cell.y += sourceIndex * cell.height;
        }
        Sprite slice = Sprite.Create(source.texture, cell, Vector2.one * 0.5f, ppu, 0, SpriteMeshType.FullRect);
        ownedFenceSprites.Add(slice);
        original.enabled = false;
        root.localPosition = settings.visualOffset;
        root.localScale = Vector3.one;
        Quaternion rotation = root.localRotation;
        root.localRotation = Quaternion.identity;
        for (int i = 0; i < count; i++)
        {
            GameObject part = new GameObject("Fence Section " + (i + 1));
            part.transform.SetParent(root, false);
            part.transform.localPosition = new Vector3(0f, -coverage * 0.5f + (i + 0.5f) * sectionHeight, 0f);
            part.transform.localRotation = rotation;
            float lengthScale = sectionHeight / Mathf.Max(0.001f, cellNativeLength);
            part.transform.localScale = quarterTurn ? new Vector3(lengthScale, scale, 1f) : new Vector3(scale, lengthScale, 1f);
            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = slice;
            renderer.color = original.color;
            renderer.flipX = original.flipX;
            renderer.sortingOrder = original.sortingOrder;
        }
    }

    private readonly List<Sprite> ownedFenceSprites = new List<Sprite>();

    private Transform topFenceArtwork;
    private Vector3 topFenceHome;
    private float topFenceBurrowDistance;
    private Material topFenceBurrowMaterial;
    private int activeFoxSpawnAnimations;

    private void SetupTopFenceBurrow(SpriteRenderer renderer, Bounds visibleBounds)
    {
        topFenceArtwork = renderer.transform;
        topFenceHome = topFenceArtwork.localPosition;
        Vector3 low = new Vector3(float.PositiveInfinity, float.PositiveInfinity, 0f);
        Vector3 high = new Vector3(float.NegativeInfinity, float.NegativeInfinity, 0f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = topFenceArtwork.TransformPoint(new Vector3((i & 1) == 0 ? visibleBounds.min.x : visibleBounds.max.x,
                (i & 2) == 0 ? visibleBounds.min.y : visibleBounds.max.y, 0f));
            low = Vector3.Min(low, p); high = Vector3.Max(high, p);
        }
        topFenceBurrowDistance = high.y - low.y + 0.02f;
        Shader shader = Resources.Load<Shader>("TopFenceBurrow");
        if (shader == null) return;
        topFenceBurrowMaterial = new Material(shader);
        topFenceBurrowMaterial.SetFloat("_GroundY", low.y - 0.005f);
        renderer.sharedMaterial = topFenceBurrowMaterial;
    }

    private IEnumerator SlideTopFence(bool hide)
    {
        if (!animateTopFenceOnSpawn || topFenceArtwork == null || topFenceBurrowMaterial == null) yield break;
        Vector3 destination = topFenceHome + (hide ? Vector3.down * topFenceBurrowDistance : Vector3.zero);
        while (topFenceArtwork != null && (topFenceArtwork.localPosition - destination).sqrMagnitude > 0.000001f)
        {
            topFenceArtwork.localPosition = Vector3.MoveTowards(topFenceArtwork.localPosition, destination,
                Mathf.Max(0.01f, topFenceSlideSpeed) * Time.deltaTime);
            yield return null;
        }
        if (topFenceArtwork != null) topFenceArtwork.localPosition = destination;
    }

    private IEnumerator CreateInitialFoxesWithFence()
    {
        isAdvancingTurn = true;
        yield return SlideTopFence(true);
        CreateBricks();
        while (activeFoxSpawnAnimations > 0) yield return null;
        yield return SlideTopFence(false);
        isAdvancingTurn = false;
    }

    private readonly Dictionary<Sprite, Bounds> fenceVisibleBounds = new Dictionary<Sprite, Bounds>();

    public Bounds GetFenceVisibleBounds(Sprite sprite)
    {
        if (fenceVisibleBounds.TryGetValue(sprite, out Bounds cached)) return cached;
        Bounds result = sprite.bounds;
        // Read via GPU once per sprite, without changing source pixels or Read/Write import settings.
        // Atlas-packed sprites use their imported mesh bounds instead of sampling another atlas region.
        if (!sprite.packed)
        {
            Texture2D texture = sprite.texture;
            RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Texture2D readable = null;
            try
            {
                Graphics.Blit(texture, temporary);
                RenderTexture.active = temporary;
                readable = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                readable.Apply();
                Color32[] pixels = readable.GetPixels32();
                Rect rect = sprite.rect;
                int minX = (int)rect.xMax, minY = (int)rect.yMax, maxX = -1, maxY = -1;
                for (int y = Mathf.Max(0, (int)rect.yMin); y < Mathf.Min(texture.height, (int)rect.yMax); y++)
                for (int x = Mathf.Max(0, (int)rect.xMin); x < Mathf.Min(texture.width, (int)rect.xMax); x++)
                {
                    if (pixels[y * texture.width + x].a < 16) continue;
                    minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y);
                }
                if (maxX >= minX && maxY >= minY)
                {
                    Vector2 centerPixels = new Vector2((minX + maxX + 1) * 0.5f - rect.xMin, (minY + maxY + 1) * 0.5f - rect.yMin);
                    result = new Bounds((centerPixels - sprite.pivot) / sprite.pixelsPerUnit,
                        new Vector3(maxX - minX + 1, maxY - minY + 1, 0f) / sprite.pixelsPerUnit);
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
                if (readable != null)
                {
                    if (Application.isPlaying) Destroy(readable);
                    else DestroyImmediate(readable);
                }
            }
        }
        fenceVisibleBounds[sprite] = result;
        return result;
    }

    public Rect GetBattleBoardRect()
    {
        return new Rect(-boardHalfWidth, GetEffectiveGridBottomY(), boardHalfWidth * 2f, GetGridCellSize() * gridRows);
    }

    private void ApplySceneArtHandle(Transform artwork, Transform handle)
    {
        if (handle == null) return;
        Bounds bounds = new Bounds();
        bool found = false;
        foreach (SpriteRenderer renderer in artwork.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!renderer.enabled || renderer.sprite == null) continue;
            Bounds local = GetFenceVisibleBounds(renderer.sprite);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = renderer.transform.TransformPoint(new Vector3((i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y, 0));
                if (!found) { bounds = new Bounds(p, Vector3.zero); found = true; }
                else bounds.Encapsulate(p);
            }
        }
        if (!found) return;
        Vector3 multiplier = new Vector3(Mathf.Abs(handle.lossyScale.x) / Mathf.Max(.001f, bounds.size.x),
            Mathf.Abs(handle.lossyScale.y) / Mathf.Max(.001f, bounds.size.y), 1f);
        Vector3 centerOffset = bounds.center - artwork.position;
        artwork.localScale = Vector3.Scale(artwork.localScale, multiplier);
        artwork.position = handle.position - Vector3.Scale(centerOffset, multiplier);
    }

    private void CreateLauncher()
    {
        launcher = CreateRectangle("Player", new Vector2(1.35f, 0.32f), PlayerColor, new Vector2(launcherX, playerY)).transform;
        launcherCollider = launcher.gameObject.AddComponent<BoxCollider2D>();
    }

    private void CreateAimLine()
    {
        GameObject lineObject = new GameObject("Aim Trajectory");
        aimLine = lineObject.AddComponent<LineRenderer>();
        Shader dashShader = aimDashedShader != null ? aimDashedShader : Shader.Find("Breakout/FlowingAimLine");
        aimDashMaterial = new Material(dashShader != null ? dashShader : Shader.Find("Sprites/Default"));
        aimLine.sharedMaterial = aimDashMaterial;
        aimDashMaterial.SetFloat("_FixedDots", 1f);
        fixedAimDots = lineObject.AddComponent<FixedAimDots>();
        fixedAimDots.Initialize(aimDashMaterial);
        aimLine.textureMode = LineTextureMode.Tile;
        aimLine.startWidth = aimLineWidth;
        aimLine.endWidth = aimLineWidth;
        aimLine.sortingOrder = 100;
        aimLine.numCapVertices = 4;
        aimLine.positionCount = 0;
        aimLine.useWorldSpace = true;
        aimLine.enabled = false;
        ApplyAimLineStyle();

        // No solid sprite overlays: these would fill the transparent dash gaps.
    }

    private void ApplyAimLineStyle()
    {
        if (aimLine == null)
            return;

        aimLine.startColor = aimLineStartColor;
        aimLine.endColor = aimLineEndColor;
        aimLine.startWidth = Mathf.Max(0.001f, aimLineWidth);
        aimLine.endWidth = Mathf.Max(0.001f, aimLineWidth);
        if (aimDashMaterial != null)
        {
            float dash = Mathf.Max(0.01f, aimDashLength);
            float period = dash + Mathf.Max(0.01f, aimDashGap);
            float ratio = dash / period;
            aimDashMaterial.SetFloat("_DashRatio", ratio);
            aimDashMaterial.mainTextureScale = new Vector2(1f / period, 1f);
            aimDashMaterial.mainTextureOffset = new Vector2(-Time.unscaledTime * aimDashFlowSpeed / period, 0f);
        }
        for (int i = 0; i < aimSegmentRenderers.Count; i++)
        {
            SpriteRenderer renderer = aimSegmentRenderers[i];
            if (renderer == null)
                continue;

            // 分段射线覆盖在 LineRenderer 上方，必须同步颜色，否则会一直显示默认蓝色。
            renderer.color = aimLineStartColor;
        }
    }

    private void CreateMinimumAimGuide()
    {
        if (safetyLineObject == null)
        {
            minimumAimGuide = new GameObject("Minimum Aim Y Guide");
            SpriteRenderer newRenderer = minimumAimGuide.AddComponent<SpriteRenderer>();
            newRenderer.sprite = CreateSprite(Color.white);
            newRenderer.drawMode = SpriteDrawMode.Tiled;
            newRenderer.size = new Vector2(boardHalfWidth * 2f, 0.045f);
            newRenderer.color = new Color(1f, 0.12f, 0.12f, 0.9f);
        }
        else
        {
            minimumAimGuide = safetyLineObject;
        }

        SpriteRenderer renderer = minimumAimGuide.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = minimumAimGuide.AddComponent<SpriteRenderer>();
        // 安全线必须低于所有鸡蛋，避免鸡蛋经过底部时被红线盖住。
        renderer.sortingOrder = Mathf.Min(safetyLineSortingOrder, EggSortingOrder - 1);
        if (visualLibrary == null) visualLibrary = FindFirstObjectByType<MobileBounceVisualLibrary>();
        var safetyArt = visualLibrary != null ? visualLibrary.GetBattleArt(renderer) : null;
        if (safetyArt != null)
        {
            var adjustment = minimumAimGuide.GetComponent<BattleArtworkAdjustment>();
            if (adjustment == null) adjustment = minimumAimGuide.AddComponent<BattleArtworkAdjustment>();
            adjustment.settings = safetyArt;
        }
        UpdateMinimumAimGuide();
    }

    private void UpdateMinimumAimGuide()
    {
        if (minimumAimGuide == null)
            return;

        minimumAimGuide.transform.position = new Vector3(0f, minimumAimY, 0f);
    }

    private void CreateGrid()
    {
        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float effectiveGridBottomY = GetEffectiveGridBottomY();
        Color darkCellColor = new Color(0.16f, 0.17f, 0.2f, 1f);
        Color lightCellColor = new Color(0.25f, 0.26f, 0.3f, 1f);

        for (int row = 0; row < gridRows; row++)
        for (int column = 0; column < gridColumns; column++)
        {
            float x = gridLeft + (column + 0.5f) * cellSize;
            float y = effectiveGridBottomY + (row + 0.5f) * cellSize;
            Color cellColor = (row + column) % 2 == 0 ? darkCellColor : lightCellColor;
            GameObject cell = new GameObject("Grid Cell");
            cell.transform.position = new Vector3(x, y, 0f);
            SpriteRenderer cellRenderer = cell.AddComponent<SpriteRenderer>();
            cellRenderer.sprite = CreateSprite(Color.white);
            cellRenderer.color = cellColor;
            string gridTemplateName = (row + column) % 2 == 0 ? "Dark Grid Cell" : "Light Grid Cell";
            Transform gridTemplate = FindVisualTemplate(gridTemplateName);
            Sprite cellSprite = gridTemplate != null && gridTemplate.GetComponent<SpriteRenderer>() != null
                ? gridTemplate.GetComponent<SpriteRenderer>().sprite
                : ((row + column) % 2 == 0 ? darkCellSprite : lightCellSprite);
            if (cellSprite != null)
            {
                cellRenderer.sprite = cellSprite;
                cellRenderer.color = gridTemplate != null && gridTemplate.GetComponent<SpriteRenderer>() != null
                    ? gridTemplate.GetComponent<SpriteRenderer>().color
                    : Color.white;
            }
            if (gridTemplate != null)
                cell.transform.localScale = gridTemplate.localScale;
            // 网格素材也复制完整层级，允许在素材库格子下添加装饰子物体。
            ApplyVisualTemplate(cell, gridTemplateName, new Vector3(cellSize, cellSize, 1f));
            Vector3 cellPosition = cell.transform.position;
            BattleSceneLayout.FitGridSprite(cellRenderer);
            Vector3 pivotOffset = cell.transform.localPosition;
            cell.transform.localScale = Vector3.Scale(cell.transform.localScale, new Vector3(cellSize, cellSize, 1f));
            cell.transform.position = cellPosition + pivotOffset * cellSize;
            cellRenderer.sortingOrder = -10;
            BattleSceneLayout layout = GetComponentInChildren<BattleSceneLayout>(true);
            if (layout != null && layout.grid != null)
            {
                cell.transform.position = layout.grid.TransformPoint(new Vector3((column + .5f) / gridColumns - .5f, (row + .5f) / gridRows - .5f, 0));
                cell.transform.position += layout.grid.TransformVector(pivotOffset.x / gridColumns, pivotOffset.y / gridRows, 0f);
                Vector3 sizeScale = layout.grid.lossyScale;
                cell.transform.localScale = Vector3.Scale(cell.transform.localScale,
                    new Vector3(Mathf.Abs(sizeScale.x) / (cellSize * gridColumns), Mathf.Abs(sizeScale.y) / (cellSize * gridRows), 1));
            }
        }
    }

    private void CreateTurnProgressSlider()
    {
        Transform template = FindVisualTemplate("Turn Progress Slider");
        Transform templateBackground = template != null ? template.Find("Background") : null;
        Transform templateFill = template != null ? template.Find("Fill") : null;
        Transform templateHandle = template != null ? template.Find("Handle") : null;

        float cellSize = GetGridCellSize();
        turnProgressSliderRoot = new GameObject("Turn Progress Slider");
        turnProgressSliderRoot.transform.position = new Vector3(turnProgressSliderX, turnProgressSliderY, turnProgressSliderZ);
        turnProgressSliderRoot.transform.localScale = template != null ? template.localScale : Vector3.one;

        Transform background = CreateTurnProgressPart("Background", templateBackground, turnProgressSliderRoot.transform,
            new Vector3(0f, 0f, 0f), new Vector3(boardHalfWidth * 1.35f, 0.16f, 1f), new Color(0.12f, 0.04f, 0.05f, 0.95f));
        turnProgressFill = CreateTurnProgressPart("Fill", templateFill, turnProgressSliderRoot.transform,
            new Vector3(0f, 0f, -0.01f), new Vector3(boardHalfWidth * 1.35f, 0.10f, 1f), new Color(0.25f, 0.85f, 1f, 0.95f));
        turnProgressHandle = CreateTurnProgressPart("Handle", templateHandle, turnProgressSliderRoot.transform,
            new Vector3(0f, 0f, -0.02f), new Vector3(0.28f, 0.28f, 1f), Color.white);

        SpriteRenderer backgroundRenderer = background.GetComponent<SpriteRenderer>();
        turnProgressBarWidth = backgroundRenderer != null && backgroundRenderer.drawMode == SpriteDrawMode.Simple
            ? Mathf.Abs(background.localScale.x)
            : Mathf.Abs(backgroundRenderer != null ? backgroundRenderer.size.x : background.localScale.x);
        if (turnProgressBarWidth <= 0.01f)
            turnProgressBarWidth = boardHalfWidth * 1.35f;

        UpdateTurnProgressSlider();
    }

    private Transform CreateTurnProgressPart(string partName, Transform source, Transform parent, Vector3 fallbackPosition, Vector3 fallbackScale, Color fallbackColor)
    {
        GameObject partObject = new GameObject(partName);
        partObject.transform.SetParent(parent, false);
        partObject.transform.localPosition = source != null ? source.localPosition : fallbackPosition;
        partObject.transform.localRotation = source != null ? source.localRotation : Quaternion.identity;
        partObject.transform.localScale = source != null ? source.localScale : fallbackScale;

        SpriteRenderer renderer = partObject.AddComponent<SpriteRenderer>();
        renderer.sprite = source != null && source.GetComponent<SpriteRenderer>() != null
            ? source.GetComponent<SpriteRenderer>().sprite
            : CreateSprite(fallbackColor);
        renderer.color = source != null && source.GetComponent<SpriteRenderer>() != null
            ? source.GetComponent<SpriteRenderer>().color
            : fallbackColor;
        renderer.sortingOrder = 210;
        if (source != null)
            CopyHealthBarRenderer(source, partObject.transform);
        return partObject.transform;
    }

    private void UpdateTurnProgressSlider()
    {
        if (canvasUI != null)
        {
            canvasUI.SetTurnProgress(completedTurns, TurnProgressMaxValue);
            return;
        }

        if (turnProgressSliderRoot == null || turnProgressFill == null || turnProgressHandle == null)
            return;

        int maxValue = TurnProgressMaxValue;
        float progress = Mathf.Clamp01(completedTurns / (float)maxValue);
        float width = Mathf.Max(0.01f, turnProgressBarWidth);
        float fillWidth = width * progress;
        Vector3 fillScale = turnProgressFill.localScale;
        turnProgressFill.localScale = new Vector3(fillWidth, fillScale.y, fillScale.z);
        turnProgressFill.localPosition = new Vector3(-width * 0.5f + fillWidth * 0.5f, turnProgressFill.localPosition.y, turnProgressFill.localPosition.z);

        Vector3 handlePosition = turnProgressHandle.localPosition;
        handlePosition.x = Mathf.Lerp(-width * 0.5f, width * 0.5f, progress);
        turnProgressHandle.localPosition = handlePosition;
    }

    private void CreatePlayerHealthHearts()
    {
        Transform fullTemplate = FindVisualTemplate("Player Heart");
        Transform heart75Template = FindVisualTemplate("Player Heart 75");
        Transform heart50Template = FindVisualTemplate("Player Heart 50");
        Transform heart25Template = FindVisualTemplate("Player Heart 25");
        Transform lostTemplate = FindVisualTemplate("Player Heart Lost");

        playerHeartFullSprite = fullTemplate != null ? fullTemplate.GetComponent<SpriteRenderer>()?.sprite : null;
        playerHeart75Sprite = heart75Template != null ? heart75Template.GetComponent<SpriteRenderer>()?.sprite : null;
        playerHeart50Sprite = heart50Template != null ? heart50Template.GetComponent<SpriteRenderer>()?.sprite : null;
        playerHeart25Sprite = heart25Template != null ? heart25Template.GetComponent<SpriteRenderer>()?.sprite : null;

        playerHeartsRoot = new GameObject("Player Health Hearts");
        float heartY = playerHeartY;
        playerHeartsRoot.transform.position = new Vector3(playerHeartX, heartY, playerHeartZ);
        playerHeartFills.Clear();
        playerHeartFillRenderers.Clear();

        int count = Mathf.Max(1, playerHeartCount);
        for (int i = 0; i < count; i++)
        {
            GameObject slot = new GameObject("Heart " + (i + 1));
            slot.transform.SetParent(playerHeartsRoot.transform, false);
            slot.transform.localPosition = new Vector3(i * playerHeartSpacing, 0f, 0f);

            Transform lost = CreatePlayerHeartPart("Lost", lostTemplate, slot.transform, new Vector3(0f, 0f, 0.02f), new Vector3(0.28f, 0.28f, 1f), new Color(0.2f, 0.04f, 0.06f, 0.75f));
            Transform fill = CreatePlayerHeartPart("Fill", fullTemplate, slot.transform, new Vector3(0f, 0f, 0f), new Vector3(0.28f, 0.28f, 1f), new Color(1f, 0.25f, 0.35f, 1f));
            SpriteRenderer lostRenderer = lost.GetComponent<SpriteRenderer>();
            SpriteRenderer fillRenderer = fill.GetComponent<SpriteRenderer>();
            if (lostRenderer != null)
                lostRenderer.sortingOrder = 250;
            if (fillRenderer != null)
                fillRenderer.sortingOrder = 251;
            playerHeartFills.Add(fill);
            playerHeartFillRenderers.Add(fillRenderer);
        }

        UpdatePlayerHealthHearts();
    }

    private Transform CreatePlayerHeartPart(string partName, Transform source, Transform parent, Vector3 fallbackPosition, Vector3 fallbackScale, Color fallbackColor)
    {
        GameObject partObject = new GameObject(partName);
        partObject.transform.SetParent(parent, false);
        // 爱心素材库对象本身摆在展示区域中，运行时只读取它的美术属性，不能继承展示坐标。
        partObject.transform.localPosition = fallbackPosition;
        partObject.transform.localRotation = source != null ? source.localRotation : Quaternion.identity;
        partObject.transform.localScale = source != null ? source.localScale : fallbackScale;

        SpriteRenderer renderer = partObject.AddComponent<SpriteRenderer>();
        renderer.sprite = source != null && source.GetComponent<SpriteRenderer>() != null
            ? source.GetComponent<SpriteRenderer>().sprite
            : CreateCircleSprite(fallbackColor);
        renderer.color = source != null && source.GetComponent<SpriteRenderer>() != null
            ? source.GetComponent<SpriteRenderer>().color
            : fallbackColor;
        renderer.sortingOrder = 250;
        if (source != null)
            CopyHealthBarRenderer(source, partObject.transform);
        return partObject.transform;
    }

    private void UpdatePlayerHealthHearts()
    {
        if (canvasUI != null)
        {
            canvasUI.SetHealth(currentLives, playerMaxHealth);
            return;
        }

        if (playerHeartFills.Count == 0)
            return;

        float healthPerHeart = Mathf.Max(0.01f, playerMaxHealth / Mathf.Max(1, playerHeartCount));
        for (int i = 0; i < playerHeartFills.Count; i++)
        {
            float remaining = currentLives - i * healthPerHeart;
            float fillAmount = Mathf.Clamp01(remaining / healthPerHeart);
            Transform fill = playerHeartFills[i];
            if (fill == null)
                continue;

            int quarterState = Mathf.Clamp(Mathf.RoundToInt(fillAmount * 4f), 0, 4);
            SpriteRenderer fillRenderer = i < playerHeartFillRenderers.Count ? playerHeartFillRenderers[i] : null;
            if (fillRenderer == null)
                continue;

            fillRenderer.sprite = quarterState >= 4 ? playerHeartFullSprite
                : quarterState == 3 ? playerHeart75Sprite
                : quarterState == 2 ? playerHeart50Sprite
                : quarterState == 1 ? playerHeart25Sprite
                : null;
            fill.gameObject.SetActive(quarterState > 0);
        }
    }

    private void CreateBricks()
    {
        int firstBrickRow = Mathf.Max(reservedBottomRows, gridRows / 2);
        int minimumCount = Mathf.Min(initialBrickCountMin, initialBrickCountMax);
        int maximumCount = Mathf.Max(initialBrickCountMin, initialBrickCountMax);
        int brickCount = Random.Range(minimumCount, maximumCount + 1);
        SpawnRandomBricks(brickCount, firstBrickRow, gridRows);
        SpawnRandomShooterEnemies(initialShooterEnemyCount, firstBrickRow, gridRows);
        SpawnRandomDashEnemies(initialDashEnemyCount, firstBrickRow, gridRows);
        SpawnRandomTankEnemies(initialTankEnemyCount, firstBrickRow, gridRows);
    }

    private void SpawnRandomShooterEnemies(int count, int firstRow, int lastRowExclusive)
    {
        if (count <= 0 || gridColumns <= 0 || gridRows <= 0)
            return;

        GetFoxSpawnBounds(shooterFoxSpawnRegion, out firstRow, out lastRowExclusive);

        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        bool[,] occupied = new bool[gridRows, gridColumns];
        MarkAllBossOccupiedCells(occupied);
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            MarkOccupiedCell(bricks[i] != null ? bricks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            MarkOccupiedCell(shooters[i] != null ? shooters[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            MarkOccupiedCell(chests[i] != null ? chests[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            MarkOccupiedCell(dashEnemies[i] != null ? dashEnemies[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        TankEnemy[] tankEnemies = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tankEnemies.Length; i++)
            MarkOccupiedCell(tankEnemies[i] != null ? tankEnemies[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);

        List<int> availableCells = new List<int>();
        firstRow = Mathf.Clamp(firstRow, 0, gridRows);
        lastRowExclusive = Mathf.Clamp(lastRowExclusive, firstRow, gridRows);
        for (int row = firstRow; row < lastRowExclusive; row++)
        for (int column = 0; column < gridColumns; column++)
        {
            if (!occupied[row, column])
                availableCells.Add(row * gridColumns + column);
        }

        for (int i = availableCells.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            int temp = availableCells[i];
            availableCells[i] = availableCells[swapIndex];
            availableCells[swapIndex] = temp;
        }

        int spawnCount = Mathf.Min(count, availableCells.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            int cell = availableCells[i];
            int row = cell / gridColumns;
            int column = cell % gridColumns;
            float x = gridLeft + (column + 0.5f) * cellSize;
            float y = gridBottom + (row + 0.5f) * cellSize;
        float visualSize = cellSize * 0.72f;
            GameObject shooter = CreateRectangle("Shooter Enemy", new Vector2(visualSize, visualSize), new Color(0.65f, 0.35f, 1f), new Vector2(x, y));
            shooter.GetComponent<SpriteRenderer>().sortingOrder = 35;
            BoxCollider2D collider = shooter.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(cellSize + brickColliderPadding, cellSize + brickColliderPadding);
            ShooterEnemy shooterComponent = shooter.AddComponent<ShooterEnemy>();
            int shooterHealth = GetEnemyHealth(shooterEnemyHealthMultiplier);
            shooterComponent.Initialize(this, shooterHealth, brickDamagePerHit, visualSize);
            PlaySound(MobileBounceAudio.SoundEffect.FoxPop);
            StartCoroutine(AnimateBrickSpawn(shooter));
        }
    }

    private void SpawnRandomDashEnemies(int count, int firstRow, int lastRowExclusive)
    {
        if (count <= 0 || gridColumns <= 0 || gridRows <= 0)
            return;

        GetFoxSpawnBounds(diggingFoxSpawnRegion, out firstRow, out lastRowExclusive);

        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        bool[,] occupied = new bool[gridRows, gridColumns];
        MarkAllBossOccupiedCells(occupied);
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            MarkOccupiedCell(bricks[i] != null ? bricks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            MarkOccupiedCell(shooters[i] != null ? shooters[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            MarkOccupiedCell(dashEnemies[i] != null ? dashEnemies[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        TankEnemy[] existingTanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < existingTanks.Length; i++)
            MarkOccupiedCell(existingTanks[i] != null ? existingTanks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            MarkOccupiedCell(chests[i] != null ? chests[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);

        List<int> availableCells = new List<int>();
        firstRow = Mathf.Clamp(firstRow, 0, gridRows);
        lastRowExclusive = Mathf.Clamp(lastRowExclusive, firstRow, gridRows);
        for (int row = firstRow; row < lastRowExclusive; row++)
        for (int column = 0; column < gridColumns; column++)
            if (!occupied[row, column])
                availableCells.Add(row * gridColumns + column);

        for (int i = availableCells.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            int temp = availableCells[i];
            availableCells[i] = availableCells[swapIndex];
            availableCells[swapIndex] = temp;
        }

        int spawnCount = Mathf.Min(count, availableCells.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            int cell = availableCells[i];
            int row = cell / gridColumns;
            int column = cell % gridColumns;
            float x = gridLeft + (column + 0.5f) * cellSize;
            float y = gridBottom + (row + 0.5f) * cellSize;
            float visualSize = cellSize * 0.72f;
            GameObject dashEnemy = CreateRectangle("Dash Enemy", new Vector2(visualSize, visualSize), new Color(0.25f, 0.95f, 0.45f), new Vector2(x, y));
            dashEnemy.name = "Digging Fox";
            dashEnemy.GetComponent<SpriteRenderer>().sortingOrder = 34;
            BoxCollider2D collider = dashEnemy.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(cellSize + brickColliderPadding, cellSize + brickColliderPadding);
            DashEnemy dashEnemyComponent = dashEnemy.AddComponent<DashEnemy>();
            dashEnemyComponent.Initialize(this, GetEnemyHealth(dashEnemyHealthMultiplier), brickDamagePerHit, visualSize);
            PlaySound(MobileBounceAudio.SoundEffect.FoxPop);
            StartCoroutine(AnimateBrickSpawn(dashEnemy));
        }
    }

    private void SpawnAdditionalDashEnemyIfNeeded()
    {
        if (completedTurns < dashEnemyStartTurn)
            return;

        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        int liveDashEnemyCount = 0;
        for (int i = 0; i < dashEnemies.Length; i++)
            if (dashEnemies[i] != null)
                liveDashEnemyCount++;

        int availableEnemySlots = Mathf.Max(0, GetCurrentMaxEnemyCount() - GetLiveEnemyCount());
        int availableDashSlots = Mathf.Max(0, GetCurrentSpecialEnemyMaxCount(dashEnemyMaxCount) - liveDashEnemyCount);
        int spawnCount = Mathf.Min(1, Mathf.Min(availableEnemySlots, availableDashSlots));
        if (spawnCount <= 0)
            return;

        int firstTopRow = GetCurrentEnemySpawnFirstRow();
        SpawnRandomDashEnemies(spawnCount, firstTopRow, gridRows);
    }

    private void SpawnRandomTankEnemies(int count, int firstRow, int lastRowExclusive)
    {
        if (count <= 0 || gridColumns <= 0 || gridRows <= 0)
            return;

        GetFoxSpawnBounds(tankFoxSpawnRegion, out firstRow, out lastRowExclusive);

        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float gridBottom = GetEffectiveGridBottomY();
        bool[,] occupied = new bool[gridRows, gridColumns];
        MarkAllBossOccupiedCells(occupied);
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < bricks.Length; i++)
            MarkOccupiedCell(bricks[i] != null ? bricks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < shooters.Length; i++)
            MarkOccupiedCell(shooters[i] != null ? shooters[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < dashEnemies.Length; i++)
            MarkOccupiedCell(dashEnemies[i] != null ? dashEnemies[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < tanks.Length; i++)
            MarkOccupiedCell(tanks[i] != null ? tanks[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);
        Chest[] chests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
            MarkOccupiedCell(chests[i] != null ? chests[i].transform.position : Vector3.one * 999f, occupied, gridLeft, gridBottom, cellSize);

        List<int> availableCells = new List<int>();
        firstRow = Mathf.Clamp(firstRow, 0, gridRows);
        lastRowExclusive = Mathf.Clamp(lastRowExclusive, firstRow, gridRows);
        for (int row = firstRow; row < lastRowExclusive; row++)
        for (int column = 0; column < gridColumns; column++)
            if (!occupied[row, column])
                availableCells.Add(row * gridColumns + column);

        for (int i = availableCells.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            int temp = availableCells[i];
            availableCells[i] = availableCells[swapIndex];
            availableCells[swapIndex] = temp;
        }

        int spawnCount = Mathf.Min(count, availableCells.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            int cell = availableCells[i];
            int row = cell / gridColumns;
            int column = cell % gridColumns;
            float x = gridLeft + (column + 0.5f) * cellSize;
            float y = gridBottom + (row + 0.5f) * cellSize;
            float visualSize = cellSize * 0.72f;
            GameObject tank = CreateRectangle("Tank Enemy", new Vector2(visualSize, visualSize), new Color(0.12f, 0.35f, 0.75f), new Vector2(x, y));
            tank.GetComponent<SpriteRenderer>().sortingOrder = 33;
            BoxCollider2D collider = tank.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(cellSize + brickColliderPadding, cellSize + brickColliderPadding);
            TankEnemy tankComponent = tank.AddComponent<TankEnemy>();
            tankComponent.Initialize(this, GetEnemyHealth(tankEnemyHealthMultiplier), brickDamagePerHit, visualSize);
            PlaySound(MobileBounceAudio.SoundEffect.FoxPop);
            StartCoroutine(AnimateBrickSpawn(tank));
        }
    }

    private void SpawnAdditionalTankEnemyIfNeeded()
    {
        if (completedTurns < tankEnemyStartTurn)
            return;

        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        int liveTankCount = 0;
        for (int i = 0; i < tanks.Length; i++)
            if (tanks[i] != null)
                liveTankCount++;

        int availableEnemySlots = Mathf.Max(0, GetCurrentMaxEnemyCount() - GetLiveEnemyCount());
        int availableTankSlots = Mathf.Max(0, GetCurrentSpecialEnemyMaxCount(tankEnemyMaxCount) - liveTankCount);
        int spawnCount = Mathf.Min(1, Mathf.Min(availableEnemySlots, availableTankSlots));
        if (spawnCount <= 0)
            return;

        int firstTopRow = GetCurrentEnemySpawnFirstRow();
        SpawnRandomTankEnemies(spawnCount, firstTopRow, gridRows);
    }

    private void RefillBricksIfNeeded()
    {
        if (gameOver)
            return;

        int liveEnemyCount = GetLiveEnemyCount();
        int availableSlots = Mathf.Max(0, GetCurrentMaxEnemyCount() - liveEnemyCount);
        if (availableSlots <= 0)
            return;

        int firstTopRow = GetCurrentEnemySpawnFirstRow();
        int minimumEnemyCount = Mathf.CeilToInt(GetCurrentMaxEnemyCount() * minimumEnemyCountRatio);
        int minimumRequiredSpawnCount = Mathf.Max(0, minimumEnemyCount - liveEnemyCount);
        int spawnCount = Mathf.Min(Mathf.Max(GetCurrentRefillEnemyCount(), minimumRequiredSpawnCount), availableSlots);
        int spawnedCount = 0;
        int attempts = 0;
        while (spawnedCount < spawnCount && attempts < spawnCount * 3)
        {
            attempts++;
            if (SpawnEnemyByProbability(firstTopRow, gridRows))
                spawnedCount++;
        }
    }

    private bool SpawnEnemyByProbability(int firstRow, int lastRowExclusive)
    {
        List<int> types = new List<int>();
        List<float> weights = new List<float>();
        float normalWeight = GetNormalFoxSpawnWeight();
        Brick[] normalFoxes = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        int currentRound = completedTurns + 1;
        bool normalFoxLimitReached = currentRound >= normalFoxCountLimitStartTurn &&
            normalFoxes.Length >= lateGameNormalFoxMaxCount;
        if (normalWeight > 0f && !normalFoxLimitReached)
        {
            types.Add(0);
            weights.Add(normalWeight);
        }

        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        if (completedTurns >= tankEnemyStartTurn && tanks.Length < GetCurrentSpecialEnemyMaxCount(tankEnemyMaxCount) && tankFoxSpawnProbability > 0f)
        {
            types.Add(1);
            weights.Add(tankFoxSpawnProbability);
        }

        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        if (completedTurns >= shooterEnemyStartTurn && shooters.Length < GetCurrentSpecialEnemyMaxCount(shooterEnemyMaxCount) && shooterFoxSpawnProbability > 0f)
        {
            types.Add(2);
            weights.Add(shooterFoxSpawnProbability);
        }

        DashEnemy[] diggers = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        if (completedTurns >= dashEnemyStartTurn && diggers.Length < GetCurrentSpecialEnemyMaxCount(dashEnemyMaxCount) && diggingFoxSpawnProbability > 0f)
        {
            types.Add(3);
            weights.Add(diggingFoxSpawnProbability);
        }

        if (types.Count == 0)
            return false;

        float totalWeight = 0f;
        for (int i = 0; i < weights.Count; i++)
            totalWeight += weights[i];
        float roll = Random.value * totalWeight;
        int selectedType = types[types.Count - 1];
        for (int i = 0; i < weights.Count; i++)
        {
            roll -= weights[i];
            if (roll <= 0f)
            {
                selectedType = types[i];
                break;
            }
        }

        int beforeCount = GetLiveEnemyCount();
        if (selectedType == 1)
            SpawnRandomTankEnemies(1, firstRow, lastRowExclusive);
        else if (selectedType == 2)
            SpawnRandomShooterEnemies(1, firstRow, lastRowExclusive);
        else if (selectedType == 3)
            SpawnRandomDashEnemies(1, firstRow, lastRowExclusive);
        else
            SpawnRandomBricks(1, firstRow, lastRowExclusive);

        return GetLiveEnemyCount() > beforeCount;
    }

    private float GetNormalFoxSpawnWeight()
    {
        int currentRound = completedTurns + 1;
        if (currentRound < normalFoxProbabilityStartTurn)
            return 1f;

        int targetTurn = Mathf.Max(normalFoxProbabilityStartTurn, normalFoxProbabilityTargetTurn);
        float progress = Mathf.InverseLerp(normalFoxProbabilityStartTurn, targetTurn, currentRound);
        float targetWeight = Mathf.Clamp01(normalFoxProbabilityAtTargetTurn);
        float weight = Mathf.Lerp(1f, targetWeight, progress);
        return Mathf.Max(normalFoxMinimumProbability, weight);
    }

    private int GetLiveEnemyCount()
    {
        float cellSize = GetGridCellSize();
        Brick[] bricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        ShooterEnemy[] shooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        DashEnemy[] dashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        TankEnemy[] tanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        int count = 0;
        for (int i = 0; i < bricks.Length; i++)
        {
            if (bricks[i] != null && bricks[i].transform.position.y - cellSize * 0.5f >= minimumAimY)
                count++;
        }
        for (int i = 0; i < shooters.Length; i++)
        {
            if (shooters[i] != null && shooters[i].transform.position.y - cellSize * 0.5f >= minimumAimY)
                count++;
        }
        for (int i = 0; i < dashEnemies.Length; i++)
        {
            if (dashEnemies[i] != null && dashEnemies[i].transform.position.y - cellSize * 0.5f >= minimumAimY)
                count++;
        }
        for (int i = 0; i < tanks.Length; i++)
        {
            if (tanks[i] != null && tanks[i].transform.position.y - cellSize * 0.5f >= minimumAimY)
                count++;
        }
        BossEnemy[] bosses = UnityEngine.Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < bosses.Length; i++)
        {
            if (bosses[i] != null && bosses[i].transform.position.y - cellSize * 0.5f >= minimumAimY)
                count++;
        }

        return count;
    }

    private void SpawnRandomBricks(int count, int firstRow, int lastRowExclusive)
    {
        if (count <= 0 || gridColumns <= 0 || gridRows <= 0)
            return;

        GetFoxSpawnBounds(normalFoxSpawnRegion, out firstRow, out lastRowExclusive);

        float cellSize = GetGridCellSize();
        float gridLeft = -boardHalfWidth;
        float effectiveGridBottomY = GetEffectiveGridBottomY();
        bool[,] occupied = new bool[gridRows, gridColumns];
        MarkAllBossOccupiedCells(occupied);
        Brick[] existingBricks = UnityEngine.Object.FindObjectsByType<Brick>(FindObjectsSortMode.None);
        for (int i = 0; i < existingBricks.Length; i++)
        {
            Brick existingBrick = existingBricks[i];
            if (existingBrick == null || existingBrick.transform.position.y - cellSize * 0.5f < minimumAimY)
                continue;

            int column = Mathf.RoundToInt((existingBrick.transform.position.x - gridLeft) / cellSize - 0.5f);
            int row = Mathf.RoundToInt((existingBrick.transform.position.y - effectiveGridBottomY) / cellSize - 0.5f);
            if (row >= 0 && row < gridRows && column >= 0 && column < gridColumns)
                occupied[row, column] = true;
        }

        Chest[] existingChests = UnityEngine.Object.FindObjectsByType<Chest>(FindObjectsSortMode.None);
        for (int i = 0; i < existingChests.Length; i++)
        {
            Chest existingChest = existingChests[i];
            if (existingChest == null || existingChest.transform.position.y - cellSize * 0.5f < minimumAimY)
                continue;

            int column = Mathf.RoundToInt((existingChest.transform.position.x - gridLeft) / cellSize - 0.5f);
            int row = Mathf.RoundToInt((existingChest.transform.position.y - effectiveGridBottomY) / cellSize - 0.5f);
            if (row >= 0 && row < gridRows && column >= 0 && column < gridColumns)
                occupied[row, column] = true;
        }

        ShooterEnemy[] existingShooters = UnityEngine.Object.FindObjectsByType<ShooterEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < existingShooters.Length; i++)
        {
            ShooterEnemy existingShooter = existingShooters[i];
            if (existingShooter == null || existingShooter.transform.position.y - cellSize * 0.5f < minimumAimY)
                continue;

            int column = Mathf.RoundToInt((existingShooter.transform.position.x - gridLeft) / cellSize - 0.5f);
            int row = Mathf.RoundToInt((existingShooter.transform.position.y - effectiveGridBottomY) / cellSize - 0.5f);
            if (row >= 0 && row < gridRows && column >= 0 && column < gridColumns)
                occupied[row, column] = true;
        }

        DashEnemy[] existingDashEnemies = UnityEngine.Object.FindObjectsByType<DashEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < existingDashEnemies.Length; i++)
        {
            DashEnemy existingDashEnemy = existingDashEnemies[i];
            if (existingDashEnemy == null || existingDashEnemy.transform.position.y - cellSize * 0.5f < minimumAimY)
                continue;

            int column = Mathf.RoundToInt((existingDashEnemy.transform.position.x - gridLeft) / cellSize - 0.5f);
            int row = Mathf.RoundToInt((existingDashEnemy.transform.position.y - effectiveGridBottomY) / cellSize - 0.5f);
            if (row >= 0 && row < gridRows && column >= 0 && column < gridColumns)
                occupied[row, column] = true;
        }

        TankEnemy[] existingTanks = UnityEngine.Object.FindObjectsByType<TankEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < existingTanks.Length; i++)
        {
            TankEnemy existingTank = existingTanks[i];
            if (existingTank == null || existingTank.transform.position.y - cellSize * 0.5f < minimumAimY)
                continue;

            int column = Mathf.RoundToInt((existingTank.transform.position.x - gridLeft) / cellSize - 0.5f);
            int row = Mathf.RoundToInt((existingTank.transform.position.y - effectiveGridBottomY) / cellSize - 0.5f);
            if (row >= 0 && row < gridRows && column >= 0 && column < gridColumns)
                occupied[row, column] = true;
        }

        List<int> availableCells = new List<int>();

        firstRow = Mathf.Clamp(firstRow, 0, gridRows);
        lastRowExclusive = Mathf.Clamp(lastRowExclusive, firstRow, gridRows);
        for (int row = firstRow; row < lastRowExclusive; row++)
        for (int column = 0; column < gridColumns; column++)
        {
            if (!occupied[row, column])
                availableCells.Add(row * gridColumns + column);
        }

        for (int i = availableCells.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            int temp = availableCells[i];
            availableCells[i] = availableCells[swapIndex];
            availableCells[swapIndex] = temp;
        }

        int spawnCount = Mathf.Min(count, availableCells.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            int cell = availableCells[i];
            int row = cell / gridColumns;
            int column = cell % gridColumns;
            CreateBrickAtCell(row, column, cellSize, gridLeft, effectiveGridBottomY);
        }
    }

    private void CreateBrickAtCell(int row, int column, float cellSize, float gridLeft, float gridBottom)
    {
        float x = gridLeft + (column + 0.5f) * cellSize;
        float y = gridBottom + (row + 0.5f) * cellSize;
        float brickVisualSize = cellSize * 0.72f;
        GameObject brick = CreateRectangle("Brick", new Vector2(brickVisualSize, brickVisualSize), BrickColor, new Vector2(x, y));
        brick.GetComponent<SpriteRenderer>().sortingOrder = 30;
        BoxCollider2D brickCollider = brick.AddComponent<BoxCollider2D>();
        float collisionSize = cellSize + brickColliderPadding;
        brickCollider.size = new Vector2(collisionSize, collisionSize);
        Brick brickComponent = brick.AddComponent<Brick>();
        brickComponent.Initialize(this, GetEnemyHealth(1f), brickDamagePerHit, brickVisualSize);
        PlaySound(MobileBounceAudio.SoundEffect.FoxPop);
        StartCoroutine(AnimateBrickSpawn(brick));
    }

    private IEnumerator AnimateBrickSpawn(GameObject brick)
    {
        activeFoxSpawnAnimations++;
        try { yield return AnimateBrickSpawnCore(brick); }
        finally { activeFoxSpawnAnimations--; }
    }

    private IEnumerator AnimateBrickSpawnCore(GameObject brick)
    {
        if (brick == null)
            yield break;

        Vector3 targetScale = brick.transform.localScale;
        float duration = Mathf.Max(0f, enemySpawnDuration);
        brick.transform.localScale = targetScale * 0.08f;
        if (duration <= 0f)
        {
            brick.transform.localScale = targetScale;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration && brick != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);
            brick.transform.localScale = Vector3.Lerp(targetScale * 0.08f, targetScale, t);
            yield return null;
        }

        if (brick != null)
            brick.transform.localScale = targetScale;
    }

    private float GetGridCellSize()
    {
        return (boardHalfWidth * 2f) / Mathf.Max(1, gridColumns);
    }

    private float GetStandardHealthBarWorldWidth()
    {
        return GetGridCellSize() * 0.72f * 0.82f;
    }

    private float GetBossHealthBarWorldWidth()
    {
        return GetGridCellSize() * Mathf.Max(1, bossWidthCells) * 0.5f;
    }

    private static void HideHealthBar(Transform fill)
    {
        if (fill == null)
            return;

        Transform barRoot = fill.parent != null ? fill.parent : fill;
        barRoot.gameObject.SetActive(false);
    }

    private Transform CreateHealthBarWidget(Transform target, string templateName, string objectName, float worldWidth, bool greenFill)
    {
        if (target == null)
            return null;

        Transform template = FindVisualTemplate(templateName);
        Transform widgetParent = target.parent != null ? target.parent : transform;
        GameObject widget = template != null
            ? UnityEngine.Object.Instantiate(template.gameObject, widgetParent, false)
            : new GameObject(objectName);
        widget.name = objectName;
        widget.transform.SetParent(widgetParent, false);

        EnemyHealthBarArt healthBarArt = widget.GetComponent<EnemyHealthBarArt>();
        if (healthBarArt == null)
            healthBarArt = widget.AddComponent<EnemyHealthBarArt>();
        healthBarArt.Initialize();
        // Templates in older saved scenes may not yet contain the new trail layer.
        // Build and enable it for every fox and Boss, as for chest health bars.
        if (templateName == "Enemy Health Bar" || templateName == "Boss Health Bar")
            healthBarArt.showDamageTrail = true;

        Transform backgroundTransform = widget.transform.Find("Background");
        SpriteRenderer background = backgroundTransform != null ? backgroundTransform.GetComponent<SpriteRenderer>() : widget.GetComponent<SpriteRenderer>();
        if (background == null)
        {
            GameObject backgroundObject = new GameObject("Background");
            backgroundObject.transform.SetParent(widget.transform, false);
            background = backgroundObject.AddComponent<SpriteRenderer>();
            background.sprite = CreateSprite(new Color(0.12f, 0.04f, 0.05f, 0.95f));
        }

        float parentScaleX = Mathf.Max(0.01f, Mathf.Abs(widgetParent.lossyScale.x));
        float configuredWidth = worldWidth * Mathf.Max(0.01f, healthBarArt.widthMultiplier);
        float configuredHeight = Mathf.Max(0.001f, healthBarArt.height);
        widget.transform.localScale = new Vector3(configuredWidth / parentScaleX, configuredHeight / Mathf.Max(0.01f, Mathf.Abs(widgetParent.lossyScale.y)), 1f);
        background.sortingOrder = 110;

        HealthBarFollower follower = widget.GetComponent<HealthBarFollower>();
        if (follower == null)
            follower = widget.AddComponent<HealthBarFollower>();
        follower.Initialize(target, Mathf.Abs(target.lossyScale.y), healthBarBottomEdgeOffset);

        Transform fill = widget.transform.Find("Fill");
        if (fill == null)
        {
            GameObject fillObject = new GameObject("Fill");
            fillObject.transform.SetParent(widget.transform, false);
            fill = fillObject.transform;
            SpriteRenderer fillRenderer = fillObject.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = CreateSprite(greenFill
                ? new Color(0.2f, 1f, 0.25f, 0.95f)
                : new Color(1f, 0.12f, 0.12f, 0.95f));
        }

        if (template != null)
        {
            CopyHealthBarRenderer(template.Find("Background"), widget.transform.Find("Background"));
            CopyHealthBarRenderer(template.Find("Fill"), fill);
            CopyHealthBarRenderer(template.Find("Damage Fill"), widget.transform.Find("Damage Fill"));
        }

        SpriteRenderer fillSprite = fill.GetComponent<SpriteRenderer>();
        if (fillSprite == null)
            fillSprite = fill.gameObject.AddComponent<SpriteRenderer>();
        fillSprite.sortingOrder = 111;
        backgroundTransform = background.transform;
        backgroundTransform.localPosition = Vector3.zero;
        backgroundTransform.localScale = Vector3.one;
        fill.localPosition = new Vector3(0f, 0f, -0.01f);
        fill.localScale = Vector3.one;
        Transform damageFill = widget.transform.Find("Damage Fill");
        if (damageFill != null)
        {
            damageFill.localPosition = new Vector3(0f, 0f, -0.005f);
            damageFill.localScale = Vector3.one;
        }
        healthBarArt.Initialize();
        return fill;
    }

    private void CopyHealthBarRenderer(Transform source, Transform destination)
    {
        if (source == null || destination == null)
            return;

        SpriteRenderer sourceRenderer = source.GetComponent<SpriteRenderer>();
        SpriteRenderer destinationRenderer = destination.GetComponent<SpriteRenderer>();
        if (sourceRenderer == null || destinationRenderer == null)
            return;

        destinationRenderer.sprite = sourceRenderer.sprite;
        destinationRenderer.color = sourceRenderer.color;
        destinationRenderer.drawMode = sourceRenderer.drawMode;
        destinationRenderer.tileMode = sourceRenderer.tileMode;
        destinationRenderer.adaptiveModeThreshold = sourceRenderer.adaptiveModeThreshold;
        destinationRenderer.size = sourceRenderer.size;
        destinationRenderer.flipX = sourceRenderer.flipX;
        destinationRenderer.flipY = sourceRenderer.flipY;
        destinationRenderer.material = sourceRenderer.sharedMaterial;
        destinationRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
        BindBattleArtwork(destination.gameObject, source.name, sourceRenderer);
    }

    public Vector3 GetVisualTemplateScale(string templateName)
    {
        float cellSize = GetGridCellSize();
        float brickSize = cellSize * 0.72f;
        if (templateName == "Player") return new Vector3(1.35f, 0.32f, 1f);
        if (templateName == "Egg" || templateName == "Fire Egg" || templateName == "Snow Egg" || templateName == "Iron Egg" || templateName == "Thunder Egg" || templateName == "Sun Egg" || templateName == "Baby Egg" || templateName == "Split Egg" || templateName == "Split Egg Left" || templateName == "Split Egg Right") return Vector3.one * (ballRadius * 2f);
        if (templateName == "Split Egg Burst") return Vector3.one * 0.22f;
        if (templateName == "Thunder Arc") return new Vector3(1f, 0.12f, 1f);
        if (templateName == "Sunlight Beam") return new Vector3(1f, 0.15f, 1f);
        if (templateName == "Iron Hit Effect") return Vector3.one * 0.18f;
        if (templateName == "Enemy Projectile") return Vector3.one * 0.24f;
        if (templateName == "Burning Flame") return Vector3.one * 1.35f;
        if (templateName == "Snow Egg Shard") return Vector3.one * (ballRadius * 2f);
        if (templateName == "Dark Grid Cell" || templateName == "Light Grid Cell") return Vector3.one * cellSize;
        if (templateName == "Brick" || templateName == "Shooter Enemy" || templateName == "Dash Enemy" || templateName == "Digging Fox" || templateName == "Tank Enemy" || templateName == "Chest" || templateName == "Health Potion")
            return Vector3.one * brickSize;
        if (templateName == "Boss") return new Vector3(cellSize * Mathf.Max(1, bossWidthCells) * 0.92f, cellSize * 0.92f, 1f);
        if (templateName == "Enemy Health Bar" || templateName == "Chest Health Bar") return new Vector3(0.82f, 0.07f, 1f);
        if (templateName == "Boss Health Bar") return new Vector3(1.5f, 0.07f, 1f);
        if (templateName == "Player Heart" || templateName == "Player Heart Lost") return Vector3.one * 0.28f;
        if (templateName == "Health Gain Icon") return new Vector3(0.38f, 0.22f, 1f);
        return Vector3.one;
    }

    private float GetEffectiveGridBottomY()
    {
        return minimumAimY;
    }

    private GameObject CreateRectangle(string name, Vector2 size, Color color, Vector2 position)
    {
        GameObject objectToCreate = new GameObject(name);
        objectToCreate.transform.position = position;
        objectToCreate.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer renderer = objectToCreate.AddComponent<SpriteRenderer>();
        renderer.sprite = CreateSprite(color);
        ApplyVisualTemplate(objectToCreate, name, new Vector3(size.x, size.y, 1f));
        if (name == "Player" || name == "Brick" || name == "Normal Enemy" ||
            name == "Shooter Enemy" || name == "Dash Enemy" || name == "Tank Enemy" || name == "Boss")
            objectToCreate.AddComponent<CreatureIdleFloat>().Initialize(this);
        return objectToCreate;
    }

    private GameObject CreateCircle(string name, float radius, Color color, Vector2 position, bool applyTemplate = true)
    {
        GameObject objectToCreate = new GameObject(name);
        objectToCreate.transform.position = position;
        SpriteRenderer renderer = objectToCreate.AddComponent<SpriteRenderer>();
        renderer.sprite = CreateCircleSprite(color);
        objectToCreate.transform.localScale = Vector3.one * radius * 2f;
        if (applyTemplate)
            ApplyVisualTemplate(objectToCreate, name, Vector3.one * radius * 2f);
        BoxCollider2D collider = objectToCreate.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;
        return objectToCreate;
    }

    private Transform CreateEggVisualRoot(GameObject eggObject)
    {
        if (eggObject == null)
            return null;

        Transform existingVisual = eggObject.transform.Find("Egg Visual");
        if (existingVisual != null)
            return existingVisual;

        SpriteRenderer rootRenderer = eggObject.GetComponent<SpriteRenderer>();
        GameObject visualObject = new GameObject("Egg Visual");
        visualObject.transform.SetParent(eggObject.transform, false);
        visualObject.transform.localPosition = Vector3.zero;
        visualObject.transform.localRotation = Quaternion.identity;
        visualObject.transform.localScale = Vector3.one;

        if (rootRenderer != null)
        {
            SpriteRenderer visualRenderer = visualObject.AddComponent<SpriteRenderer>();
            visualRenderer.sprite = rootRenderer.sprite;
            visualRenderer.color = rootRenderer.color;
            visualRenderer.drawMode = rootRenderer.drawMode;
            visualRenderer.tileMode = rootRenderer.tileMode;
            visualRenderer.adaptiveModeThreshold = rootRenderer.adaptiveModeThreshold;
            visualRenderer.size = rootRenderer.size;
            visualRenderer.flipX = rootRenderer.flipX;
            visualRenderer.flipY = rootRenderer.flipY;
            visualRenderer.sharedMaterial = rootRenderer.sharedMaterial;
            visualRenderer.sortingLayerID = rootRenderer.sortingLayerID;
            visualRenderer.sortingOrder = rootRenderer.sortingOrder;
            Destroy(rootRenderer);
        }

        List<Transform> existingChildren = new List<Transform>();
        for (int i = 0; i < eggObject.transform.childCount; i++)
        {
            Transform child = eggObject.transform.GetChild(i);
            if (child != visualObject.transform)
                existingChildren.Add(child);
        }

        for (int i = 0; i < existingChildren.Count; i++)
            existingChildren[i].SetParent(visualObject.transform, false);

        return visualObject.transform;
    }

    private Sprite CreateSprite(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }

    private Sprite CreateCircleSprite(Color color)
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        Vector2 center = Vector2.one * (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center);
            texture.SetPixel(x, y, distance <= size * 0.48f ? color : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
    }

    private Sprite CreateTriangleSprite(Color color)
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float normalizedY = y / (float)(size - 1);
            float halfWidth = Mathf.Lerp(0.06f, 0.48f, normalizedY);
            float normalizedX = Mathf.Abs((x - (size - 1) * 0.5f) / (size - 1));
            texture.SetPixel(x, y, normalizedX <= halfWidth ? color : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
    }

    private void CreateIronHitEffect(Vector2 position, Vector2 backwardDirection)
    {
        PlaySound(MobileBounceAudio.SoundEffect.IronEggBounce);
        // 这是以实际撞击点为中心的穿透冲击环，不再从铁蛋后方飞出。
        int shardCount = 8;
        float angleOffset = backwardDirection.sqrMagnitude > 0.001f
            ? Mathf.Atan2(backwardDirection.y, backwardDirection.x)
            : 0f;
        for (int i = 0; i < shardCount; i++)
        {
            GameObject shard = new GameObject("Iron Hit Effect");
            shard.transform.position = position;
            SpriteRenderer renderer = shard.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateTriangleSprite(new Color(0.88f, 0.92f, 1f, 1f));
            renderer.sortingOrder = 320;
            ApplyVisualTemplate(shard, "Iron Hit Effect", Vector3.one);

            float angle = angleOffset + Mathf.PI * 2f * i / shardCount + Random.Range(-0.18f, 0.18f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float sizeVariation = Random.Range(0.65f, 1.35f);
            float expansionRadius = GetGridCellSize() * Random.Range(0.32f, 0.52f);
            float expansionSpeed = Random.Range(0.82f, 1.22f);
            shard.transform.localScale *= sizeVariation;
            shard.transform.up = direction;
            StartCoroutine(AnimateIronHitEffect(shard, position, direction, expansionRadius, expansionSpeed));
        }
    }

    private IEnumerator AnimateIronHitEffect(GameObject effect, Vector2 center, Vector2 direction, float expansionRadius, float expansionSpeed)
    {
        const float duration = 0.26f;
        float elapsed = 0f;
        Vector3 initialScale = effect != null ? effect.transform.localScale : Vector3.one;
        SpriteRenderer[] renderers = effect != null ? effect.GetComponentsInChildren<SpriteRenderer>(true) : null;
        Color[] originalColors = new Color[renderers != null ? renderers.Length : 0];
        for (int i = 0; i < originalColors.Length; i++)
            originalColors[i] = renderers[i] != null ? renderers[i].color : Color.white;

        while (elapsed < duration && effect != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            float travel = Mathf.Clamp01(eased * expansionSpeed);
            effect.transform.position = center + direction * (expansionRadius * travel);
            effect.transform.localScale = Vector3.Lerp(initialScale * 0.7f, initialScale * 1.15f, eased);
            for (int i = 0; i < originalColors.Length; i++)
            {
                if (renderers[i] == null)
                    continue;
                Color color = originalColors[i];
                color.a *= 1f - t;
                renderers[i].color = color;
            }
            yield return null;
        }

        if (effect != null)
            Destroy(effect);
    }

    private void CreateSplitEggs(Vector2 position, Vector2 incomingVelocity, GameObject sourceEnemy)
    {
        Vector2 baseDirection = incomingVelocity.sqrMagnitude > 0.001f
            ? incomingVelocity.normalized
            : Vector2.up;
        float splitSpeed = Mathf.Max(ballSpeed, incomingVelocity.magnitude) * 1.25f;
        float splitRadius = ballRadius * 0.78f;
        // 以原本运动方向为基准，左、右两颗分别旋转 90 度。
        float[] angles = { 90f, -90f };
        string[] visualTemplates = { "Split Egg Left", "Split Egg Right" };
        Collider2D sourceCollider = sourceEnemy != null ? sourceEnemy.GetComponent<Collider2D>() : null;

        CreateSplitBurstEffect(position);
        PlaySound(MobileBounceAudio.SoundEffect.SplitEggSplit);
        for (int i = 0; i < angles.Length; i++)
        {
            Vector2 splitDirection = Quaternion.Euler(0f, 0f, angles[i]) * baseDirection;
            splitDirection = ApplySplitEggSafeDirection(splitDirection, baseDirection, angles[i]);
            Vector2 velocity = splitDirection * splitSpeed;
            Color splitColor = i == 0 ? new Color(0.25f, 0.85f, 1f) : new Color(1f, 0.72f, 0.18f);
            GameObject splitObject = CreateCircle(visualTemplates[i], splitRadius, splitColor, position);
            CreateEggVisualRoot(splitObject);
            SpriteRenderer renderer = splitObject.GetComponent<SpriteRenderer>();
            if (renderer != null)
                renderer.sortingOrder = EggSortingOrder;

            Ball splitBall = splitObject.AddComponent<Ball>();
            Collider2D splitCollider = splitObject.GetComponent<Collider2D>();
            Physics2D.IgnoreCollision(splitCollider, launcherCollider, true);
            for (int j = 0; j < activeBalls.Count; j++)
            {
                if (activeBalls[j] != null && activeBalls[j].GetComponent<Collider2D>() != null)
                    Physics2D.IgnoreCollision(splitCollider, activeBalls[j].GetComponent<Collider2D>(), true);
            }

            splitBall.Initialize(this, velocity, EggType.Split, true, sourceCollider);
            activeBalls.Add(splitBall);
        }
    }

    private Vector2 ApplySplitEggSafeDirection(Vector2 direction, Vector2 originalDirection, float sideAngle)
    {
        float safeAngle = Mathf.Clamp(splitEggHorizontalSafetyAngle, 1f, 45f);
        float safeRadians = safeAngle * Mathf.Deg2Rad;
        float minimumVerticalComponent = Mathf.Sin(safeRadians);

        if (Mathf.Abs(direction.y) >= minimumVerticalComponent)
            return direction.normalized;

        float horizontalSign = Mathf.Abs(direction.x) > 0.001f ? Mathf.Sign(direction.x) : Mathf.Sign(sideAngle);
        float verticalSign = Mathf.Abs(originalDirection.y) > 0.001f ? Mathf.Sign(originalDirection.y) : 1f;
        return new Vector2(
            horizontalSign * Mathf.Cos(safeRadians),
            verticalSign * Mathf.Sin(safeRadians)).normalized;
    }

    private void CreateSplitBurstEffect(Vector2 position)
    {
        GameObject effect = new GameObject("Split Egg Burst");
        effect.transform.position = position;
        SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
        renderer.sprite = CreateRingSprite(new Color(1f, 0.55f, 0.82f, 0.95f));
        renderer.sortingOrder = 320;
        ApplyVisualTemplate(effect, "Split Egg Burst", Vector3.one * 0.22f);
        StartCoroutine(AnimateSplitBurstEffect(effect));
    }

    private IEnumerator AnimateSplitBurstEffect(GameObject effect)
    {
        const float duration = 0.22f;
        float elapsed = 0f;
        Vector3 startScale = effect != null ? effect.transform.localScale : Vector3.one;
        SpriteRenderer[] renderers = effect != null ? effect.GetComponentsInChildren<SpriteRenderer>(true) : null;
        while (elapsed < duration && effect != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            effect.transform.localScale = Vector3.Lerp(startScale * 0.05f, startScale * 2.2f, t);
            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null)
                        continue;
                    Color color = renderers[i].color;
                    color.a = 0.95f * (1f - t);
                    renderers[i].color = color;
                }
            }
            yield return null;
        }

        if (effect != null)
            Destroy(effect);
    }

    private Sprite CreateRingSprite(Color color)
    {
        const int size = 48;
        Texture2D texture = new Texture2D(size, size);
        Vector2 center = Vector2.one * (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center) / size;
            texture.SetPixel(x, y, distance > 0.36f && distance < 0.46f ? color : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size, 0, SpriteMeshType.FullRect);
    }

    private Sprite CreateFlameSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x - (size - 1) * 0.5f) / (size * 0.5f);
            float ny = (y - (size - 1) * 0.5f) / (size * 0.5f);
            float body = nx * nx / 0.7f + (ny + 0.08f) * (ny + 0.08f) / 0.85f;
            bool tip = ny > 0.05f && Mathf.Abs(nx) < (1f - ny) * 0.42f;
            texture.SetPixel(x, y, body <= 1f || tip ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
    }

    public void CreateSnowBreakEffect(Vector3 position, Vector3 sourceScale)
    {
        int shardCount = 4;
        float shardSize = Mathf.Max(0.05f, sourceScale.x);
        for (int i = 0; i < shardCount; i++)
        {
            GameObject shard = new GameObject("Snow Egg Shard");
            shard.transform.position = position;
            SpriteRenderer renderer = shard.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateCircleSprite(new Color(0.75f, 0.95f, 1f, 1f));
            renderer.sortingOrder = EggSortingOrder;
            ApplyVisualTemplate(shard, "Snow Egg Shard", Vector3.one * shardSize);
            float angle = (Mathf.PI * 2f * i / shardCount) + Random.Range(-0.2f, 0.2f);
            Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.8f, 1.5f);
            StartCoroutine(AnimateSnowShard(shard, velocity));
        }
    }

    private IEnumerator AnimateSnowShard(GameObject shard, Vector2 velocity)
    {
        float duration = 0.35f;
        float elapsed = 0f;
        Vector3 initialScale = shard.transform.localScale;
        while (elapsed < duration && shard != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            shard.transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity += Vector2.down * 2.2f * Time.deltaTime;
            shard.transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, t);
            SpriteRenderer renderer = shard.GetComponent<SpriteRenderer>();
            if (renderer != null)
                renderer.color = new Color(renderer.color.r, renderer.color.g, renderer.color.b, 1f - t);
            yield return null;
        }

        if (shard != null)
            Destroy(shard);
    }

    private Transform FindVisualTemplate(string templateName)
    {
        if (visualLibrary == null)
            visualLibrary = UnityEngine.Object.FindFirstObjectByType<MobileBounceVisualLibrary>();
        if (visualLibrary == null)
            return null;

        Transform template = visualLibrary.transform.Find(templateName);
        if (template == null && templateName == "Brick")
            template = visualLibrary.transform.Find("Normal Enemy");
        return template;
    }

    private Vector3 GetConfiguredVisualTemplateScale(string templateName, Vector3 fallback)
    {
        Transform template = FindVisualTemplate(templateName);
        return template != null ? template.localScale : fallback;
    }

    private void BindBattleArtwork(GameObject target, string templateName, SpriteRenderer source = null)
    {
        if (visualLibrary == null) visualLibrary = FindFirstObjectByType<MobileBounceVisualLibrary>();
        if (visualLibrary == null) return;
        var settings = source != null ? visualLibrary.GetBattleArt(source) : visualLibrary.GetBattleArt(templateName);
        if (settings == null) return;
        BattleArtworkAdjustment adjustment = target.GetComponent<BattleArtworkAdjustment>();
        if (adjustment == null) adjustment = target.AddComponent<BattleArtworkAdjustment>();
        adjustment.settings = settings;
    }

    private void ApplyVisualTemplate(GameObject target, string templateName, Vector3 baseScale, Transform explicitTemplate = null)
    {
        if (templateName.Contains("Chest Health Bar Background"))
            templateName = "Chest Health Bar Background";
        else if (templateName.Contains("Chest Health Bar Fill"))
            templateName = "Chest Health Bar Fill";
        else if (templateName.Contains("Health Bar Background"))
            templateName = "Health Bar Background";
        else if (templateName.Contains("Health Bar Fill"))
            templateName = "Health Bar Fill";

        Transform template = explicitTemplate != null ? explicitTemplate : FindVisualTemplate(templateName);
        if (template == null)
        {
            target.transform.localScale = baseScale;
            return;
        }

        SpriteRenderer targetRenderer = target.GetComponent<SpriteRenderer>();
        SpriteRenderer templateRenderer = template.GetComponent<SpriteRenderer>();
        if (targetRenderer != null && templateRenderer != null)
        {
            targetRenderer.sprite = templateRenderer.sprite;
            targetRenderer.color = templateRenderer.color;
            targetRenderer.drawMode = templateRenderer.drawMode;
            targetRenderer.tileMode = templateRenderer.tileMode;
            targetRenderer.adaptiveModeThreshold = templateRenderer.adaptiveModeThreshold;
            targetRenderer.size = templateRenderer.size;
            targetRenderer.flipX = templateRenderer.flipX;
            targetRenderer.flipY = templateRenderer.flipY;
        }
        else if (targetRenderer != null)
        {
            UnityEngine.UI.Image templateImage = template.GetComponent<UnityEngine.UI.Image>();
            if (templateImage != null)
            {
                targetRenderer.sprite = templateImage.sprite;
                targetRenderer.color = templateImage.color;
            }
        }

        target.transform.localScale = template.localScale;
        BindBattleArtwork(target, templateName, template.GetComponent<SpriteRenderer>());

        // 素材库元素按完整层级复制，子物体上的 Sprite、Animator、粒子和自定义组件都会随对象进入游戏。
        for (int i = 0; i < template.childCount; i++)
        {
            Transform child = template.GetChild(i);
            UnityEngine.UI.Image childImage = child.GetComponent<UnityEngine.UI.Image>();
            if (childImage != null && childImage.sprite != null)
            {
                GameObject imageChild = new GameObject(child.name);
                imageChild.transform.SetParent(target.transform, false);
                imageChild.transform.localPosition = child.localPosition;
                imageChild.transform.localRotation = child.localRotation;
                imageChild.transform.localScale = child.localScale;
                SpriteRenderer imageRenderer = imageChild.AddComponent<SpriteRenderer>();
                imageRenderer.sprite = childImage.sprite;
                imageRenderer.color = childImage.color;
                imageRenderer.sortingOrder = targetRenderer != null ? targetRenderer.sortingOrder + 1 : 301;
                continue;
            }
            UnityEngine.Object.Instantiate(child.gameObject, target.transform, false);
        }
    }

    private void SetDiggingVisual(Transform enemy, bool digging)
    {
        if (enemy == null)
            return;

        if (digging)
        {
            if (diggingVisuals.ContainsKey(enemy))
                return;

            PlaySound(MobileBounceAudio.SoundEffect.Dig);

            Transform template = FindVisualTemplate("Digging Fox");
            // 挖洞造型完全由素材库中的手动子物体决定；没有子物体时不自动补图。
            if (template == null)
                return;

            List<SpriteRenderer> hiddenRenderers = new List<SpriteRenderer>();
            SpriteRenderer[] existingRenderers = enemy.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < existingRenderers.Length; i++)
            {
                SpriteRenderer renderer = existingRenderers[i];
                if (renderer == null || !renderer.enabled)
                    continue;

                renderer.enabled = false;
                hiddenRenderers.Add(renderer);
            }

            GameObject diggingObject = new GameObject("Digging Fox Visual");
            diggingObject.transform.SetParent(enemy, false);
            SpriteRenderer diggingRenderer = diggingObject.AddComponent<SpriteRenderer>();
            ApplyVisualTemplate(diggingObject, "Digging Fox", Vector3.one);
            Vector3 enemyScale = enemy.localScale;
            Vector3 templateScale = template != null ? template.localScale : enemyScale;
            // 子物体作为独立挖洞造型，按素材库根节点相对于狐狸本体的比例显示。
            diggingObject.transform.localScale = new Vector3(
                SafeScaleRatio(templateScale.x, enemyScale.x),
                SafeScaleRatio(templateScale.y, enemyScale.y),
                SafeScaleRatio(templateScale.z, enemyScale.z));
            bool hasManualDiggingParts = template.childCount > 0;
            if (diggingRenderer != null)
                diggingRenderer.enabled = !hasManualDiggingParts;
            SpriteRenderer[] diggingRenderers = diggingObject.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < diggingRenderers.Length; i++)
                if (diggingRenderers[i] != null && (hasManualDiggingParts || diggingRenderers[i] != diggingRenderer))
                    diggingRenderers[i].sortingOrder = diggingVisualSortingOrder;

            diggingHiddenRenderers[enemy] = hiddenRenderers;
            diggingVisuals[enemy] = diggingObject;
            return;
        }

        GameObject existingVisual;
        if (diggingVisuals.TryGetValue(enemy, out existingVisual))
        {
            if (existingVisual != null)
                Destroy(existingVisual);
            diggingVisuals.Remove(enemy);
        }

        List<SpriteRenderer> hiddenBaseRenderers;
        if (diggingHiddenRenderers.TryGetValue(enemy, out hiddenBaseRenderers))
        {
            for (int i = 0; i < hiddenBaseRenderers.Count; i++)
            {
                if (hiddenBaseRenderers[i] != null)
                    hiddenBaseRenderers[i].enabled = true;
            }
            diggingHiddenRenderers.Remove(enemy);
        }
    }

    private float SafeScaleRatio(float numerator, float denominator)
    {
        return Mathf.Abs(denominator) > 0.0001f ? numerator / denominator : numerator;
    }

    private void UpdateDiggingVisualAnimation(float elapsed)
    {
        int flipStep = Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, diggingVisualFlipInterval));
        bool flip = (flipStep & 1) == 1;
        foreach (KeyValuePair<Transform, GameObject> pair in diggingVisuals)
        {
            GameObject visual = pair.Value;
            if (visual == null)
                continue;

            Vector3 scale = visual.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (flip ? -1f : 1f);
            visual.transform.localScale = scale;
        }
    }

    public class Ball : MonoBehaviour
    {
        private MobileBounceGame owner;
        private EggType eggType;
        private float snowDamageMultiplier = 1f;
        private bool snowBroken;
        private Vector2 previousVelocity;
        private readonly HashSet<GameObject> ironHitTargets = new HashSet<GameObject>();
        private bool splitChild;
        private Collider2D ignoredSpawnCollider;
        private Transform visualRoot;

        public bool IsIronEgg => eggType == EggType.Iron;

        public void Initialize(MobileBounceGame game, Vector2 velocity, EggType type, bool isSplitChild = false, Collider2D colliderToIgnoreUntilClear = null)
        {
            owner = game;
            eggType = type;
            splitChild = isSplitChild;
            ignoredSpawnCollider = colliderToIgnoreUntilClear;
            visualRoot = transform.Find("Egg Visual");
            Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.linearVelocity = velocity;
            previousVelocity = velocity;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.freezeRotation = true;
            PhysicsMaterial2D material = new PhysicsMaterial2D("Ball Bouncy Material") { bounciness = 1f, friction = 0f };
            GetComponent<Collider2D>().sharedMaterial = material;
        }

        private void FixedUpdate()
        {
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body != null && body.linearVelocity.sqrMagnitude > 0.001f)
            {
                previousVelocity = body.linearVelocity;
                if (visualRoot != null)
                    visualRoot.up = body.linearVelocity.normalized;
                if (IsIronEgg)
                    CheckIronPenetration(body);
            }

            if (ignoredSpawnCollider != null)
            {
                Collider2D ownCollider = GetComponent<Collider2D>();
                if (ownCollider == null || !ignoredSpawnCollider.enabled || !Physics2D.Distance(ownCollider, ignoredSpawnCollider).isOverlapped)
                {
                    if (ownCollider != null && ignoredSpawnCollider != null)
                        Physics2D.IgnoreCollision(ownCollider, ignoredSpawnCollider, false);
                    ignoredSpawnCollider = null;
                }
            }
        }

        public int GetDamageAmount(int baseDamage)
        {
            float multiplier = eggType == EggType.Snow ? snowDamageMultiplier :
                eggType == EggType.Iron ? owner.ironDamageMultiplier :
                eggType == EggType.Lightning ? owner.lightningDamageMultiplier :
                eggType == EggType.Sun ? owner.sunlightEggDamageMultiplier :
                eggType == EggType.Baby ? owner.babyEggBaseDamageMultiplier + owner.completedTurns * owner.babyEggDamageIncreasePerTurn :
                eggType == EggType.Split ? (splitChild ? 0.3f : 1f) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(baseDamage * owner.GetPlayerDamageMultiplier() * multiplier));
        }

        public int GetImpactDamage(int baseDamage, GameObject target)
        {
            owner.RecordFoxImpact(target, previousVelocity);
            return GetDamageAmount(baseDamage);
        }

        private GameObject GetIronTarget(Collider2D collider)
        {
            if (collider == null) return null;
            Transform part = collider.transform;
            while (part != null)
            {
                if (owner.IsFox(part.gameObject) || part.GetComponent<Chest>() != null || part.GetComponent<HealthPotion>() != null)
                    return part.gameObject;
                part = part.parent;
            }
            return null;
        }

        private void CheckIronPenetration(Rigidbody2D body)
        {
            if (owner == null || owner.gameOver) return;
            Collider2D own = GetComponent<Collider2D>();
            if (own == null) return;
            Vector2 direction = body.linearVelocity.normalized;
            float distance = body.linearVelocity.magnitude * Time.fixedDeltaTime;
            Bounds bounds = own.bounds;
            RaycastHit2D[] hits = Physics2D.BoxCastAll(bounds.center, bounds.size, 0f, direction, distance);
            float wallDistance = distance;
            foreach (RaycastHit2D hit in hits)
                if (hit.collider != null && !hit.collider.isTrigger && hit.collider != own
                    && hit.collider.gameObject.name.Contains("Wall"))
                    wallDistance = Mathf.Min(wallDistance, hit.distance);
            HashSet<GameObject> encountered = new HashSet<GameObject>();
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.distance > wallDistance + 0.001f) continue;
                GameObject target = GetIronTarget(hit.collider);
                if (target == null || owner.defeatedFoxes.Contains(target)) continue;
                encountered.Add(target);
                // Ignore before the physics step, so penetrable targets cannot reverse velocity.
                foreach (Collider2D targetCollider in target.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(own, targetCollider, true);
                if (ApplyIronDamage(target))
                {
                    owner.CreateIronHitEffect(hit.point - direction * 0.08f, -direction);
                }
            }
            // Deduplicate while crossing, but permit a new hit after leaving and returning.
            ironHitTargets.IntersectWith(encountered);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (owner == null)
                return;

            GameObject ironTarget = IsIronEgg ? GetIronTarget(collision.collider) : null;
            if (ironTarget != null)
            {
                bool damaged = ApplyIronDamage(ironTarget);
                Vector2 travelDirection = previousVelocity.sqrMagnitude > 0.001f
                    ? previousVelocity.normalized
                    : (Vector2)transform.up;
                Vector2 impactPoint = collision.GetContact(0).point - travelDirection * 0.08f;
                if (damaged)
                    owner.CreateIronHitEffect(impactPoint, -travelDirection);

                Collider2D ownCollider = GetComponent<Collider2D>();
                if (ownCollider != null && collision.collider != null)
                    Physics2D.IgnoreCollision(ownCollider, collision.collider, true);

                Rigidbody2D ironBody = GetComponent<Rigidbody2D>();
                if (ironBody != null && previousVelocity.sqrMagnitude > 0.001f)
                    ironBody.linearVelocity = previousVelocity;
                return;
            }

            // Walls use the common bounce; object hits use each egg's assigned sound.
            bool hitObject = GetIronTarget(collision.collider) != null;
            MobileBounceAudio.SoundEffect impact = MobileBounceAudio.SoundEffect.EggBounce;
            if (hitObject)
            {
                if (eggType == EggType.Fire) impact = MobileBounceAudio.SoundEffect.FireEggBounce;
                else if (eggType == EggType.Snow) impact = MobileBounceAudio.SoundEffect.SnowEggBounce;
                else if (eggType == EggType.Lightning) impact = MobileBounceAudio.SoundEffect.ThunderEggBounce;
                else if (eggType == EggType.Baby) impact = MobileBounceAudio.SoundEffect.BabyEggBounce;
            }
            owner.PlaySound(impact);

            bool hitBoss = collision.gameObject.GetComponent<BossEnemy>() != null;

            if (owner.IsFox(collision.gameObject) && !hitBoss && eggType == EggType.Fire)
                owner.RegisterBurningFox(collision.gameObject);

            if (owner.IsFox(collision.gameObject) && !hitBoss && eggType == EggType.Split && !splitChild)
            {
                splitChild = true;
                owner.CreateSplitEggs(transform.position, previousVelocity, collision.gameObject);
                owner.NotifyBallFinished(this);
                Destroy(gameObject);
                return;
            }


            if (owner.IsFox(collision.gameObject) && !hitBoss && eggType == EggType.Lightning)
                owner.ApplyLightningChain(collision.gameObject);

            if (owner.IsFox(collision.gameObject) && !hitBoss && eggType == EggType.Sun)
                owner.TryCreateSunlight(collision.gameObject);

            if (eggType != EggType.Snow || snowBroken)
                return;

            snowDamageMultiplier += 0.1f;
            // 雪球的外观和 BoxCollider2D 都跟随 Transform 一起放大。
            float visualGrowth = 1f + (snowDamageMultiplier - 1f) * 3.75f;
            transform.localScale = owner.GetConfiguredVisualTemplateScale(
                "Snow Egg", Vector3.one * owner.ballRadius * 2f) * visualGrowth;
            if (snowDamageMultiplier >= 1.8f)
            {
                snowDamageMultiplier = 1.8f;
                snowBroken = true;
                owner.CreateSnowBreakEffect(transform.position, transform.localScale);
                owner.NotifyBallFinished(this);
                Destroy(gameObject);
            }
        }

        private bool ApplyIronDamage(GameObject target)
        {
            if (target == null || !ironHitTargets.Add(target))
                return false;

            if (owner.IsFox(target))
                owner.ApplyFoxDamage(target, GetImpactDamage(owner.brickDamagePerHit, target));
            else if (target.TryGetComponent<Chest>(out Chest chest))
                chest.TakeIronDamage(GetDamageAmount(owner.chestDamagePerHit));
            else if (target.TryGetComponent<HealthPotion>(out HealthPotion potion))
                potion.TakeIronDamage(GetDamageAmount(owner.healthPotionDamagePerHit));
            return true;
        }
    }

    public class Brick : MonoBehaviour
    {
        public float HealthRatio => Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        public void ScaleWaveHealth(float factor)
        {
            float ratio = (float)currentHealth / Mathf.Max(1, maxHealth);
            maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * factor));
            currentHealth = Mathf.Clamp(Mathf.RoundToInt(maxHealth * ratio), 1, maxHealth);
            UpdateHealthBar();
        }
        private MobileBounceGame owner;
        private int maxHealth;
        private int currentHealth;
        private int damagePerHit;
        private Transform healthFill;
        private float barWidth;

        public void Initialize(MobileBounceGame game, int health, int damage, float visualSize)
        {
            owner = game;
            maxHealth = Mathf.Max(1, health);
            currentHealth = maxHealth;
            damagePerHit = Mathf.Max(1, damage);
            barWidth = 1f;
            healthFill = owner != null ? owner.CreateHealthBarWidget(transform, "Enemy Health Bar", "Enemy Health Bar", owner.GetStandardHealthBarWorldWidth(), false) : null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Ball ball = collision.gameObject.GetComponent<Ball>();
            if (ball != null && !ball.IsIronEgg)
                TakeDamage(ball.GetImpactDamage(damagePerHit, gameObject));
        }

        public void TakeDamage(int damage)
        {
            currentHealth -= Mathf.Max(1, damage);
            if (owner != null)
            {
                owner.PlayFoxDamageFlash(gameObject);
                if (currentHealth > 0) owner.PlayFoxHitAnimation(gameObject);
            }
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                if (owner != null)
                    owner.MarkFoxDefeated(gameObject);
            }
        }

        private void CreateHealthBar(float visualSize)
        {
            float barHeight = 0.07f;
            float barOffset = owner != null ? owner.healthBarBottomEdgeOffset : 0.08f;

            GameObject background = CreateBarPart("Health Bar Background", new Color(0.12f, 0.04f, 0.05f, 0.95f));
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 0f);
            background.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            background.GetComponent<SpriteRenderer>().sortingOrder = 110;

            GameObject fill = CreateBarPart("Health Bar Fill", new Color(1f, 0.12f, 0.12f, 0.95f));
            fill.transform.SetParent(transform, false);
            fill.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), -0.01f);
            fill.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            fill.GetComponent<SpriteRenderer>().sortingOrder = 111;
            healthFill = fill.transform;
        }

        private void UpdateHealthBar()
        {
            if (healthFill == null)
                return;

            float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);
            healthFill.localScale = new Vector3(barWidth * ratio, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, healthFill.localPosition.y, healthFill.localPosition.z);
        }

        private GameObject CreateBarPart(string name, Color color)
        {
            GameObject bar = new GameObject(name);
            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            if (owner != null)
                owner.ApplyVisualTemplate(bar, name, Vector3.one);
            return bar;
        }
    }

    public class Chest : MonoBehaviour
    {
        private NestJuice nestJuice;
        private int initialHealth;
        private MobileBounceGame owner;
        private int currentHealth;
        private int damagePerHit;
        private Transform healthFill;
        private float barWidth;
        private bool isOpening;

        public void Initialize(MobileBounceGame game, int health, int damage, float visualSize)
        {
            owner = game;
            currentHealth = Mathf.Max(1, health);
            initialHealth = currentHealth;
            nestJuice = gameObject.AddComponent<NestJuice>();
            nestJuice.Initialize(game);
            damagePerHit = Mathf.Max(1, damage);
            barWidth = 1f;
            healthFill = owner != null ? owner.CreateHealthBarWidget(transform, "Chest Health Bar", "Chest Health Bar", owner.GetStandardHealthBarWorldWidth(), true) : null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isOpening)
                return;

            Ball ball = collision.gameObject.GetComponent<Ball>();
            if (ball == null || ball.IsIronEgg)
                return;

            currentHealth -= damagePerHit;
            if (currentHealth > 0 && owner != null)
                nestJuice.Hit((float)currentHealth / initialHealth);
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                isOpening = true;
                Collider2D collider = GetComponent<Collider2D>();
                if (collider != null)
                    collider.enabled = false;
                StartCoroutine(OpenChestAnimation());
            }
        }

        public void TakeIronDamage(int damage)
        {
            if (isOpening)
                return;

            currentHealth -= Mathf.Max(1, damage);
            if (currentHealth > 0 && owner != null)
                nestJuice.Hit((float)currentHealth / initialHealth);
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                isOpening = true;
                Collider2D collider = GetComponent<Collider2D>();
                if (collider != null)
                    collider.enabled = false;
                StartCoroutine(OpenChestAnimation());
            }
        }

        private IEnumerator OpenChestAnimation()
        {
            if (owner != null)
                owner.PlaySound(MobileBounceAudio.SoundEffect.BoxCrash);
            if (nestJuice != null)
                yield return nestJuice.BreakApart();
            if (owner != null)
            {
                float choiceDelay = Mathf.Max(0f, owner.chestArtifactChoiceDelay);
                if (choiceDelay > 0f)
                    yield return new WaitForSecondsRealtime(choiceDelay);
                owner.openedChestCount++;
                owner.ShowArtifactChoices();
            }
            Destroy(gameObject);
        }

        private void CreateHealthBar(float visualSize)
        {
            float barHeight = 0.07f;
            float barOffset = owner != null ? owner.healthBarBottomEdgeOffset : 0.08f;
            GameObject background = CreateBarPart("Chest Health Bar Background", new Color(0.12f, 0.08f, 0.02f, 0.95f));
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 0f);
            background.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            background.GetComponent<SpriteRenderer>().sortingOrder = 110;

            GameObject fill = CreateBarPart("Chest Health Bar Fill", new Color(0.2f, 1f, 0.25f, 0.95f));
            fill.transform.SetParent(transform, false);
            fill.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), -0.01f);
            fill.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            fill.GetComponent<SpriteRenderer>().sortingOrder = 111;
            healthFill = fill.transform;
        }

        private void UpdateHealthBar()
        {
            if (healthFill == null)
                return;

            float ratio = Mathf.Clamp01((float)currentHealth / Mathf.Max(1, owner.chestMaxHealth));
            healthFill.localScale = new Vector3(barWidth * ratio, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, healthFill.localPosition.y, healthFill.localPosition.z);
        }

        private GameObject CreateBarPart(string name, Color color)
        {
            GameObject bar = new GameObject(name);
            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            if (owner != null)
                owner.ApplyVisualTemplate(bar, name, Vector3.one);
            return bar;
        }
    }

    public class HealthPotion : MonoBehaviour
    {
        private MobileBounceGame owner;
        private int maxHealth;
        private int currentHealth;
        private int damagePerHit;
        private Transform healthFill;
        private float barWidth;
        private bool isBreaking;

        public void Initialize(MobileBounceGame game, int health, int damage, float visualSize)
        {
            owner = game;
            maxHealth = Mathf.Max(1, health);
            currentHealth = maxHealth;
            damagePerHit = Mathf.Max(1, damage);
            barWidth = 1f;
            healthFill = owner != null ? owner.CreateHealthBarWidget(transform, "Chest Health Bar", "Health Potion Health Bar", owner.GetStandardHealthBarWorldWidth(), true) : null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isBreaking)
                return;

            Ball ball = collision.gameObject.GetComponent<Ball>();
            if (ball != null && !ball.IsIronEgg)
                TakeDamage(ball.GetImpactDamage(damagePerHit, gameObject));
        }

        public void TakeIronDamage(int damage)
        {
            TakeDamage(damage);
        }

        private void TakeDamage(int damage)
        {
            currentHealth -= Mathf.Max(1, damage);
            if (currentHealth > 0 && owner != null)
                owner.PlayObjectHitAnimation(gameObject);
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                isBreaking = true;
                if (owner != null)
                    owner.PlaySound(MobileBounceAudio.SoundEffect.BoxCrash);
                Collider2D collider = GetComponent<Collider2D>();
                if (collider != null)
                    collider.enabled = false;
                if (owner != null)
                {
                    owner.RestorePlayerHealth(owner.healthPotionRestoreAmount);
                    owner.ShowHealthGainEffect(transform.position, owner.healthPotionRestoreAmount);
                }
                StartCoroutine(BreakPotionAnimation());
            }
        }

        private IEnumerator BreakPotionAnimation()
        {
            Vector3 startPosition = transform.position;
            Vector3 targetScale = transform.localScale;
            float duration = 0.35f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float bounce = Mathf.Sin(t * Mathf.PI);
                transform.position = startPosition + Vector3.up * (bounce * 0.2f);
                transform.localScale = new Vector3(
                    targetScale.x * (1f + bounce * 0.14f),
                    targetScale.y * (1f - bounce * 0.18f),
                    targetScale.z);
                yield return null;
            }

            if (gameObject != null)
                Destroy(gameObject);
        }

        private void CreateHealthBar(float visualSize)
        {
            float barHeight = 0.07f;
            float barOffset = owner != null ? owner.healthBarBottomEdgeOffset : 0.08f;
            GameObject background = CreateBarPart("Health Bar Background", new Color(0.12f, 0.04f, 0.05f, 0.95f));
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 0f);
            background.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            background.GetComponent<SpriteRenderer>().sortingOrder = 110;

            GameObject fill = CreateBarPart("Health Bar Fill", new Color(1f, 0.12f, 0.12f, 0.95f));
            fill.transform.SetParent(transform, false);
            fill.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), -0.01f);
            fill.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            fill.GetComponent<SpriteRenderer>().sortingOrder = 111;
            healthFill = fill.transform;
        }

        private void UpdateHealthBar()
        {
            if (healthFill == null)
                return;

            float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);
            healthFill.localScale = new Vector3(barWidth * ratio, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, healthFill.localPosition.y, healthFill.localPosition.z);
        }

        private GameObject CreateBarPart(string name, Color color)
        {
            GameObject bar = new GameObject(name);
            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            if (owner != null)
                owner.ApplyVisualTemplate(bar, name, Vector3.one);
            if (name == "Health Bar Fill")
                renderer.color = new Color(0.2f, 1f, 0.25f, 0.95f);
            return bar;
        }
    }

    public class ShooterEnemy : MonoBehaviour
    {
        public float HealthRatio => Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        public void ScaleWaveHealth(float factor)
        {
            float ratio = (float)currentHealth / Mathf.Max(1, maxHealth);
            maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * factor));
            currentHealth = Mathf.Clamp(Mathf.RoundToInt(maxHealth * ratio), 1, maxHealth);
            UpdateHealthBar();
        }
        private MobileBounceGame owner;
        private int maxHealth;
        private int currentHealth;
        private int damagePerHit;
        private Transform healthFill;
        private float barWidth;

        public void Initialize(MobileBounceGame game, int health, int damage, float visualSize)
        {
            owner = game;
            maxHealth = Mathf.Max(1, health);
            currentHealth = maxHealth;
            damagePerHit = Mathf.Max(1, damage);
            barWidth = 1f;
            healthFill = owner != null ? owner.CreateHealthBarWidget(transform, "Enemy Health Bar", "Shooter Health Bar", owner.GetStandardHealthBarWorldWidth(), false) : null;
        }

        public void FireAtPlayer(MobileBounceGame game, Vector3 playerPosition)
        {
            game.PlaySound(MobileBounceAudio.SoundEffect.FoxAttack);
            Vector2 targetOffset = playerPosition - transform.position;

            GameObject projectile = game.CreateCircle("Enemy Projectile", 0.12f, new Color(1f, 0.35f, 0.8f), transform.position);
            SpriteRenderer projectileRenderer = projectile.GetComponent<SpriteRenderer>();
            if (projectileRenderer != null)
                projectileRenderer.sortingOrder = game.shooterProjectileSortingOrder;
            BoxCollider2D projectileCollider = projectile.GetComponent<BoxCollider2D>();
            projectileCollider.isTrigger = true;
            Physics2D.IgnoreCollision(projectileCollider, GetComponent<Collider2D>(), true);
            Rigidbody2D body = projectile.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            EnemyProjectile projectileComponent = projectile.AddComponent<EnemyProjectile>();
            projectileComponent.Initialize(game);
            float horizontalDistance = Mathf.Abs(targetOffset.x);
            float flightDuration = Mathf.Max(0.35f, horizontalDistance / Mathf.Max(0.1f, game.shooterProjectileSpeed));
            flightDuration *= Mathf.Max(0.1f, game.shooterProjectileFlightDurationMultiplier);
            Vector2 controlPoint = (Vector2)transform.position + targetOffset * 0.5f;
            controlPoint.y += game.shooterProjectileArcLift;
            projectileComponent.ConfigureBezier((Vector2)transform.position, (Vector2)playerPosition, controlPoint, flightDuration);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Ball ball = collision.gameObject.GetComponent<Ball>();
            if (ball != null && !ball.IsIronEgg)
                TakeDamage(ball.GetImpactDamage(damagePerHit, gameObject));
        }

        public void TakeDamage(int damage)
        {
            currentHealth -= Mathf.Max(1, damage);
            if (owner != null)
            {
                owner.PlayFoxDamageFlash(gameObject);
                if (currentHealth > 0) owner.PlayFoxHitAnimation(gameObject);
            }
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                if (owner != null)
                    owner.MarkFoxDefeated(gameObject);
            }
        }

        private void CreateHealthBar(float visualSize)
        {
            float barHeight = 0.07f;
            float barOffset = owner != null ? owner.healthBarBottomEdgeOffset : 0.08f;
            GameObject background = CreateBarPart("Shooter Health Bar Background", new Color(0.12f, 0.04f, 0.16f, 0.95f));
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 0f);
            background.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            background.GetComponent<SpriteRenderer>().sortingOrder = 110;

            GameObject fill = CreateBarPart("Shooter Health Bar Fill", new Color(1f, 0.12f, 0.12f, 0.95f));
            fill.transform.SetParent(transform, false);
            fill.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), -0.01f);
            fill.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            fill.GetComponent<SpriteRenderer>().sortingOrder = 111;
            healthFill = fill.transform;
        }

        private void UpdateHealthBar()
        {
            if (healthFill == null)
                return;

            float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);
            healthFill.localScale = new Vector3(barWidth * ratio, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, healthFill.localPosition.y, healthFill.localPosition.z);
        }

        private GameObject CreateBarPart(string name, Color color)
        {
            GameObject bar = new GameObject(name);
            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            if (owner != null)
                owner.ApplyVisualTemplate(bar, name, Vector3.one);
            return bar;
        }
    }

    public class TankEnemy : MonoBehaviour
    {
        public float HealthRatio => Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        public void ScaleWaveHealth(float factor)
        {
            float ratio = (float)currentHealth / Mathf.Max(1, maxHealth);
            maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * factor));
            currentHealth = Mathf.Clamp(Mathf.RoundToInt(maxHealth * ratio), 1, maxHealth);
            UpdateHealthBar();
        }
        private MobileBounceGame owner;
        private int maxHealth;
        private int currentHealth;
        private int damagePerHit;
        private Transform healthFill;
        private float barWidth;

        public void Initialize(MobileBounceGame game, int health, int damage, float visualSize)
        {
            owner = game;
            maxHealth = Mathf.Max(1, health);
            currentHealth = maxHealth;
            damagePerHit = Mathf.Max(1, damage);
            barWidth = 1f;
            healthFill = owner != null ? owner.CreateHealthBarWidget(transform, "Enemy Health Bar", "Tank Health Bar", owner.GetStandardHealthBarWorldWidth(), false) : null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Ball ball = collision.gameObject.GetComponent<Ball>();
            if (ball != null && !ball.IsIronEgg)
                TakeDamage(ball.GetImpactDamage(damagePerHit, gameObject));
        }

        public void TakeDamage(int damage)
        {
            currentHealth -= Mathf.Max(1, damage);
            if (owner != null)
            {
                owner.PlayFoxDamageFlash(gameObject);
                if (currentHealth > 0) owner.PlayFoxHitAnimation(gameObject);
            }
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                if (owner != null)
                    owner.MarkFoxDefeated(gameObject);
            }
        }

        private void CreateHealthBar(float visualSize)
        {
            float barHeight = 0.07f;
            float barOffset = owner != null ? owner.healthBarBottomEdgeOffset : 0.08f;
            GameObject background = CreateBarPart("Tank Enemy Health Bar Background", new Color(0.03f, 0.06f, 0.14f, 0.95f));
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 0f);
            background.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            background.GetComponent<SpriteRenderer>().sortingOrder = 110;

            GameObject fill = CreateBarPart("Tank Enemy Health Bar Fill", new Color(1f, 0.12f, 0.12f, 0.95f));
            fill.transform.SetParent(transform, false);
            fill.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), -0.01f);
            fill.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            fill.GetComponent<SpriteRenderer>().sortingOrder = 111;
            healthFill = fill.transform;
        }

        private void UpdateHealthBar()
        {
            if (healthFill == null)
                return;

            float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);
            healthFill.localScale = new Vector3(barWidth * ratio, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, healthFill.localPosition.y, healthFill.localPosition.z);
        }

        private GameObject CreateBarPart(string name, Color color)
        {
            GameObject bar = new GameObject(name);
            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            if (owner != null)
                owner.ApplyVisualTemplate(bar, name, Vector3.one);
            return bar;
        }
    }

    public class DashEnemy : MonoBehaviour
    {
        public float HealthRatio => Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        public void ScaleWaveHealth(float factor)
        {
            float ratio = (float)currentHealth / Mathf.Max(1, maxHealth);
            maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * factor));
            currentHealth = Mathf.Clamp(Mathf.RoundToInt(maxHealth * ratio), 1, maxHealth);
            UpdateHealthBar();
        }
        private MobileBounceGame owner;
        private int maxHealth;
        private int currentHealth;
        private int damagePerHit;
        private Transform healthFill;
        private float barWidth;

        public void Initialize(MobileBounceGame game, int health, int damage, float visualSize)
        {
            owner = game;
            maxHealth = Mathf.Max(1, health);
            currentHealth = maxHealth;
            damagePerHit = Mathf.Max(1, damage);
            barWidth = 1f;
            healthFill = owner != null ? owner.CreateHealthBarWidget(transform, "Enemy Health Bar", "Dash Health Bar", owner.GetStandardHealthBarWorldWidth(), false) : null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Ball ball = collision.gameObject.GetComponent<Ball>();
            if (ball != null && !ball.IsIronEgg)
                TakeDamage(ball.GetImpactDamage(damagePerHit, gameObject));
        }

        public void TakeDamage(int damage)
        {
            currentHealth -= Mathf.Max(1, damage);
            if (owner != null)
            {
                owner.PlayFoxDamageFlash(gameObject);
                if (currentHealth > 0) owner.PlayFoxHitAnimation(gameObject);
            }
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                if (owner != null)
                    owner.MarkFoxDefeated(gameObject);
            }
        }

        private void CreateHealthBar(float visualSize)
        {
            float barHeight = 0.07f;
            float barOffset = owner != null ? owner.healthBarBottomEdgeOffset : 0.08f;
            GameObject background = CreateBarPart("Dash Enemy Health Bar Background", new Color(0.04f, 0.14f, 0.06f, 0.95f));
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 0f);
            background.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            background.GetComponent<SpriteRenderer>().sortingOrder = 110;

            GameObject fill = CreateBarPart("Dash Enemy Health Bar Fill", new Color(1f, 0.12f, 0.12f, 0.95f));
            fill.transform.SetParent(transform, false);
            fill.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), -0.01f);
            fill.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)), 1f);
            fill.GetComponent<SpriteRenderer>().sortingOrder = 111;
            healthFill = fill.transform;
        }

        private void UpdateHealthBar()
        {
            if (healthFill == null)
                return;

            float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);
            healthFill.localScale = new Vector3(barWidth * ratio, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, healthFill.localPosition.y, healthFill.localPosition.z);
        }

        private GameObject CreateBarPart(string name, Color color)
        {
            GameObject bar = new GameObject(name);
            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            if (owner != null)
                owner.ApplyVisualTemplate(bar, name, Vector3.one);
            return bar;
        }
    }

    public class BossEnemy : MonoBehaviour
    {
        public float HealthRatio => Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        private MobileBounceGame owner;
        private int maxHealth;
        private int currentHealth;
        private int damagePerHit;
        private Transform healthFill;
        private float barWidth;

        public void Initialize(MobileBounceGame game, int health, int damage, float visualWidth, float visualHeight)
        {
            owner = game;
            maxHealth = Mathf.Max(1, health);
            currentHealth = maxHealth;
            damagePerHit = Mathf.Max(1, damage);
            float targetHealthBarWorldWidth = owner.GetBossHealthBarWorldWidth();
            barWidth = 1f;
            healthFill = owner.CreateHealthBarWidget(transform, "Boss Health Bar", "Boss Health Bar", targetHealthBarWorldWidth, false);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Ball ball = collision.gameObject.GetComponent<Ball>();
            if (ball != null && !ball.IsIronEgg)
                TakeDamage(ball.GetImpactDamage(damagePerHit, gameObject));
        }

        public void TakeIronDamage(int damage)
        {
            TakeDamage(damage);
        }

        public void TakeDamage(int damage)
        {
            if (owner != null && owner.defeatedFoxes.Contains(gameObject))
                return;

            currentHealth -= Mathf.Max(1, damage);
            if (owner != null)
            {
                owner.PlayFoxDamageFlash(gameObject);
                if (currentHealth > 0) owner.PlayFoxHitAnimation(gameObject);
            }
            UpdateHealthBar();
            if (currentHealth <= 0)
            {
                MobileBounceGame.HideHealthBar(healthFill);
                if (owner != null)
                    owner.MarkFoxDefeated(gameObject);
            }
        }

        private void CreateHealthBar(float visualHeight)
        {
            float barHeight = 0.07f;
            float barOffset = owner != null ? owner.healthBarBottomEdgeOffset : 0.08f;
            GameObject background = CreateBarPart("Boss Health Bar Background", new Color(0.12f, 0.04f, 0.05f, 0.95f));
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, visualHeight), 0f);
            background.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, visualHeight), 1f);
            background.GetComponent<SpriteRenderer>().sortingOrder = 110;

            GameObject fill = CreateBarPart("Boss Health Bar Fill", new Color(1f, 0.12f, 0.12f, 0.95f));
            fill.transform.SetParent(transform, false);
            fill.transform.localPosition = new Vector3(0f, -0.5f - barOffset / Mathf.Max(0.01f, visualHeight), -0.01f);
            fill.transform.localScale = new Vector3(barWidth, barHeight / Mathf.Max(0.01f, visualHeight), 1f);
            fill.GetComponent<SpriteRenderer>().sortingOrder = 111;
            healthFill = fill.transform;
        }

        private void UpdateHealthBar()
        {
            if (healthFill == null)
                return;

            float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);
            healthFill.localScale = new Vector3(barWidth * ratio, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, healthFill.localPosition.y, healthFill.localPosition.z);
        }

        private GameObject CreateBarPart(string name, Color color)
        {
            GameObject bar = new GameObject(name);
            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            if (owner != null)
                owner.ApplyVisualTemplate(bar, name, Vector3.one);
            return bar;
        }
    }

    public class EnemyProjectile : MonoBehaviour
    {
        private MobileBounceGame owner;
        private Vector3 baseScale;
        private Rigidbody2D body;
        private Vector2 bezierStart;
        private Vector2 bezierControl;
        private Vector2 bezierTarget;
        private float bezierDuration;
        private float bezierElapsed;
        private float rotationDirection;
        private bool bezierConfigured;

        public void Initialize(MobileBounceGame game)
        {
            owner = game;
            baseScale = transform.localScale;
            body = GetComponent<Rigidbody2D>();
        }

        public void ConfigureBezier(Vector2 start, Vector2 target, Vector2 control, float duration)
        {
            bezierStart = start;
            bezierControl = control;
            bezierTarget = target;
            bezierDuration = Mathf.Max(0.01f, duration);
            bezierElapsed = 0f;
            rotationDirection = Mathf.Sign(target.x - start.x);
            bezierConfigured = true;
        }

        private void Update()
        {
            if (owner == null || transform.position.y < owner.minimumAimY - 2f || Mathf.Abs(transform.position.x) > owner.boardHalfWidth + 2f)
            {
                Destroy(gameObject);
                return;
            }

            if (bezierConfigured)
            {
                bezierElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(bezierElapsed / bezierDuration);
                float inverseT = 1f - t;
                Vector2 position = inverseT * inverseT * bezierStart
                    + 2f * inverseT * t * bezierControl
                    + t * t * bezierTarget;
                if (body != null)
                    body.MovePosition(position);
                else
                    transform.position = position;

                float ascentRatio = Mathf.Clamp01((0.5f - t) * 2f);
                float descentRatio = Mathf.Clamp01((t - 0.5f) * 2f);
                float scaleRatio = t <= 0.5f
                    ? Mathf.Lerp(1f, owner.shooterProjectileMinScale, ascentRatio)
                    : Mathf.Lerp(1f, owner.shooterProjectileMaxScale, descentRatio);
                transform.localScale = baseScale * scaleRatio;
                transform.Rotate(0f, 0f, -rotationDirection * owner.shooterProjectileSpinSpeed * Time.deltaTime);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (owner != null && other.gameObject == owner.launcher.gameObject)
            {
                owner.ApplyPlayerDamage(owner.shooterProjectileDamage);
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (owner != null)
                owner.OnEnemyProjectileDestroyed();
        }
    }
}
