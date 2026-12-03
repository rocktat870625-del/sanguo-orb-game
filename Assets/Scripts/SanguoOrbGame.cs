using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

// 三国转珠：竖屏 6x5，八方向拉珠（可任意折返/无限转），10 秒限时，三消/五消支援/连锁 Combo。
// 六色：火0(攻击) 水1(回血) 木2(回血+攻) 光3(强攻) 暗4(吸血) 心5(大回血)
// 敌人回合攻击；我方五武将队伍；敌人 HP 归零胜，队伍 HP 归零败。
public class SanguoOrbGame : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerDownHandler
{
    public const int COLS = 6, ROWS = 5, COUNT = COLS * ROWS;
    public const float DRAG_TIME = 10f;   // 转珠限时 10 秒

    [Header("Board")]
    public RectTransform boardRect;
    public Image[] orbImages = new Image[COUNT];
    public RectTransform[] orbRects = new RectTransform[COUNT];
    public Image[] orbHalos = new Image[COUNT];
    public Sprite[] orbSprites = new Sprite[6];
    public Sprite glowSprite;
    public Color[] orbColors = new Color[6];

    [Header("HUD")]
    public Text roundText;
    public Text timerText;
    public Text comboText;
    public GameObject comboBanner;
    public GameObject combo3Fx;
    public GameObject combo5Fx;
    int comboStreak = 0;
    public Text effectText;
    public Text damageText;
    public Image enemyHpFill;
    public Text enemyHpText;
    public Text enemyCountText;
    public Image enemyPortrait;
    public Image enemyFlash;
    public Image enemyShadow; // 厚度阴影：同图染深灰、斜后偏移，衬出人物向前凸出的立体感
    public Image enemyPlate;
    public Image enemyBright; // 敌将区明亮内层
    public Image enemyAura;   // Boss 攻击起手气场（斜后方红色光晕）
    public Sprite[] enemySprites = new Sprite[9];
    public Text enemyAtkText;
    public Text enemyElemText;  // 敌方属性与克制提示（副本用）
    public Text enemyCounterText; // 旁述：边个属性可以克制佢
    public Text enemyBeatText;    // 旁述：佢本身属性克制边色珠
    public Text stageInfoText;
    public Text stageNameText;
    public Text enemyNameText;
    public GameObject bossBadge;
    public Text bossBadgeText;
    public Image teamBigHpFill;
    public Text teamHpText;
    public Image[] teamPortraits = new Image[5];
    public RectTransform[] teamPortraitRects = new RectTransform[5];
    public Text[] teamDmgTexts = new Text[5];
    public Vector2[] teamBasePos = new Vector2[5];
    public int[] teamElement = new int[5];
    public Text skillText;
    public Text levelText;
    public Image xpBarFill;
    public GameObject resultPanel;
    public GameObject dungeonBtn;
    public GameObject exitDungeonBtn;
    public Text dungeonCountText;
    public Text resultTitle;
    public Text resultDesc;
    public Image winImage;
    public Image loseImage;
    public SanguoCardShop shop;

    [Header("Card Drop FX")]
    public Sprite[] allCardSprites;
    public GameObject dropFxPanel;
    public Image dropFxArt;
    public Image dropFxGlow;
    public Text dropFxName;
    public Text dropFxRarity;
    public Text dropFxRole;
    public Text dropFxBonus;

    public static readonly string[] TYPE_NAME = { "火", "水", "木", "金", "土", "心" };
    static readonly int[] ATK_PER = { 34, 16, 22, 46, 30, 0 }; // 火 水 木 光 暗 心
    int HeroOf(int element)
    {
        for (int h = 0; h < 5; h++) if (teamElement[h] == element) return h;
        return -1;
    }

    int[] board = new int[COUNT];
    int round = 1;
    // 转珠跟手：珠子的固定格位（落点换算用，不受位移动画影响）与当前显示的来源格
    Vector2[] orbBasePos = null;
    int[] orbDragSrc = null;

    // 供自动化验证拖拽链路（EventSystem 命中 -> CellAt -> 消除结算）
    public int DebugRound { get { return round; } }
    public bool IsDragCatcher(Graphic g) { return g != null && g.gameObject == gameObject; }
    public Vector2 DebugCellScreenPos(int cell)
    {
        Vector3 world = orbRects[cell].TransformPoint(Vector3.zero);
        Camera cam = CanvasCamera();
        return RectTransformUtility.WorldToScreenPoint(cam, world);
    }
    int stageIndex = 0, subIndex = 0;   // 第几关 / 第几小关（0-based）
    int enemyHero = 2;                  // 当前敌将索引
    int enemyHP = 3200, enemyMaxHP = 3200, enemyAtk = 260, enemyDef = 0, enemyCd = 3, enemyCdMax = 3;
    int teamHP = 2400, teamMaxHP = 2400;
    int playerLevel = 1, playerXp = 0;
    // 模式：false=30关主线，true=五行副本
    bool dungeonMode = false;
    // 主画面/关卡选择显示时锁住棋盘输入（打开商店时由 shop.IsOpen 单独处理）
    public bool InputBlocked = false;
    int dungeonStage = 0, dungeonSub = 0;
    public bool DungeonMode { get { return dungeonMode; } }
    public int EnemyElement { get { return dungeonMode ? SanguoElements.EnemyElement(dungeonSub) : -1; } }
    int[] skillCharge = new int[5];
    float timeLeft = 0f;
    bool dragging = false, busy = false, timeUp = false, finished = false;
    bool bossAttacking = false;   // Boss 攻击起手姿势状态
    bool dropping = false;        // 跌落动画期间暂停每帧归位
    const float ENEMY_BASE_Y = 358f;
    // 立绘脚底固定高度：放大体型时人物向上长大，唔会向下压到名字同血条。
    const float ENEMY_FOOT_Y = 282f;
    float enemyBaseY = 400f;
    float busySince = 0f;      // busy 看门狗：防止结算协程异常后永久卡死
    int resolveDepth = 0;      // 连锁消除递归深度上限
    readonly List<int> path = new List<int>();
    int downCell = -1;  // 按下那一刻锁定的起点格（OnBeginDrag 的位置已过 drag 阈值、会偏一格）
    int headCell = -1;  // 推土机车头当前所在格：手指按住嗰粒一路推进，撞到嘅珠褪身后

    //  chaining yield helpers
    void Start()
    {
        int prog = PlayerPrefs.GetInt(SanguoStages.SAVE_KEY, 0);
        prog = Mathf.Clamp(prog, 0, SanguoStages.STAGES * SanguoStages.SUBS);
        stageIndex = Mathf.Min(prog / SanguoStages.SUBS, SanguoStages.STAGES - 1);
        subIndex = prog % SanguoStages.SUBS;
        if (stageIndex == SanguoStages.STAGES - 1 && subIndex >= SanguoStages.SUBS - 1) { stageIndex = 0; subIndex = 0; }
        playerLevel = SanguoProgress.Level;
        playerXp = SanguoProgress.Xp;
        teamMaxHP = SanguoProgress.MaxHP(playerLevel);
        teamHP = teamMaxHP;
        LoadStage();
        SetupBoard();
        RefreshAll();
        UpdateHUD();
        RefreshModeButtons();
        if (resultPanel != null) resultPanel.SetActive(false);
        if (comboBanner != null) comboBanner.SetActive(false);
    }

