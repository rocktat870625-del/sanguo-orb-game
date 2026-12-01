using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

// 历史科普转珠：竖屏 6x5，八方向拉珠，5 秒限时，任务进度通关（无敌人/无伤害）。
public class HistoryOrbGame : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public const int COLS = 6, ROWS = 5, COUNT = COLS * ROWS;

    [Header("Board")]
    public RectTransform boardRect;
    public Image[] orbImages = new Image[COUNT];
    public RectTransform[] orbRects = new RectTransform[COUNT];
    public Image[] orbHalos = new Image[COUNT];
    public Sprite[] orbSprites = new Sprite[6];
    public Sprite glowSprite;
    public Color[] orbColors = new Color[6];

    [Header("HUD")]
    public Image progressFill;
    public Text progressText;
    public Text roundText;
    public Text timerText;
    public Text comboText;
    public GameObject comboBanner;
    public Text effectText;
    public Text staminaText;
    public Text resourceText;
    public GameObject resultPanel;
    public GameObject archivePanel;
    public Image[] resourceIcons = new Image[5];

    // 六色: 火0 水1 木2 光3 暗4 心5
    public static readonly string[] TYPE_NAME = { "FIRE", "WATER", "WOOD", "LIGHT", "DARK", "HEART" };
    public static readonly string[] RES_NAME = { "INTEL", "MEDICAL", "FOOD", "AMMO", "COMMS" };

    int[] board = new int[COUNT];
    int progress = 0, progressGoal = 360;
    int round = 1;
    int stamina = 5, staminaMax = 5;
    float timeLeft = 0f;
    bool dragging = false, busy = false, timeUp = false;
    readonly List<int> path = new List<int>();
    int startCell = -1;

    void Start()
    {
        LoadProgress();
        SetupBoard();
        RefreshAll();
        UpdateHUD();
        if (resultPanel != null) resultPanel.SetActive(false);
        if (archivePanel != null) archivePanel.SetActive(false);
    }

    void LoadProgress()
    {
        stamina = PlayerPrefs.GetInt("hn_hist_stamina", staminaMax);
        long last = long.Parse(PlayerPrefs.GetString("hn_hist_stamina_time", "0"));
        long now = System.DateTime.UtcNow.Ticks;
        if (last > 0)
        {
            int regen = (int)((now - last) / System.TimeSpan.TicksPerMinute / 10);
            if (regen > 0) { stamina = Mathf.Min(staminaMax, stamina + regen); last = now; }
        }
        PlayerPrefs.SetString("hn_hist_stamina_time", now.ToString());
        PlayerPrefs.SetInt("hn_hist_stamina", stamina);
    }

    public void SetupBoard()
    {
        for (int r = 0; r < ROWS; r++)
            for (int c = 0; c < COLS; c++)
            {
                int i = r * COLS + c, t, guard = 0;
                do { t = Random.Range(0, 6); guard++; }
                while (guard < 32 && CreatesMatch(c, r, t));
                board[i] = t;
            }
        path.Clear(); startCell = -1;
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
        int t = board[i];
        if (orbImages[i] != null && orbSprites != null && t < orbSprites.Length && orbSprites[t] != null)
            orbImages[i].sprite = orbSprites[t];
        bool on = path.Contains(i);
        if (orbHalos[i] != null) orbHalos[i].gameObject.SetActive(on);
        if (orbRects[i] != null) orbRects[i].localScale = on ? Vector3.one * 1.12f : Vector3.one;
    }

    void UpdateHUD()
    {
        if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01((float)progress / progressGoal);
        if (progressText != null) progressText.text = progress + " / " + progressGoal;
        if (roundText != null) roundText.text = "ROUND " + round;
        if (staminaText != null) staminaText.text = "STAMINA " + stamina + "/" + staminaMax;
        if (timerText != null) timerText.text = dragging ? ("TIME " + Mathf.Max(0, timeLeft).ToString("0.0") + "s") : "TIME 5.0s";
        if (resourceText != null)
        {
            int total = 0;
            for (int i = 0; i < 5; i++) total += PlayerPrefs.GetInt("hn_hist_res_" + i, 0);
            resourceText.text = "ARCHIVES " + total;
        }
    }

    void Update()
    {
        if (!dragging || busy || timeUp) return;
        timeLeft -= Time.deltaTime;
        if (timerText != null) timerText.text = "TIME " + Mathf.Max(0, timeLeft).ToString("0.0") + "s";
        if (timeLeft <= 0f)
        {
            timeUp = true;
            EndDragInternal();
        }
    }

    int CellAt(Vector2 screenPos)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPos, null, out local)) return -1;
        int best = -1; float bestD = 62f * 62f;
        for (int i = 0; i < COUNT; i++)
        {
            float d = (orbRects[i].anchoredPosition - local).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (busy || resultPanel != null && resultPanel.activeSelf) return;
        int cell = CellAt(e.position);
        if (cell < 0) return;
        dragging = true; timeUp = false; timeLeft = 5f;
        startCell = cell;
        path.Clear(); path.Add(cell);
        RefreshAll(); UpdateHUD();
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || busy || timeUp || path.Count == 0) return;
        int cell = CellAt(e.position);
        if (cell < 0 || cell == path[path.Count-1]) return;
        int last = path[path.Count-1];
        int dc = (cell % COLS) - (last % COLS);
        int dr = (cell / COLS) - (last / COLS);
        // 八方向: 只接受相邻格（含斜向）
        if (Mathf.Max(Mathf.Abs(dc), Mathf.Abs(dr)) != 1) return;
        if (path.Count >= 2 && cell == path[path.Count-2])
        {
            path.RemoveAt(path.Count-1);   // 回退
        }
        else if (!path.Contains(cell))
        {
            path.Add(cell);
        }
        RefreshAll();
    }

    public void OnEndDrag(PointerEventData e) { EndDragInternal(); }

    void EndDragInternal()
    {
        if (!dragging) return;
        dragging = false;
        if (path.Count >= 2) StartCoroutine(ResolveMove());
        else { path.Clear(); startCell = -1; RefreshAll(); UpdateHUD(); }
    }

    IEnumerator ResolveMove()
    {
        busy = true;
        round++;
        // 沿路径移动宝石：起点 -> 末端，其余依次前移
        int[] saved = new int[path.Count];
        for (int i = 0; i < path.Count; i++) saved[i] = board[path[i]];
        for (int i = 0; i < path.Count - 1; i++) board[path[i]] = saved[i+1];
        board[path[path.Count-1]] = saved[0];
        path.Clear(); startCell = -1;
        RefreshAll(); UpdateHUD();
        yield return new WaitForSeconds(0.12f);

        yield return ResolveMatches();
        busy = false;
        if (progress >= progressGoal)
        {
            if (resultPanel != null) resultPanel.SetActive(true);
            stamina = Mathf.Max(0, stamina - 1);
            PlayerPrefs.SetInt("hn_hist_stamina", stamina);
            for (int i = 0; i < 5; i++)
                PlayerPrefs.SetInt("hn_hist_res_" + i, PlayerPrefs.GetInt("hn_hist_res_" + i, 0) + 1);
            UpdateHUD();
        }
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

    IEnumerator ResolveMatches()
    {
        var matches = FindMatches();
        if (matches.Count == 0)
        {
            if (comboBanner != null) comboBanner.SetActive(false);
            yield break;
        }
        var cleared = new HashSet<int>();
        int gain = 0, combo = matches.Count;
        string effects = "";
        foreach (var m in matches)
        {
            foreach (int i in m.cells) cleared.Add(i);
            int v = m.cells.Count * 9;
            if (m.cells.Count >= 5)
            {
                v += 22;
                effects += TYPE_NAME[m.type] + " SUPPORT ";
                if (m.type != 5) PlayerPrefs.SetInt("hn_hist_res_" + m.type, PlayerPrefs.GetInt("hn_hist_res_" + m.type, 0) + 1);
            }
            gain += v;
        }
        gain = Mathf.RoundToInt(gain * (1f + 0.18f * (combo - 1)));
        progress = Mathf.Min(progressGoal, progress + gain);
        if (comboText != null) comboText.text = "COMBO x" + combo;
        if (comboBanner != null) comboBanner.SetActive(true);
        if (effectText != null)
        {
            effectText.text = "+" + gain + " PROGRESS" + (effects.Length > 0 ? "  " + effects : "");
            effectText.gameObject.SetActive(true);
        }
        UpdateHUD();

        foreach (int i in cleared)
        {
            SpawnSpark(orbRects[i].anchoredPosition, orbColors[board[i]]);
            orbRects[i].localScale = Vector3.one * 1.2f;
        }
        yield return new WaitForSeconds(0.15f);
        foreach (int i in cleared) orbRects[i].localScale = Vector3.zero;

        // 下落补充（不出现心珠：0..4）
        for (int c = 0; c < COLS; c++)
        {
            int write = ROWS - 1;
            for (int r = ROWS - 1; r >= 0; r--)
            {
                int i = r*COLS+c;
                if (!cleared.Contains(i)) board[write*COLS+c] = board[i];
                else continue;
                write--;
            }
            while (write >= 0) { board[write*COLS+c] = Random.Range(0, 5); write--; }
        }
        yield return new WaitForSeconds(0.12f);
        for (int i = 0; i < COUNT; i++) RefreshCell(i);
        yield return new WaitForSeconds(0.12f);

        yield return ResolveMatches(); // 连锁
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

    public void OpenArchive()
    {
        if (archivePanel != null) archivePanel.SetActive(true);
    }
    public void CloseArchive()
    {
        if (archivePanel != null) archivePanel.SetActive(false);
    }
    public void Retry()
    {
        progress = 0;
        if (resultPanel != null) resultPanel.SetActive(false);
        if (comboBanner != null) comboBanner.SetActive(false);
        SetupBoard(); RefreshAll(); UpdateHUD();
    }

    // ---- 截图/调试 ----
    public void DebugSetBoard(int[] arr)
    {
        for (int i=0; i<COUNT && i<arr.Length; i++) board[i] = Mathf.Clamp(arr[i],0,5);
        path.Clear(); RefreshAll();
    }
    public void DebugPath(params int[] cells)
    {
        path.Clear(); foreach (int i in cells) if (i>=0 && i<COUNT) path.Add(i);
        dragging = true; timeLeft = 3.2f;
        RefreshAll(); UpdateHUD();
    }
    public void DebugCombo(int combo, int gain, int[] cleared, string eff)
    {
        if (comboText != null) comboText.text = "COMBO x" + combo;
        if (comboBanner != null) comboBanner.SetActive(true);
        if (effectText != null)
        {
            effectText.text = "+" + gain + " PROGRESS  " + eff;
            effectText.gameObject.SetActive(true);
        }
        if (cleared != null) foreach (int i in cleared)
            if (i>=0 && i<COUNT) { orbRects[i].localScale = Vector3.one*0.3f; SpawnSpark(orbRects[i].anchoredPosition, orbColors[board[i]]); }
        progress = Mathf.Min(progressGoal, progress + gain);
        UpdateHUD();
    }

    // ---- 自动回放接口（录屏用；走真实玩法逻辑）----
    static readonly int[][] DIRS8 = {
        new[]{1,0}, new[]{1,1}, new[]{0,1}, new[]{-1,1},
        new[]{-1,0}, new[]{-1,-1}, new[]{0,-1}, new[]{1,-1}
    };

    public int CurrentProgress { get { return progress; } }
    public int ProgressGoal { get { return progressGoal; } }
    public bool IsComplete { get { return progress >= progressGoal; } }

    // 暴力搜索一条能触发消除的拉珠路径（先试 2 格交换，再试 3 格路径）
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

    // 手动驱动的真实一步：设置路径 -> 走 ResolveMove（含消除/下落/连锁/通关判定）
    public IEnumerator ReplayMove(List<int> cells)
    {
        path.Clear();
        foreach (int i in cells) if (i >= 0 && i < COUNT) path.Add(i);
        dragging = true; timeUp = false; timeLeft = 5f;
        startCell = cells.Count > 0 ? cells[0] : -1;
        RefreshAll(); UpdateHUD();
        yield return ResolveMove();
        dragging = false;
        UpdateHUD();
    }

    public void ResetForReplay() { Retry(); }
}
