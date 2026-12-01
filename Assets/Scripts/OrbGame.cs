using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

// 6x5 orb-matching core (Puzzle & Dragons / TOS style) with five elements + heart.
public class OrbGame : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    public const int COLS = 6, ROWS = 5, COUNT = COLS * ROWS;

    [Header("Board")]
    public RectTransform boardRect;
    public Image[] orbImages = new Image[COUNT];
    public Text[] orbSymbols = new Text[COUNT];
    public Image[] orbHalos = new Image[COUNT];
    public RectTransform[] orbRects = new RectTransform[COUNT];
    public Sprite[] orbSprites = new Sprite[6];
    public Sprite glowSprite;
    public Color[] orbColors = new Color[6];

    [Header("HUD")]
    public Text comboText;
    public Text damageText;
    public GameObject comboBanner;
    public Text scoreText;
    public Text enemyNameText;
    public Text enemyHpText;
    public Image enemyHpFill;
    public Image playerHpFill;
    public Text playerHpText;
    public GameObject resultPanel;
    public Text resultText;

    public static readonly string[] SYMBOL = { "Au", "Wo", "Wa", "Fi", "Ea", "He" };
    public static readonly string[] NAME = { "Metal", "Wood", "Water", "Fire", "Earth", "Heart" };

    int[] board = new int[COUNT];
    int selected = -1;
    int enemyHP = 2400, enemyMax = 2400;
    int playerHP = 100, playerMax = 100;
    int score = 0;
    bool busy = false;
    Vector2 dragStart;
    int dragCell = -1;

    void Start()
    {
        SetupBoard();
        RefreshAll();
        UpdateHUD();
        if (resultPanel != null) resultPanel.SetActive(false);
    }

    public void SetupBoard()
    {
        for (int r = 0; r < ROWS; r++)
        {
            for (int c = 0; c < COLS; c++)
            {
                int i = r * COLS + c;
                int t;
                int guard = 0;
                do
                {
                    t = Random.Range(0, 6);
                    guard++;
                }
                while (guard < 30 && CreatesMatch(c, r, t));
                board[i] = t;
            }
        }
        selected = -1;
    }

    bool CreatesMatch(int c, int r, int t)
    {
        if (c >= 2 && board[(r * COLS) + c - 1] == t && board[(r * COLS) + c - 2] == t) return true;
        if (r >= 2 && board[((r - 1) * COLS) + c] == t && board[((r - 2) * COLS) + c] == t) return true;
        return false;
    }

    void RefreshAll()
    {
        for (int i = 0; i < COUNT; i++) RefreshCell(i);
    }

    void RefreshCell(int i)
    {
        int t = board[i];
        if (orbImages[i] != null && orbSprites != null && t < orbSprites.Length && orbSprites[t] != null)
            orbImages[i].sprite = orbSprites[t];
        if (orbSymbols[i] != null) orbSymbols[i].text = SYMBOL[t];
        if (orbHalos[i] != null) orbHalos[i].gameObject.SetActive(i == selected);
        if (orbRects[i] != null) orbRects[i].localScale = Vector3.one;
    }

    void UpdateHUD()
    {
        if (enemyHpFill != null) enemyHpFill.fillAmount = Mathf.Clamp01((float)enemyHP / enemyMax);
        if (enemyHpText != null) enemyHpText.text = enemyHP + " / " + enemyMax;
        if (playerHpFill != null) playerHpFill.fillAmount = Mathf.Clamp01((float)playerHP / playerMax);
        if (playerHpText != null) playerHpText.text = playerHP + " / " + playerMax;
        if (scoreText != null) scoreText.text = "SCORE  " + score;
    }

    // ---- input ----
    int CellAt(Vector2 screenPos)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPos, null, out local)) return -1;
        int best = -1;
        float bestD = 58f * 58f;
        for (int i = 0; i < COUNT; i++)
        {
            Vector2 p = orbRects[i].anchoredPosition;
            float d = (p - local).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (busy) return;
        dragCell = CellAt(e.position);
        dragStart = e.position;
        if (dragCell >= 0) { selected = dragCell; RefreshAll(); }
    }

    public void OnDrag(PointerEventData e)
    {
        if (busy || dragCell < 0) return;
        Vector2 d = e.position - dragStart;
        if (d.sqrMagnitude < 900f) return; // 30px threshold
        int c = dragCell % COLS, r = dragCell / COLS;
        int tc = c, tr = r;
        if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) tc += d.x > 0 ? 1 : -1;
        else tr += d.y > 0 ? -1 : 1;
        if (tc < 0 || tc >= COLS || tr < 0 || tr >= ROWS) return;
        int target = tr * COLS + tc;
        int from = r * COLS + c;
        dragCell = -1;
        selected = -1;
        StartCoroutine(SwapAndResolve(from, target));
    }

    IEnumerator SwapAndResolve(int from, int to)
    {
        busy = true;
        yield return AnimateSwap(from, to);
        int tmp = board[from]; board[from] = board[to]; board[to] = tmp;
        RefreshCell(from); RefreshCell(to);
        yield return Resolve(1);
        busy = false;
    }

    IEnumerator AnimateSwap(int a, int b)
    {
        Vector2 pa = orbRects[a].anchoredPosition, pb = orbRects[b].anchoredPosition;
        for (float t = 0f; t < 1f; t += Time.deltaTime * 8f)
        {
            orbRects[a].anchoredPosition = Vector2.Lerp(pa, pb, t);
            orbRects[b].anchoredPosition = Vector2.Lerp(pb, pa, t);
            yield return null;
        }
        orbRects[a].anchoredPosition = pb;
        orbRects[b].anchoredPosition = pa;
    }

    // ---- matching ----
    struct Match { public HashSet<int> cells; public int type; }

    List<Match> FindMatches()
    {
        var list = new List<Match>();
        // horizontal
        for (int r = 0; r < ROWS; r++)
        {
            int c = 0;
            while (c < COLS)
            {
                int t = board[r * COLS + c];
                int e = c + 1;
                while (e < COLS && board[r * COLS + e] == t) e++;
                if (e - c >= 3)
                {
                    var set = new HashSet<int>();
                    for (int k = c; k < e; k++) set.Add(r * COLS + k);
                    list.Add(new Match { cells = set, type = t });
                }
                c = e;
            }
        }
        // vertical
        for (int c = 0; c < COLS; c++)
        {
            int r = 0;
            while (r < ROWS)
            {
                int t = board[r * COLS + c];
                int e = r + 1;
                while (e < ROWS && board[e * COLS + c] == t) e++;
                if (e - r >= 3)
                {
                    var set = new HashSet<int>();
                    for (int k = r; k < e; k++) set.Add(k * COLS + c);
                    list.Add(new Match { cells = set, type = t });
                }
                r = e;
            }
        }
        return list;
    }

    IEnumerator Resolve(int chain)
    {
        var matches = FindMatches();
        if (matches.Count == 0)
        {
            if (comboText != null) comboText.text = "";
            if (comboBanner != null) comboBanner.SetActive(false);
            yield break;
        }

        var cleared = new HashSet<int>();
        int damage = 0, heal = 0;
        foreach (var m in matches)
        {
            foreach (int i in m.cells) cleared.Add(i);
            int val = m.cells.Count * 90;
            if (m.type == 5) heal += val;
            else damage += val;
        }
        int combo = matches.Count;
        damage = Mathf.RoundToInt(damage * (1f + 0.28f * (combo - 1)));
        if (comboText != null) comboText.text = "COMBO  x" + combo;
        if (comboBanner != null) comboBanner.SetActive(true);
        if (damageText != null)
        {
            damageText.text = (damage > 0 ? damage + " DMG" : "") + (heal > 0 ? (damage > 0 ? "  +" : "+") + heal + " HEAL" : "");
            damageText.gameObject.SetActive(true);
        }
        enemyHP = Mathf.Max(0, enemyHP - damage);
        playerHP = Mathf.Min(playerMax, playerHP + heal);
        score += damage + heal;
        UpdateHUD();
        if (enemyNameText != null) enemyNameText.color = Color.white;

        // clear animation + sparks
        foreach (int i in cleared)
        {
            SpawnSpark(orbRects[i].anchoredPosition, orbColors[board[i]]);
            orbRects[i].localScale = Vector3.one * 1.25f;
        }
        yield return new WaitForSeconds(0.16f);
        foreach (int i in cleared) orbRects[i].localScale = Vector3.zero;

        // gravity
        for (int c = 0; c < COLS; c++)
        {
            int write = ROWS - 1;
            for (int r = ROWS - 1; r >= 0; r--)
            {
                int i = r * COLS + c;
                if (!cleared.Contains(i)) board[write * COLS + c] = board[i];
                else continue;
                write--;
            }
            while (write >= 0)
            {
                board[write * COLS + c] = Random.Range(0, 5);
                write--;
            }
        }
        yield return new WaitForSeconds(0.12f);
        for (int i = 0; i < COUNT; i++) RefreshCell(i);
        yield return new WaitForSeconds(0.12f);

        if (enemyHP <= 0)
        {
            if (resultPanel != null) { resultPanel.SetActive(true); if (resultText != null) resultText.text = "VICTORY!  SCORE " + score; }
            yield break;
        }
        // cascade
        yield return Resolve(chain + 1);
    }

    void SpawnSpark(Vector2 pos, Color c)
    {
        if (glowSprite == null || boardRect == null) return;
        var go = new GameObject("Spark");
        go.transform.SetParent(boardRect, false);
        var r = go.AddComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(110, 110);
        var img = go.AddComponent<Image>();
        img.sprite = glowSprite;
        img.color = c;
        img.raycastTarget = false;
        StartCoroutine(FadeSpark(img));
    }

    IEnumerator FadeSpark(Image img)
    {
        var r = img.rectTransform;
        for (float t = 0f; t < 1f; t += Time.deltaTime * 3f)
        {
            Color c = img.color; c.a = 1f - t; img.color = c;
            r.localScale = Vector3.one * (1f + t * 1.6f);
            yield return null;
        }
        Destroy(img.gameObject);
    }

    // ---- editor / capture helpers (no coroutines) ----
    public void DebugSetBoard(int[] arr)
    {
        for (int i = 0; i < COUNT && i < arr.Length; i++) board[i] = Mathf.Clamp(arr[i], 0, 5);
        selected = -1;
        RefreshAll();
    }

    public void DebugSelect(int i)
    {
        selected = i;
        RefreshAll();
    }

    public void DebugShowCombo(int combo, int damage, int[] cleared)
    {
        if (comboText != null) comboText.text = "COMBO  x" + combo;
        if (comboBanner != null) comboBanner.SetActive(true);
        if (damageText != null)
        {
            damageText.text = damage + " DMG   +" + (damage / 3) + " HEAL";
            damageText.gameObject.SetActive(true);
        }
        if (cleared != null)
            foreach (int i in cleared)
            {
                if (i >= 0 && i < COUNT)
                {
                    orbRects[i].localScale = Vector3.one * 0.35f;
                    SpawnSpark(orbRects[i].anchoredPosition, orbColors[board[i]]);
                }
            }
        enemyHP = Mathf.Max(1, enemyHP - damage);
        score += damage;
        UpdateHUD();
    }

    public void DebugReset()
    {
        enemyHP = enemyMax;
        playerHP = playerMax;
        score = 0;
        if (comboText != null) comboText.text = "";
        if (comboBanner != null) comboBanner.SetActive(false);
        if (damageText != null) damageText.gameObject.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);
        SetupBoard();
        RefreshAll();
        UpdateHUD();
    }
}