    // 按当前关/小关刷新敌将立绘、名字、数值与关卡提示
    public void LoadStage()
    {
        int rank;
        if (dungeonMode)
        {
            dungeonStage = 0; // 单一副本
            dungeonSub = Mathf.Clamp(dungeonSub, 0, SanguoElements.SUBS - 1);
            enemyHero = SanguoElements.Portrait(dungeonSub);
            SanguoElements.Stats(dungeonSub, out enemyMaxHP, out enemyAtk, out enemyDef, out enemyCdMax);
            enemyHP = enemyMaxHP; enemyCd = enemyCdMax;
            teamHP = teamMaxHP; round = 1;
            rank = SanguoElements.IsBoss(dungeonSub) ? 2 : 1; // 第10局主帅规格，其余副将规格
        }
        else
        {
            stageIndex = Mathf.Clamp(stageIndex, 0, SanguoStages.STAGES - 1);
            subIndex = Mathf.Clamp(subIndex, 0, SanguoStages.SUBS - 1);
            enemyHero = SanguoStages.HeroOfSub(stageIndex, subIndex);
            SanguoStages.Stats(stageIndex, subIndex, out enemyMaxHP, out enemyAtk, out enemyDef, out enemyCdMax);
            enemyHP = enemyMaxHP; enemyCd = enemyCdMax;
            teamHP = teamMaxHP; round = 1;
            rank = SanguoStages.RankOf(subIndex);
        }
        if (enemyPortrait != null && enemyHero < enemySprites.Length && enemySprites[enemyHero] != null)
            enemyPortrait.sprite = enemySprites[enemyHero];
        if (enemyFlash != null && enemyHero < enemySprites.Length && enemySprites[enemyHero] != null)
            enemyFlash.sprite = enemySprites[enemyHero];

        // 敌将属性色：用温和色轻轻染（45%），保留立绘本身嘅轮廓同甲胄细节。
        // 之前用高饱和宝蓝染 60%，暗部通道被压到近零，成个公仔蓝到睇唔到轮廓——已修正。
        int elem = dungeonMode ? EnemyElement : SanguoStages.ElementOf(enemyHero);
        int ei = Mathf.Clamp(elem, 0, 4);
        Color ec = SanguoElements.COLORS[ei];       // 鲜明版：只用于文字/标注
        Color soft = SanguoElements.SOFT_COLORS[ei]; // 温和版：用于公仔同底色
        if (enemyPortrait != null) enemyPortrait.color = Color.Lerp(Color.white, soft, 0.45f);
        if (enemyPlate != null)
        {
            // 背景：浅灰底 + 少量温和属性色，明朗而唔抢公仔
            Color plate = Color.Lerp(new Color(0.50f, 0.47f, 0.52f, 1f), soft, 0.26f);
            enemyPlate.color = new Color(plate.r, plate.g, plate.b, 0.94f);
        }
        if (enemyBright != null)
        {
            // 明亮内层：浅色 + 极少温和属性色，整体光净
            Color bright = Color.Lerp(new Color(0.56f, 0.54f, 0.58f, 1f), soft, 0.20f);
            enemyBright.color = new Color(bright.r, bright.g, bright.b, 0.88f);
        }
        if (enemyNameText != null)
        {
            enemyNameText.text = dungeonMode ? SanguoElements.EnemyName(dungeonSub) : SanguoStages.NAMES[enemyHero];
            // 明亮底用深色字先清楚
            enemyNameText.color = Color.Lerp(new Color(0.24f, 0.14f, 0.10f), ec, 0.42f);
        }
        if (stageNameText != null) stageNameText.color = new Color(0.20f, 0.12f, 0.09f);
        if (enemyAtkText != null) enemyAtkText.color = new Color(0.20f, 0.12f, 0.09f);
        if (enemyCountText != null) enemyCountText.color = new Color(0.34f, 0.09f, 0.07f);
        // 立绘按身份缩放：再放大一档，公仔更醒目；脚底对齐 ENEMY_FOOT_Y，向上长大唔压到名字/血条。
        var esp = (enemyHero < enemySprites.Length) ? enemySprites[enemyHero] : null;
        if (esp != null)
        {
            float h = rank == 0 ? 250f : (rank == 1 ? 258f : 262f);
            float w = h * esp.rect.width / Mathf.Max(1f, esp.rect.height);
            enemyBaseY = ENEMY_FOOT_Y + h * 0.5f;
            if (enemyPortrait != null) { enemyPortrait.sprite = esp; enemyPortrait.rectTransform.sizeDelta = new Vector2(w, h); enemyPortrait.rectTransform.anchoredPosition = new Vector2(0f, enemyBaseY); }
            if (enemyFlash != null) { enemyFlash.sprite = esp; enemyFlash.rectTransform.sizeDelta = new Vector2(w * 1.02f, h * 1.02f); enemyFlash.rectTransform.anchoredPosition = new Vector2(0f, enemyBaseY); }
            if (enemyShadow != null)
            {
                enemyShadow.sprite = esp;
                enemyShadow.rectTransform.sizeDelta = new Vector2(w * 1.06f, h * 1.06f);
                enemyShadow.color = Color.Lerp(Color.white, soft, 0.45f) * 0.28f; // 温和属性色的深色剪影
                var cp = enemyShadow.color; cp.a = 0.5f; enemyShadow.color = cp;
            }
        }
        // BOSS 攻击起手姿势：立绘略放大、向右倾前冲、背后红色气场；普通敌将回复正立。
        bossAttacking = (rank == 2);
        if (enemyPortrait != null)
        {
            enemyPortrait.rectTransform.localEulerAngles = bossAttacking ? new Vector3(0f, 0f, -8f) : Vector3.zero;
            enemyPortrait.rectTransform.localScale = bossAttacking ? new Vector3(1.10f, 1.10f, 1f) : Vector3.one;
        }
        if (enemyFlash != null)
        {
            enemyFlash.rectTransform.localEulerAngles = bossAttacking ? new Vector3(0f, 0f, -8f) : Vector3.zero;
            enemyFlash.rectTransform.localScale = bossAttacking ? new Vector3(1.10f, 1.10f, 1f) : Vector3.one;
        }
        if (enemyShadow != null)
        {
            enemyShadow.rectTransform.localEulerAngles = bossAttacking ? new Vector3(0f, 0f, -8f) : Vector3.zero;
            enemyShadow.rectTransform.localScale = bossAttacking ? new Vector3(1.10f, 1.10f, 1f) : Vector3.one;
        }
        if (enemyAura != null)
        {
            enemyAura.gameObject.SetActive(bossAttacking);
            if (bossAttacking) enemyAura.color = new Color(1f, 0.28f, 0.18f, 0.75f);
        }
        if (stageInfoText != null) stageInfoText.text = dungeonMode
            ? "五行副本 · " + SanguoElements.ELEMENTS[EnemyElement] + "行 · 第 " + (dungeonSub + 1) + "/" + SanguoElements.SUBS + " 局"
                + " · 今余 " + SanguoElements.LeftToday + "/" + SanguoElements.DAILY_LIMIT
            : "第 " + (stageIndex + 1) + " / " + SanguoStages.STAGES + " 关 · 第 " + (subIndex + 1) + " / " + SanguoStages.SUBS + " 局";
        if (enemyCountText != null) enemyCountText.text = enemyCd + " 回合后攻击";
        // 左右旁述：左=边个属性克佢、右=佢本身克边色珠（主线同副本都显示）
        UpdateEnemyCounter(ei);
        if (bossBadge != null)
        {
            bossBadge.SetActive(true);
            var bi = bossBadge.GetComponent<Image>();
            if (bi != null)
                bi.color = dungeonMode ? SanguoElements.COLORS[EnemyElement]
                        : (rank == 2 ? new Color(0.78f, 0.18f, 0.20f, 0.96f)
                        : (rank == 1 ? new Color(0.60f, 0.34f, 0.16f, 0.94f) : new Color(0.30f, 0.28f, 0.32f, 0.92f)));
        }
        if (bossBadgeText != null) bossBadgeText.text = dungeonMode
            ? (SanguoElements.IsBoss(dungeonSub) ? "主帅 · " + SanguoElements.EnemyName(dungeonSub)
                : SanguoElements.ELEMENTS[EnemyElement] + "行守将 · 相克可破")
            : SanguoStages.RankName(subIndex) + " · " + SanguoStages.NAMES[enemyHero];
        for (int i = 0; i < 5; i++) skillCharge[i] = 0;
        ClearFx();
    }

    void ClearFx()
    {
        for (int h = 0; h < 5; h++)
        {
            if (h < teamDmgTexts.Length && teamDmgTexts[h] != null) teamDmgTexts[h].gameObject.SetActive(false);
            if (h < teamPortraitRects.Length && teamPortraitRects[h] != null)
            {
                teamPortraitRects[h].localScale = Vector3.one;
                if (h < teamBasePos.Length) teamPortraitRects[h].anchoredPosition = teamBasePos[h];
            }
            if (h < teamPortraits.Length && teamPortraits[h] != null) teamPortraits[h].color = Color.white;
        }
        if (combo3Fx != null) combo3Fx.SetActive(false);
        if (combo5Fx != null) combo5Fx.SetActive(false);
        comboStreak = 0;
        if (comboBanner != null) comboBanner.SetActive(false);
        if (damageText != null) damageText.gameObject.SetActive(false);
        if (winImage != null) winImage.gameObject.SetActive(false);
        if (loseImage != null) loseImage.gameObject.SetActive(false);
    }

    public void SetupBoard()
    {
        // 记录每颗珠子的固定格位，之后拖拽动画只改显示位置，落点换算始终用基准位
        if (orbBasePos == null && orbRects != null)
        {
            orbBasePos = new Vector2[COUNT];
            orbDragSrc = new int[COUNT];
            for (int i = 0; i < COUNT; i++)
            {
                orbBasePos[i] = orbRects[i] != null ? orbRects[i].anchoredPosition : Vector2.zero;
                orbDragSrc[i] = i;
                if (orbRects[i] != null) orbRects[i].anchoredPosition = orbBasePos[i];
            }
        }
        // 洗牌袋：六色尽量均匀（每色约 COUNT/6 个），避免某色扎堆、颜色分布难看
        int[] bag = new int[COUNT];
        for (int i = 0; i < COUNT; i++) bag[i] = i % 6;
        for (int i = bag.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = bag[i]; bag[i] = bag[j]; bag[j] = tmp;
        }
        int bp = 0;
        for (int r = 0; r < ROWS; r++)
            for (int c = 0; c < COLS; c++)
            {
                int i = r * COLS + c, t, guard = 0;
                do
                {
                    t = bag[bp]; bp = (bp + 1) % bag.Length;
                    guard++;
                }
                while (guard < COUNT && CreatesMatch(c, r, t));
                board[i] = t;
            }
        path.Clear();
    }

    bool CreatesMatch(int c, int r, int t)
    {
        if (c >= 2 && board[r*COLS+c-1] == t && board[r*COLS+c-2] == t) return true;
        if (r >= 2 && board[(r-1)*COLS+c] == t && board[(r-2)*COLS+c] == t) return true;
        return false;
    }

    void RefreshAll() { for (int i = 0; i < COUNT; i++) RefreshCell(i); }

    void RefreshCell(int i)
    {
        // 实时推土机模式：board 已经喺 OnDrag 逐格交换好，呢度净系按 board 显示。
        // 位置由 SwapAdjacent 设做「来源格」再由 UpdateOrbPositions 每帧滑回本位。
        int t = board[i];
        if (orbImages[i] != null && orbSprites != null && t < orbSprites.Length && orbSprites[t] != null)
            orbImages[i].sprite = orbSprites[t];
        // 转珠期间完全唔显示金边/高亮/放大：纯粹靠珠子本身嘅颜色分辨穿越。
        if (orbHalos[i] != null) orbHalos[i].gameObject.SetActive(false);
        if (orbRects[i] != null) orbRects[i].localScale = Vector3.one;
    }

    // 实时相邻交换：车头由 a 推入 b，b 粒珠即刻褪去 a（身后）。
    // 显示位置由来源格开始，Update 每帧平滑滑回，形成「撞开并穿过」嘅手感。
    void SwapAdjacent(int a, int b)
    {
        if (a < 0 || a >= COUNT || b < 0 || b >= COUNT || a == b) return;
        int t = board[a]; board[a] = board[b]; board[b] = t;
        if (orbRects[a] != null && orbBasePos != null) orbRects[a].anchoredPosition = orbBasePos[b];
        if (orbRects[b] != null && orbBasePos != null) orbRects[b].anchoredPosition = orbBasePos[a];
    }

    // 每帧把珠子平滑滑回固定格位：拖拽时形成「珠跟手挪位」的丝滑观感
    void UpdateOrbPositions()
    {
        if (orbBasePos == null || orbRects == null) return;
        if (dropping) return; // 跌落动画自己控制位置，避免每帧归位同动画打架
        // 指数逼近：约 200ms 滑到位，帧率无关，呈现「珠跟手挪位」的丝滑观感
        float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        for (int i = 0; i < COUNT; i++)
        {
            if (orbRects[i] == null) continue;
            orbRects[i].anchoredPosition = Vector2.Lerp(orbRects[i].anchoredPosition, orbBasePos[i], k);
        }
    }

    // 软绵绵球体跌落：由棋盘上方落下，带阻尼回弹（overshoot + 轻微挤压回弹）
    IEnumerator DropOrbsIn(int[] fromRow)
    {
        dropping = true;
        // 记录每格起点：被消除的格由上方落下，保留的格由原本所在行滑落
        Vector2[] from = new Vector2[COUNT];
        for (int i = 0; i < COUNT; i++)
        {
            int c = i % COLS;
            if (fromRow[i] < 0) from[i] = orbBasePos[i] + new Vector2(0f, 620f + (-fromRow[i] - 1) * 104f);
            else from[i] = orbBasePos[fromRow[i] * COLS + c];
            if (orbRects[i] != null) orbRects[i].anchoredPosition = from[i];
        }
        // 固定帧数推进（不依赖 Time.unscaledDeltaTime，batchmode/WebGL 都稳定）
        const int frames = 20;
        for (int f = 0; f < frames; f++)
        {
            float p = (f + 1f) / frames;
            // 阻尼回弹：先冲过落点再收回，模拟软球落地
            float e = 1f - Mathf.Exp(-7.5f * p) * Mathf.Cos(p * Mathf.PI * 2.4f);
            e = Mathf.Clamp(e, 0f, 1.14f);
            // 挤压：落地瞬间扁一点、弹起时拉长一点
            float squash = Mathf.Sin(p * Mathf.PI * 2.4f) * (1f - p) * 0.12f;
            for (int i = 0; i < COUNT; i++)
            {
                if (orbRects[i] == null) continue;
                orbRects[i].anchoredPosition = Vector2.Lerp(from[i], orbBasePos[i], e);
                orbRects[i].localScale = new Vector3(1f + squash, 1f - squash, 1f);
            }
            yield return null;
        }
        for (int i = 0; i < COUNT; i++)
        {
            if (orbRects[i] == null) continue;
            orbRects[i].anchoredPosition = orbBasePos[i];
            orbRects[i].localScale = Vector3.one;
        }
        dropping = false;
    }

    // 敌将旁述：左边讲「边个属性可以克制佢」，右边讲「佢本身属性克制边色珠」。
    // 相克链：金克木、木克土、土克水、水克火、火克金。
    // counter = 克制敌将的属性（COUNTER[e]）；beats = 敌将克制的属性（BEATS[e]）。
    void UpdateEnemyCounter(int e)
    {
        if (e < 0 || e > 4) e = 0;
        int counter = SanguoElements.CounterOf(e);
        int beats = SanguoElements.Beats(e);
        if (enemyCounterText != null)
        {
            enemyCounterText.text = "克佢：用" + SanguoElements.ELEMENTS[counter] + "将（" + SanguoElements.COLOR_NAMES[counter] + "）";
            enemyCounterText.color = SanguoElements.SOFT_COLORS[counter];
        }
        if (enemyBeatText != null)
        {
            enemyBeatText.text = "佢克：" + SanguoElements.ELEMENTS[beats] + "色珠（" + SanguoElements.COLOR_NAMES[beats] + "）";
            enemyBeatText.color = SanguoElements.SOFT_COLORS[beats];
        }
    }

    void UpdateHUD()
    {
        if (roundText != null) roundText.text = "回合 " + round;
        if (timerText != null) timerText.text = dragging ? ("限时 " + Mathf.Max(0, timeLeft).ToString("0.0") + "秒") : "限时 " + DRAG_TIME.ToString("0.0") + "秒";
        if (enemyHpFill != null) enemyHpFill.fillAmount = Mathf.Clamp01((float)enemyHP / enemyMaxHP);
        if (enemyHpText != null) enemyHpText.text = enemyHP + " / " + enemyMaxHP;
        if (enemyCountText != null) enemyCountText.text = enemyCd + " 回合后攻击";
        if (enemyAtkText != null) enemyAtkText.text = "攻 " + enemyAtk + "  防 " + enemyDef;
        if (enemyElemText != null)
        {
            if (dungeonMode)
            {
                int e = EnemyElement, counter = SanguoElements.CounterOf(e);
                enemyElemText.gameObject.SetActive(true);
                enemyElemText.text = "属性 " + SanguoElements.ELEMENTS[e]
                    + "  ｜  克佢：" + SanguoElements.ELEMENTS[counter]
                    + "  ｜  可用 " + SanguoElements.ELEMENTS[e] + "/" + SanguoElements.ELEMENTS[counter] + " 将攻击";
                enemyElemText.color = SanguoElements.COLORS[e];
            }
            else enemyElemText.gameObject.SetActive(false);
        }
        if (enemyNameText != null) enemyNameText.text = dungeonMode ? SanguoElements.EnemyName(dungeonSub) : SanguoStages.NAMES[enemyHero];
        if (stageNameText != null) stageNameText.text = dungeonMode ? SanguoElements.StageName(dungeonSub) : SanguoStages.StageName(stageIndex);
        if (stageInfoText != null) stageInfoText.text = dungeonMode
            ? "五行副本 · " + SanguoElements.ELEMENTS[EnemyElement] + "行 · 第 " + (dungeonSub + 1) + "/" + SanguoElements.SUBS + " 局"
                + " · 今余 " + SanguoElements.LeftToday + "/" + SanguoElements.DAILY_LIMIT
            : SanguoStages.BattleName(stageIndex) + " · 第 " + (stageIndex + 1) + "/" + SanguoStages.STAGES +
            " 关 · 第 " + (subIndex + 1) + "/" + SanguoStages.SUBS + " 局";
        if (dungeonCountText != null)
        {
            dungeonCountText.text = "副本 今余 " + SanguoElements.LeftToday + "/" + SanguoElements.DAILY_LIMIT;
            dungeonCountText.color = new Color(1f, 0.94f, 0.72f);
        }
        if (teamHpText != null) teamHpText.text = teamHP + " / " + teamMaxHP;
        if (teamBigHpFill != null) teamBigHpFill.fillAmount = Mathf.Clamp01((float)teamHP / teamMaxHP);
        if (skillText != null) skillText.text = skillCharge[0] >= 100 ? "主将技就绪" : "主将 " + skillCharge[0] + "%";
        if (levelText != null) levelText.text = "Lv." + playerLevel + "   经验 " + playerXp + " / " +
                                               SanguoProgress.XpNeed(playerLevel) + "   气血上限 " + teamMaxHP;
        if (xpBarFill != null) xpBarFill.fillAmount = Mathf.Clamp01((float)playerXp / SanguoProgress.XpNeed(playerLevel));
    }

    void Update()
    {
        // 珠子跟手滑动：每帧平滑归位，拖拽时形成连续「挪位」观感
        UpdateOrbPositions();
        // Boss 轻微悬浮呼吸，配合立体贴图增强层次（batchmode 下 Time 不推进，不影响录像）
        if (enemyPortrait != null && !finished)
        {
            float bob = Mathf.Sin(Time.time * 1.7f) * 3f;
            Vector2 p = new Vector2(0f, enemyBaseY + bob);
            enemyPortrait.rectTransform.anchoredPosition = p;
            if (enemyFlash != null) enemyFlash.rectTransform.anchoredPosition = p;
            if (enemyShadow != null) enemyShadow.rectTransform.anchoredPosition = new Vector2(7f, enemyBaseY - 6f + bob);
            // Boss 攻击起手：前倾角度随呼吸微微摆动，像蓄势待发
            if (bossAttacking)
            {
                float sw = Mathf.Sin(Time.time * 2.4f) * 2.6f;
                float tilt = -8f + sw;
                enemyPortrait.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
                if (enemyFlash != null) enemyFlash.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
                if (enemyShadow != null) enemyShadow.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
                if (enemyAura != null)
                {
                    float a = 0.58f + 0.22f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3f));
                    enemyAura.color = new Color(1f, 0.28f, 0.18f, a);
                }
            }
        }
        // 看门狗：结算协程若因任何异常卡死，超过 6 秒强制解锁，避免「转一次就再也动不了」
        if (busy && Time.unscaledTime - busySince > 3f)
        {
            Debug.LogWarning("SANGUO busy watchdog fired, force unlock");
            busy = false; resolveDepth = 0;
            path.Clear(); RefreshAll(); UpdateHUD();
        }
        if (!dragging || busy || timeUp || finished) return;
        timeLeft -= Time.deltaTime;
        if (timerText != null) timerText.text = "限时 " + Mathf.Max(0, timeLeft).ToString("0.0") + "秒";
        if (timeLeft <= 0f) { timeUp = true; EndDragInternal(); }
    }

    int CellAt(Vector2 screenPos)
    {
        Vector2 local;
        // Canvas 为 ScreenSpaceCamera 模式，必须传入 UI 相机做屏幕→本地坐标换算；
        // 传 null 只适用于 Overlay 模式，否则落点永远算错，拖拽失效。
        Camera uiCam = CanvasCamera();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPos, uiCam, out local)) return -1;
        int best = -1; float bestD = 64f * 64f;
        for (int i = 0; i < COUNT; i++)
        {
            // 用固定格位而非显示位置：珠子滑行途中落点仍稳定
            Vector2 p = orbBasePos != null ? orbBasePos[i] : orbRects[i].anchoredPosition;
            float d = (p - local).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    Camera CanvasCamera()
    {
        Canvas c = boardRect != null ? boardRect.GetComponentInParent<Canvas>() : null;
        if (c != null && c.renderMode == RenderMode.ScreenSpaceCamera) return c.worldCamera;
        if (c != null && c.renderMode == RenderMode.WorldSpace) return c.worldCamera;
        return null; // Overlay 模式用 null
    }

    // 按下瞬间就锁定起点格。IBeginDrag 要等手指移过阈值先触发，
    // 到时 e.position 已经偏咗一格/几格，用佢做起点会令按住嗰粒珠推唔郁。
    public void OnPointerDown(PointerEventData e)
    {
        if (InputBlocked) return;
        if (shop != null && shop.IsOpen) return;
        if (busy || finished || (resultPanel != null && resultPanel.activeSelf)) return;
        downCell = CellAt(e.position);
        headCell = downCell;   // 车头由按住嗰粒开始
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (InputBlocked) return;
        if (shop != null && shop.IsOpen) return;
        if (busy || finished || (resultPanel != null && resultPanel.activeSelf)) return;
        // 优先用按下锁定嘅格；若 OnPointerDown 未触发（例如脚本直调）先 fallback 到当前格
        int cell = downCell >= 0 ? downCell : CellAt(e.position);
        if (cell < 0) return;
        dragging = true; timeUp = false; timeLeft = DRAG_TIME;
        headCell = cell;
        path.Clear(); path.Add(cell);
        RefreshAll(); UpdateHUD();
    }

    // 跨格补齐：手指一帧跨过几格时，沿「逐格相邻」的最短路径补齐中间格。
    // 唔再强制整行循环——中间格点样走完全按手指轨迹，任意方向都推到，
    // 三粒黐埋嘅珠亦可以逐粒拆开（因为路径只走过的格先会移位）。
    List<int> StepFill(int last, int cell)
    {
        int lr = last / COLS, lc = last % COLS;
        int cr = cell / COLS, cc = cell % COLS;
        int dr = cr - lr, dc = cc - lc;
        var res = new List<int>();
        // 直线（同行/同列/45°）：每一轴嘅步进独立计，差为 0 嗰轴就唔郁。
        // 之前 dr==0 时用 dr>0?1:-1 会得出 -1，令水平拖产生越界格号，
        // 粒珠就「左右郁但推唔到最尾」—— 呢度修正。
        if (dr == 0 || dc == 0 || Mathf.Abs(dr) == Mathf.Abs(dc))
        {
            int sr = dr > 0 ? 1 : (dr < 0 ? -1 : 0);
            int sc = dc > 0 ? 1 : (dc < 0 ? -1 : 0);
            int r = lr, c = lc, guard = 0;
            while ((r != cr || c != cc) && guard++ < 24)
            {
                r += sr; c += sc;
                res.Add(r * COLS + c);
            }
            return res;
        }
        // 其他（例如先横后直嘅折线）：逐格贴近目标，优先走差值大的轴
        int curR = lr, curC = lc, guard2 = 0;
        while ((curR != cr || curC != cc) && guard2++ < 16)
        {
            if (Mathf.Abs(cr - curR) >= Mathf.Abs(cc - curC) && curR != cr) curR += (cr > curR ? 1 : -1);
            else if (curC != cc) curC += (cc > curC ? 1 : -1);
            else curR += (cr > curR ? 1 : -1);
            res.Add(curR * COLS + curC);
        }
        return res;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || busy || timeUp || headCell < 0) return;
        int cell = CellAt(e.position);
        if (cell < 0 || cell == headCell) return;

        // 推土机模式：车头由 headCell 一路逐格推到 cell，每格实时交换。
        // 撞到边粒珠就即刻褪去车头身后，不论方向、折返、重复经过都照推，无限循环。
        // 唔再有「路径截断」「唔可重复经过」嘅限制——手指去边，车头就去边。
        var steps = StepFill(headCell, cell);
        if (steps == null || steps.Count == 0) return;
        foreach (int c in steps)
        {
            if (c == headCell) continue;
            SwapAdjacent(headCell, c);   // 实时交换：车头推入，被撞珠褪后
            headCell = c;                // 车头跟进到新格
            path.Add(c);
        }
        RefreshAll();
    }

    public void OnEndDrag(PointerEventData e) { EndDragInternal(); }

    public void OnPointerClick(PointerEventData e)
    {
        if (shop != null && shop.IsOpen) return;
        if (dropFxPanel != null && dropFxPanel.activeSelf) { dropFxPanel.SetActive(false); return; }
        if (finished && resultPanel != null && resultPanel.activeSelf) Continue();
    }

    void EndDragInternal()
    {
        if (!dragging) return;
        dragging = false;
        downCell = -1;
        headCell = -1;
        Debug.Log("SANGUO DragEnd path=" + path.Count + " busy=" + busy);
        if (path.Count >= 2) StartCoroutine(ResolveMove());
        else { path.Clear(); RefreshAll(); UpdateHUD(); }
    }

    IEnumerator ResolveMove()
    {
        busySince = Time.unscaledTime;
        resolveDepth = 0;
        try
        {
            yield return ResolveMoveCore();
        }
        finally
        {
            // 无论结算中途发生什么，都必须解锁，否则「转一次就再也动不了」
            Debug.Log("SANGUO ResolveMove finally unlock round=" + round);
            busy = false;
            resolveDepth = 0;
        }
    }

    IEnumerator ResolveMoveCore()
    {
        busy = true;
        busySince = Time.unscaledTime;
        round++;
        comboStreak = 0;
        if (combo3Fx != null) combo3Fx.SetActive(false);
        if (combo5Fx != null) combo5Fx.SetActive(false);
        // 实时推土机模式：board 已喺 OnDrag 逐格交换好，唔好再循环移位（会重复移、同折返路径冲突）。
        path.Clear();
        headCell = -1;
        RefreshAll(); UpdateHUD();
        yield return new WaitForSecondsRealtime(0.10f);

        yield return ResolveMatches();

        if (enemyHP <= 0) { Win(); yield break; }
        // 敌人回合
        enemyCd--;
        if (enemyCd <= 0)
        {
            yield return EnemyAttack();
            enemyCd = enemyCdMax;
            if (teamHP <= 0) { Lose(); yield break; }
        }
        UpdateHUD();
    }

    struct Match { public HashSet<int> cells; public int type; }

    List<Match> FindMatches()
    {
        var list = new List<Match>();
        for (int r = 0; r < ROWS; r++)
        {
            int c = 0;
            while (c < COLS)
            {
                int t = board[r*COLS+c], e = c+1;
                while (e < COLS && board[r*COLS+e] == t) e++;
                if (e-c >= 3)
                {
                    var set = new HashSet<int>();
                    for (int k=c; k<e; k++) set.Add(r*COLS+k);
                    list.Add(new Match { cells=set, type=t });
                }
                c = e;
            }
        }
        for (int c = 0; c < COLS; c++)
        {
            int r = 0;
            while (r < ROWS)
            {
                int t = board[r*COLS+c], e = r+1;
                while (e < ROWS && board[e*COLS+c] == t) e++;
                if (e-r >= 3)
                {
                    var set = new HashSet<int>();
                    for (int k=r; k<e; k++) set.Add(k*COLS+c);
                    list.Add(new Match { cells=set, type=t });
                }
                r = e;
            }
        }
        return list;
    }

    int[] countByType = new int[6];

    IEnumerator ResolveMatches()
    {
        // 迭代式连锁消除（不用 yield return 递归，避免 WebGL/IL2CPP 下嵌套协程卡死）。
        // 新流程：每层 combo 先累积伤害并显示喺对应武将身上、珠由上方弹性跌落；
        //         直到再无消除，先一次过发动总攻击扣敌血。
        int[] pendingDmg = new int[5];   // 每层累积、等最后先打出去
        int pendingHeal = 0;
        int totalRaw = 0;
        int lastCombo = 0;
        System.Array.Clear(countByType, 0, 6);

        while (true)
        {
            resolveDepth++;
            if (resolveDepth > 40)
            {
                resolveDepth = 0;
                yield break;
            }
            var matches = FindMatches();
            if (matches.Count == 0)
            {
                if (comboBanner != null) comboBanner.SetActive(false);
                break;
            }

            int combo = matches.Count;
            comboStreak++;
            lastCombo = combo;
            if (comboStreak == 3 || (comboStreak > 5 && (comboStreak - 3) % 5 == 0)) StartCoroutine(PlayComboFx(3));
            if (comboStreak == 5 || (comboStreak > 5 && comboStreak % 5 == 0)) StartCoroutine(PlayComboFx(5));

            var cleared = new HashSet<int>();
            System.Array.Clear(countByType, 0, 6);
            string eff = "";
            foreach (var m in matches)
            {
                foreach (int i in m.cells) cleared.Add(i);
                countByType[m.type] += m.cells.Count;
            }

            // combo 倍率：越跌越多层，攻击力逐层倍增
            float mult = 1f + 0.30f * (comboStreak - 1);

            // 回血：水/木/暗/心
            int heal = 0;
            heal += countByType[1] * 16;
            heal += countByType[2] * 8;
            heal += countByType[4] * 10;
            heal += countByType[5] * 28;

            // 消除嘅颜色 → 对应属性武将，呢层嘅伤害先显示喺武将身上（蓄力）
            for (int h = 0; h < 5; h++)
            {
                int t = teamElement[h];
                int layer = Mathf.RoundToInt(countByType[t] * ATK_PER[t] * SanguoCards.HeroMul(t));
                if (dungeonMode && !SanguoElements.CanAttack(SanguoElements.HERO_ELEMENT[h], EnemyElement))
                    layer = 0;
                layer = Mathf.RoundToInt(layer * mult);
                pendingDmg[h] += layer;
                totalRaw += layer;
                skillCharge[h] = Mathf.Min(100, skillCharge[h] + countByType[t] * 3 + combo * 3);
                // 伤害数字即时显示喺对应武将身上
                if (layer > 0) ShowHeroCharge(h, pendingDmg[h]);
            }
            // 五粒同色支援
            for (int t = 0; t < 6; t++)
            {
                if (countByType[t] >= 5)
                {
                    eff += TYPE_NAME[t] + "! ";
                    int h = HeroOf(t);
                    bool canHit = !dungeonMode || (h >= 0 && SanguoElements.CanAttack(SanguoElements.HERO_ELEMENT[h], EnemyElement));
                    int bonus = Mathf.RoundToInt(180 * mult);
                    if (h >= 0 && canHit)
                    {
                        pendingDmg[h] += bonus;
                        totalRaw += bonus;
                        ShowHeroCharge(h, pendingDmg[h]);
                        skillCharge[h] = Mathf.Min(100, skillCharge[h] + 30);
                    }
                    else heal += 120;
                }
            }
            // 队长技（充能满）
            if (skillCharge[0] >= 100 && countByType[teamElement[0]] > 0)
            {
                for (int h = 0; h < 5; h++) pendingDmg[h] = Mathf.RoundToInt(pendingDmg[h] * 1.5f);
                totalRaw = Mathf.RoundToInt(totalRaw * 1.5f);
                skillCharge[0] = 0;
                eff += "主将技！ ";
            }
            heal = Mathf.RoundToInt(heal * mult);
            pendingHeal += heal;

            if (comboText != null) comboText.text = "连击 x" + comboStreak;
            if (comboBanner != null) comboBanner.SetActive(true);
            if (effectText != null) { effectText.text = eff; effectText.gameObject.SetActive(true); }
            if (damageText != null)
            {
                damageText.text = "蓄力  -" + totalRaw + (heal > 0 ? "   回血 +" + heal : "");
                damageText.gameObject.SetActive(true);
            }
            UpdateHUD();

            // 消失特效
            foreach (int i in cleared)
            {
                SpawnSpark(orbRects[i].anchoredPosition, orbColors[board[i]]);
                orbRects[i].localScale = Vector3.one * 1.2f;
            }
            yield return new WaitForSecondsRealtime(0.12f);
            foreach (int i in cleared) orbRects[i].localScale = Vector3.one * 0.22f;

            // 重排棋盘：记录每格来自哪一行；负数表示新珠由上方跌落
            int[] fromRow = new int[COUNT];
            for (int i = 0; i < COUNT; i++) fromRow[i] = i / COLS;
            for (int c = 0; c < COLS; c++)
            {
                int write = ROWS - 1;
                for (int r = ROWS - 1; r >= 0; r--)
                {
                    int i = r * COLS + c;
                    if (!cleared.Contains(i)) { board[write * COLS + c] = board[i]; fromRow[write * COLS + c] = r; write--; }
                }
                int n = 0;
                while (write >= 0) { board[write * COLS + c] = Random.Range(0, 6); fromRow[write * COLS + c] = -(++n); write--; }
            }
            RefreshAll();
            // 软球弹性跌落：由上方落嚟，少少回弹
            yield return DropOrbsIn(fromRow);
            // 再一次成功消除继续跌落（while 自然进入下一轮）
        }

        // 完全消除完毕 → 一次过发动总攻击
        int dealt = 0;
        if (totalRaw > 0)
        {
            dealt = Mathf.Max(1, totalRaw - enemyDef);
            enemyHP = Mathf.Max(0, enemyHP - dealt);
            teamHP = Mathf.Min(teamMaxHP, teamHP + pendingHeal);
            if (enemyFlash != null) StartCoroutine(FlashEnemy());
            for (int h = 0; h < 5; h++)
                if (pendingDmg[h] > 0) StartCoroutine(TeamAttack(h, pendingDmg[h]));
            if (damageText != null)
            {
                string ward = enemyDef > 0 ? "  (敌防 -" + enemyDef + ")" : "";
                damageText.text = "-" + dealt + ward + (pendingHeal > 0 ? "   回血 +" + pendingHeal : "");
                damageText.gameObject.SetActive(true);
            }
        }
        else if (pendingHeal > 0)
        {
            teamHP = Mathf.Min(teamMaxHP, teamHP + pendingHeal);
            if (damageText != null) { damageText.text = "回血 +" + pendingHeal; damageText.gameObject.SetActive(true); }
        }
        UpdateHUD();
        yield return new WaitForSecondsRealtime(0.34f);
        if (comboBanner != null) comboBanner.SetActive(false);
        if (damageText != null) damageText.gameObject.SetActive(false);
        for (int h = 0; h < 5; h++)
            if (h < teamDmgTexts.Length && teamDmgTexts[h] != null) teamDmgTexts[h].gameObject.SetActive(false);
    }

    // 每层 combo：把累积伤害即时显示喺对应属性武将身上（唔出招，只蓄力显示）
    void ShowHeroCharge(int h, int dmg)
    {
        if (h < 0 || h >= 5) return;
        var tx = h < teamDmgTexts.Length ? teamDmgTexts[h] : null;
        var rt = h < teamPortraitRects.Length ? teamPortraitRects[h] : null;
        if (tx != null)
        {
            tx.text = "-" + dmg;
            tx.gameObject.SetActive(true);
            Color c = tx.color; c.a = 1f; tx.color = c;
            tx.rectTransform.localScale = Vector3.one * 1f;
        }
        if (rt != null) rt.localScale = Vector3.one * 1.08f; // 微微涨大表示蓄力
    }

    // 对应颜色武将出招：头像前冲放大 + 闪白 + 飘伤害
    IEnumerator TeamAttack(int h, int dmg)
    {
        if (h < 0 || h >= 5) yield break;
        var rt = h < teamPortraitRects.Length ? teamPortraitRects[h] : null;
        var im = h < teamPortraits.Length ? teamPortraits[h] : null;
        var tx = h < teamDmgTexts.Length ? teamDmgTexts[h] : null;
        Vector2 basePos = h < teamBasePos.Length ? teamBasePos[h] : new Vector2((h-2f)*132f, -432f);
        Color baseCol = im != null ? im.color : Color.white;
        if (tx != null)
        {
            tx.text = "-" + dmg;
            tx.gameObject.SetActive(true);
            Color c = tx.color; c.a = 1f; tx.color = c;
        }
        for (int f = 0; f < 14; f++)
        {
            float t = (f + 1f) / 15f;
            float jump = Mathf.Sin(t * Mathf.PI);
            float shake = Mathf.Sin(f * 3.4f) * 4f * (1f - t);
            float squash = Mathf.Sin(f * 4.1f) * 0.05f * (1f - t);
            if (rt != null)
            {
                rt.anchoredPosition = basePos + new Vector2(shake, 32f * jump);
                rt.localScale = new Vector3(1f + 0.30f * jump - squash, 1f + 0.30f * jump + squash, 1f);
            }
            if (im != null) im.color = Color.Lerp(baseCol, Color.white, jump * 0.9f);
            if (tx != null)
            {
                tx.rectTransform.anchoredPosition = new Vector2(basePos.x + shake * 0.5f, -406f + 31f * t);
                Color c = tx.color; c.a = 1f - t * 0.92f; tx.color = c;
            }
            yield return null;
        }
        if (rt != null) { rt.anchoredPosition = basePos; rt.localScale = Vector3.one; }
        if (im != null) im.color = baseCol;
        if (tx != null) tx.gameObject.SetActive(false);
    }

    // 截图用：静态摆出武将出招状态（batchmode 唔推进 coroutine）
    public void DebugTeamAttack(int h, int dmg)
    {
        if (h < 0 || h >= 5) return;
        if (h < teamPortraitRects.Length && teamPortraitRects[h] != null) teamPortraitRects[h].localScale = Vector3.one * 1.28f;
        if (h < teamDmgTexts.Length && teamDmgTexts[h] != null)
        {
            teamDmgTexts[h].text = "-" + dmg;
            teamDmgTexts[h].gameObject.SetActive(true);
        }
    }

    // 连锁第 3 / 5 层特效：弹出大字 + 光环扩散 + 放射线
    IEnumerator PlayComboFx(int level)
    {
        GameObject fx = level == 5 ? combo5Fx : combo3Fx;
        if (fx == null) yield break;
        fx.SetActive(true);
        fx.transform.localScale = Vector3.one * 0.55f;
        var imgs = fx.GetComponentsInChildren<Image>(true);
        float flashA = level == 5 ? 0.60f : 0.20f;
        int frames = level == 5 ? 22 : 16;
        for (int f = 0; f < frames; f++)
        {
            float t = (f + 1f) / frames;
            float pop = t < 0.3f ? Mathf.Lerp(0.55f, 1.16f, t / 0.3f)
                                 : Mathf.Lerp(1.16f, 1f, (t - 0.3f) / 0.7f);
            fx.transform.localScale = Vector3.one * pop;
            foreach (var im in imgs)
            {
                if (im == null) continue;
                Color c = im.color;
                string nm = im.gameObject.name;
                if (nm.StartsWith("Ring"))
                {
                    im.rectTransform.localScale = Vector3.one * (0.5f + 2.2f * t);
                    c.a = 1f - t;
                }
                else if (nm == "Flash") c.a = flashA * (1f - t) * (1f - t);
                else if (nm.StartsWith("Ray"))
                {
                    im.rectTransform.localScale = new Vector3(1f, 1f + 1.2f * t, 1f);
                    c.a = 0.6f * (1f - t);
                }
                else if (nm == "Word" || nm == "Sub") c.a = t > 0.8f ? (1f - t) / 0.2f : 1f;
                else if (nm == "Glow") c.a = (level == 5 ? 0.34f : 0.28f) * (1f - t);
                im.color = c;
            }
            yield return null;
        }
        fx.SetActive(false);
    }

    // 截图用：静态摆出连击特效
    public void DebugComboFx(int level)
    {
        GameObject fx = level == 5 ? combo5Fx : combo3Fx;
        if (fx == null) return;
        if (level == 5 && combo3Fx != null) combo3Fx.SetActive(false);
        if (level == 3 && combo5Fx != null) combo5Fx.SetActive(false);
        fx.SetActive(true);
        fx.transform.localScale = Vector3.one;
        foreach (var im in fx.GetComponentsInChildren<Image>(true))
        {
            if (im == null) continue;
            Color c = im.color;
            string nm = im.gameObject.name;
            if (nm.StartsWith("Ring")) { c.a = 0.85f; im.rectTransform.localScale = Vector3.one * 1.7f; }
            else if (nm == "Flash") c.a = level == 5 ? 0.18f : 0.06f;
            else if (nm.StartsWith("Ray")) { c.a = 0.55f; im.rectTransform.localScale = new Vector3(1f, 1.6f, 1f); }
            else if (nm == "Glow") c.a = 0.30f;
            else c.a = 1f;
            im.color = c;
        }
    }

    IEnumerator FlashEnemy()
    {
        if (enemyFlash == null) yield break;
        enemyFlash.color = new Color(1,1,1,0.7f);
        for (float t=0; t<1f; t += Time.deltaTime*3.2f)
        {
            Color c = enemyFlash.color; c.a = 0.7f*(1f-t); enemyFlash.color = c;
            yield return null;
        }
        enemyFlash.color = new Color(1,1,1,0);
    }

    IEnumerator EnemyAttack()
    {
        if (damageText != null) { damageText.text = "敌军攻击  -" + enemyAtk; damageText.gameObject.SetActive(true); }
        if (enemyFlash != null) enemyFlash.color = new Color(1,0.3f,0.2f,0.8f);
        yield return new WaitForSecondsRealtime(0.32f);
        teamHP = Mathf.Max(0, teamHP - enemyAtk);
        if (enemyFlash != null) enemyFlash.color = new Color(1,1,1,0);
        UpdateHUD();
        yield return new WaitForSecondsRealtime(0.18f);
    }

    void SpawnSpark(Vector2 pos, Color c)
    {
        if (glowSprite == null || boardRect == null) return;
        var go = new GameObject("Spark");
        go.transform.SetParent(boardRect, false);
        var r = go.AddComponent<RectTransform>();
        r.anchoredPosition = pos; r.sizeDelta = new Vector2(96, 96);
        var img = go.AddComponent<Image>();
        img.sprite = glowSprite; img.color = c; img.raycastTarget = false;
        StartCoroutine(FadeSpark(img));
    }

    IEnumerator FadeSpark(Image img)
    {
        var r = img.rectTransform;
        for (float t=0f; t<1f; t += Time.deltaTime*2.6f)
        {
            Color c = img.color; c.a = 1f-t; img.color = c;
            r.localScale = Vector3.one * (1f + t*1.5f);
            yield return null;
        }
        Destroy(img.gameObject);
    }

    void Win()
    {
        finished = true;
        if (combo3Fx != null) combo3Fx.SetActive(false);
        if (combo5Fx != null) combo5Fx.SetActive(false);
        if (comboBanner != null) comboBanner.SetActive(false);

        int soulGain, xpGain, drop = -1;
        bool last;
        string title, who, headline, next;

        if (dungeonMode)
        {
            // 五行副本：10 局，主打金钱；仅第 10 局 Boss 有机会掉卡
            int dp = dungeonSub + 1;
            if (dp > SanguoElements.Progress) SanguoElements.Progress = dp;
            bool boss = SanguoElements.IsBoss(dungeonSub);
            soulGain = SanguoElements.Money(dungeonSub);
            SanguoCards.AddSouls(soulGain);
            drop = boss ? SanguoCards.BossDrop(dungeonSub) : -1;
            if (drop >= 0) ShowDropCard(drop);

            xpGain = 60 + dungeonSub * 12;
            if (boss) xpGain += SanguoElements.ClearReward(dungeonSub);
            last = boss;
            title = last ? "五行归元" : SanguoElements.StageName(dungeonSub);
            who = SanguoElements.EnemyName(dungeonSub);
            headline = last ? "五行大将已破" : SanguoElements.ELEMENTS[EnemyElement] + "行守将已破";
            next = last ? "副本通关 · 金木水火土尽服，明日再战"
                        : "下一局：第 " + (dungeonSub + 2) + "/10 局 · " + SanguoElements.ELEMENTS[(dungeonSub + 1) % 5] + "行";
            ShowResult(title, who, headline, next, xpGain, soulGain, drop, last);
            return;
        }

        // 主线：写入进度
        int progress = stageIndex * SanguoStages.SUBS + subIndex + 1;
        int old = PlayerPrefs.GetInt(SanguoStages.SAVE_KEY, 0);
        if (progress > old) { PlayerPrefs.SetInt(SanguoStages.SAVE_KEY, progress); PlayerPrefs.Save(); }

        soulGain = SanguoCards.WinSouls(stageIndex, subIndex);
        drop = SanguoStages.IsBoss(subIndex) ? SanguoCards.BossDrop(stageIndex) : -1;
        if (drop >= 0) ShowDropCard(drop);

        xpGain = SanguoProgress.XpForSub(stageIndex, subIndex);
        if (subIndex >= SanguoStages.SUBS - 1) xpGain += SanguoProgress.XpClearStage(stageIndex);
        last = (stageIndex >= SanguoStages.STAGES - 1 && subIndex >= SanguoStages.SUBS - 1);
        title = last ? "天下归心" : SanguoStages.StageName(stageIndex);
        who = SanguoStages.NAMES[enemyHero];
        headline = SanguoStages.IsBoss(subIndex) ? (who + "主帅已倒") : (who + "败退");
        next = last ? "三十关全破 · 曹操已灭"
                    : (subIndex < SanguoStages.SUBS - 1 ? "下一局：第 " + (subIndex + 2) + " 局"
                    : "下一关：第 " + (stageIndex + 2) + " 关 · " + SanguoStages.StageName(stageIndex + 1));
        ShowResult(title, who, headline, next, xpGain, soulGain, drop, last);
    }

    // 统一结算面板（主线/副本共用）
    void ShowResult(string title, string who, string headline, string next,
                    int xpGain, int soulGain, int drop, bool last)
    {
        int ups = SanguoProgress.Grant(xpGain);
        playerLevel = SanguoProgress.Level; playerXp = SanguoProgress.Xp;
        teamMaxHP = SanguoProgress.MaxHP(playerLevel);
        UpdateHUD();
        if (resultPanel == null) return;
        resultPanel.SetActive(true);
        if (resultTitle != null) resultTitle.text = title;
        if (winImage != null) winImage.gameObject.SetActive(true);
        if (loseImage != null) loseImage.gameObject.SetActive(false);
        string grow = "\n经验 +" + xpGain + (ups > 0
            ? "  ★升级！Lv." + playerLevel + " 血上限 " + teamMaxHP
            : "  (Lv." + playerLevel + " " + playerXp + "/" + SanguoProgress.XpNeed(playerLevel) + ")");
        string loot = "\n将魂 +" + soulGain + (drop >= 0
            ? "   ★掉落武将卡：" + SanguoCards.NAMES[drop]
            : "");
        if (resultDesc != null) resultDesc.text = headline + "\n" + next +
            "\n回合 " + round + "  |  气血 " + teamHP + grow + loot;
    }

    // Boss 掉卡特效：全屏光效＋大卡面，点击收下后回到结算页
    public void ShowDropCard(int id)
    {
        if (dropFxPanel == null || id < 0 || id >= SanguoCards.CARD_COUNT) return;
        if (dropFxArt != null && allCardSprites != null && id < allCardSprites.Length) dropFxArt.sprite = allCardSprites[id];
        if (dropFxName != null) dropFxName.text = SanguoCards.NAMES[id];
        if (dropFxRole != null) dropFxRole.text = SanguoCards.ROLE[id];
        if (dropFxBonus != null) dropFxBonus.text = SanguoCards.BonusText(id) + "  ·  " + SanguoCards.RARITY[id];
        string rarity = SanguoCards.RARITY[id];
        Color col = rarity == "传说" ? new Color(1f,0.82f,0.32f)
                  : (rarity == "史诗" ? new Color(0.94f,0.30f,0.38f)
                  : (rarity == "精良" ? new Color(0.38f,0.66f,1f) : new Color(0.76f,0.78f,0.82f)));
        if (dropFxGlow != null) dropFxGlow.color = new Color(col.r, col.g, col.b, 0.85f);
        if (dropFxName != null) dropFxName.color = col;
        dropFxPanel.SetActive(true);
    }

    // 结算页点击：推进到下一小关 / 下一关
    public void Continue()
    {
        if (dropFxPanel != null) dropFxPanel.SetActive(false);
        if (!finished) return;
        if (dungeonMode)
        {
            // 10 局一轮，打完第10局回到第1局
            dungeonSub = dungeonSub >= SanguoElements.SUBS - 1 ? 0 : dungeonSub + 1;
        }
        else if (stageIndex >= SanguoStages.STAGES - 1 && subIndex >= SanguoStages.SUBS - 1)
        {
            stageIndex = 0; subIndex = 0;   // 全通关后从第一关重温
        }
        else if (subIndex < SanguoStages.SUBS - 1) subIndex++;
        else { stageIndex++; subIndex = 0; }
        if (resultPanel != null) resultPanel.SetActive(false);
        // 关键：推进到下一局必须清空上一局的结束/结算状态，
        // 否则 finished 一直是 true，OnBeginDrag 会挡掉所有拖拽（「第二局死机」）。
        finished = false;
        timeUp = false;
        busy = false;
        dragging = false;
        path.Clear();
        Debug.Log("SANGUO Continue next stage=" + stageIndex + " sub=" + subIndex + " finished=" + finished);
        LoadStage();
        SetupBoard(); RefreshAll(); UpdateHUD();
    }

    void RefreshModeButtons()
    {
        if (dungeonBtn != null) dungeonBtn.SetActive(!dungeonMode);
        if (exitDungeonBtn != null) exitDungeonBtn.SetActive(dungeonMode);
    }

    // 进入/退出五行副本：每天最多 5 次，按日期自动重置
    public void EnterDungeon() { EnterDungeon(SanguoElements.SelectedElement); }

    // element = 玩家自己拣嘅五行属性（0金 1木 2水 3火 4土）
    public void EnterDungeon(int element)
    {
        if (!SanguoElements.CanChallenge)
        {
            if (dungeonCountText != null)
            {
                dungeonCountText.text = "今日挑战已用完 (5/5)";
                dungeonCountText.color = new Color(1f, 0.42f, 0.36f);
            }
            return;
        }
        SanguoElements.UseChallenge();
        SanguoElements.SelectedElement = element;
        dungeonMode = true;
        int p = SanguoElements.Progress;
        dungeonStage = 0;
        dungeonSub = Mathf.Clamp(p % SanguoElements.SUBS, 0, SanguoElements.SUBS - 1);
        if (dungeonSub >= SanguoElements.SUBS - 1) dungeonSub = 0;
        finished = false;
        if (resultPanel != null) resultPanel.SetActive(false);
        RefreshModeButtons();
        LoadStage(); SetupBoard(); RefreshAll(); UpdateHUD();
    }

    public void ExitDungeon()
    {
        dungeonMode = false;
        RefreshModeButtons();
        finished = false;
        if (resultPanel != null) resultPanel.SetActive(false);
        stageIndex = Mathf.Min(PlayerPrefs.GetInt(SanguoStages.SAVE_KEY, 0) / SanguoStages.SUBS, SanguoStages.STAGES - 1);
        subIndex = PlayerPrefs.GetInt(SanguoStages.SAVE_KEY, 0) % SanguoStages.SUBS;
        LoadStage(); SetupBoard(); RefreshAll(); UpdateHUD();
    }

    // 调试：直接进副本指定关（测试用）
    public void DebugSetDungeon(int stage, int sub)
    {
        dungeonMode = true;
        dungeonStage = 0;
        dungeonSub = Mathf.Clamp(sub, 0, SanguoElements.SUBS - 1);
        finished = false;
        RefreshModeButtons();
        LoadStage(); SetupBoard(); RefreshAll(); UpdateHUD();
    }

    void Lose()
    {
        finished = true;
        if (comboBanner != null) comboBanner.SetActive(false);
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
            if (resultTitle != null) resultTitle.text = "重整旗鼓";
            if (winImage != null) winImage.gameObject.SetActive(false);
            if (loseImage != null) loseImage.gameObject.SetActive(true);
            if (resultDesc != null) resultDesc.text = "整顿队伍再战\n回合 " + round + "  |  敌军气血 " + enemyHP;
        }
    }

    public void Retry()
    {
        finished = false;
        timeUp = false; busy = false; dragging = false;
        path.Clear();
        LoadStage();
        SetupBoard(); RefreshAll(); UpdateHUD();
    }

    // 调试 / 测试：直接跳到指定关与小关
    public void DebugSetStage(int stage, int sub)
    {
        stageIndex = Mathf.Clamp(stage, 0, SanguoStages.STAGES - 1);
        subIndex = Mathf.Clamp(sub, 0, SanguoStages.SUBS - 1);
        finished = false;
        timeUp = false; busy = false; dragging = false;
        path.Clear();
        LoadStage();
        SetupBoard(); RefreshAll(); UpdateHUD();
    }
    public int StageIndex { get { return stageIndex; } }
    public int SubIndex { get { return subIndex; } }

    // ---- 截图/调试 ----
    public void DebugSetBoard(int[] arr)
    {
        for (int i=0; i<COUNT && i<arr.Length; i++) board[i] = Mathf.Clamp(arr[i],0,5);
        path.Clear(); RefreshAll();
    }
    public void DebugPath(params int[] cells)
    {
        path.Clear(); foreach (int i in cells) if (i>=0 && i<COUNT) path.Add(i);
        dragging = true; timeLeft = DRAG_TIME;
        RefreshAll(); UpdateHUD();
    }
    public void DebugCombo(int combo, int dmg, int heal, int[] cleared, string eff)
    {
        if (comboText != null) comboText.text = "连击 x" + combo;
        if (comboBanner != null) comboBanner.SetActive(true);
        if (effectText != null) { effectText.text = eff; effectText.gameObject.SetActive(true); }
        if (damageText != null) { damageText.text = "-" + dmg + (heal>0 ? "   回血 " + heal : ""); damageText.gameObject.SetActive(true); }
        if (cleared != null) foreach (int i in cleared)
            if (i>=0 && i<COUNT) { orbRects[i].localScale = Vector3.one*0.3f; SpawnSpark(orbRects[i].anchoredPosition, orbColors[board[i]]); }
        enemyHP = Mathf.Max(0, enemyHP - dmg);
        teamHP = Mathf.Min(teamMaxHP, teamHP + heal);
        UpdateHUD();
    }
    public void DebugWin() { Win(); }

    // 调试：返回某武将单颗珠子的有效伤害（已应用五行相克 gate）；不可攻返回 0
    public int DebugHeroDamage(int h)
    {
        if (h < 0 || h >= 5) return 0;
        int t = teamElement[h];
        if (dungeonMode && !SanguoElements.CanAttack(SanguoElements.HERO_ELEMENT[h], EnemyElement)) return 0;
        return Mathf.RoundToInt(ATK_PER[t] * SanguoCards.HeroMul(t));
    }

    // ---- 自动回放 ----
    static readonly int[][] DIRS8 = {
        new[]{1,0}, new[]{1,1}, new[]{0,1}, new[]{-1,1},
        new[]{-1,0}, new[]{-1,-1}, new[]{0,-1}, new[]{1,-1}
    };
    public int EnemyHP { get { return enemyHP; } }
    public int EnemyMaxHP { get { return enemyMaxHP; } }
    public int TeamHP { get { return teamHP; } }
    public int TeamMaxHP { get { return teamMaxHP; } }
    public int PlayerLevel { get { return playerLevel; } }
    public int PlayerXp { get { return playerXp; } }
    public bool IsComplete { get { return finished && enemyHP <= 0; } }
    public bool IsFinished { get { return finished; } }
    public bool IsBusy { get { return busy; } }

    public List<int> FindReplayMove()
    {
        int[] saved = (int[])board.Clone();
        for (int i = 0; i < COUNT; i++)
        {
            int r = i / COLS, c = i % COLS;
            foreach (var d in DIRS8)
            {
                int nc = c + d[0], nr = r + d[1];
                if (nc < 0 || nc >= COLS || nr < 0 || nr >= ROWS) continue;
                int j = nr * COLS + nc;
                int tmp = board[i]; board[i] = board[j]; board[j] = tmp;
                bool ok = FindMatches().Count > 0;
                tmp = board[i]; board[i] = board[j]; board[j] = tmp;
                if (ok) { System.Array.Copy(saved, board, COUNT); return new List<int> { i, j }; }
            }
        }
        for (int i = 0; i < COUNT; i++)
        {
            int r = i / COLS, c = i % COLS;
            foreach (var d in DIRS8)
            {
                int nc = c + d[0], nr = r + d[1], nc2 = c + 2*d[0], nr2 = r + 2*d[1];
                if (nc < 0 || nc >= COLS || nr < 0 || nr >= ROWS) continue;
                if (nc2 < 0 || nc2 >= COLS || nr2 < 0 || nr2 >= ROWS) continue;
                int j = nr*COLS+nc, k = nr2*COLS+nc2;
                int a = board[i], b = board[j], cc = board[k];
                board[i]=b; board[j]=cc; board[k]=a;
                bool ok = FindMatches().Count > 0;
                board[i]=a; board[j]=b; board[k]=cc;
                if (ok) { System.Array.Copy(saved, board, COUNT); return new List<int> { i, j, k }; }
            }
        }
        System.Array.Copy(saved, board, COUNT);
        return null;
    }

    public IEnumerator ReplayMove(List<int> cells)
    {
        path.Clear();
        foreach (int i in cells) if (i >= 0 && i < COUNT) path.Add(i);
        dragging = true; timeUp = false; timeLeft = DRAG_TIME;
        RefreshAll(); UpdateHUD();
        yield return ResolveMove();
        dragging = false;
        UpdateHUD();
    }
}
