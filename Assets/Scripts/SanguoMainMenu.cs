using UnityEngine;
using UnityEngine.UI;

// 主画面：出征 / 副本 / 商店 三个入口。
// 出征 -> 关卡选择：30 关网格，已通关的关卡打「✓」，未解锁置灰。
public class SanguoMainMenu : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject stageSelectPanel;
    public GameObject elementSelectPanel;   // 副本五行选择面板
    public Button[] elementButtons = new Button[5];  // 金木水火土
    public Button btnBackFromElements;

    public SanguoOrbGame game;
    public SanguoCardShop shop;
    public SanguoRecharge recharge;

    public Button btnExpedition;
    public Button btnDungeon;
    public Button btnShop;
    public Button btnBackFromStages;
    public Button btnHome;

    public Button[] stageButtons = new Button[SanguoStages.STAGES];
    public Text[] stageLabels = new Text[SanguoStages.STAGES];
    public Text menuInfoText;

    void Awake()
    {
        if (btnExpedition != null) btnExpedition.onClick.AddListener(OpenStageSelect);
        if (btnDungeon != null) btnDungeon.onClick.AddListener(OnDungeon);
        if (btnShop != null) btnShop.onClick.AddListener(OnShop);
        if (btnBackFromStages != null) btnBackFromStages.onClick.AddListener(ShowMainMenu);
        if (btnHome != null) btnHome.onClick.AddListener(ShowMainMenu);
        if (btnBackFromElements != null) btnBackFromElements.onClick.AddListener(ShowMainMenu);
        for (int i = 0; i < elementButtons.Length; i++)
        {
            if (elementButtons[i] == null) continue;
            int e = i;
            elementButtons[i].onClick.AddListener(delegate { EnterElement(e); });
        }
        for (int i = 0; i < stageButtons.Length; i++)
        {
            if (stageButtons[i] == null) continue;
            int s = i;
            stageButtons[i].onClick.AddListener(delegate { EnterStage(s); });
        }
    }

    void Start()
    {
        ShowMainMenu();
    }

    // 已通关的小关总数 -> 某关是否完成 / 是否解锁
    static int Progress { get { return Mathf.Clamp(PlayerPrefs.GetInt(SanguoStages.SAVE_KEY, 0), 0, SanguoStages.STAGES * SanguoStages.SUBS); } }
    static bool StageCleared(int stage) { return Progress >= (stage + 1) * SanguoStages.SUBS; }
    static bool StageUnlocked(int stage) { return Progress >= stage * SanguoStages.SUBS; }

    public void ShowMainMenu()
    {
        if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
        if (elementSelectPanel != null) elementSelectPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (game != null)
        {
            if (game.resultPanel != null) game.resultPanel.SetActive(false);
            game.InputBlocked = true;
        }
        if (btnHome != null) btnHome.gameObject.SetActive(false);
        RefreshInfo();
    }

    void RefreshInfo()
    {
        if (menuInfoText == null) return;
        int done = 0;
        for (int i = 0; i < SanguoStages.STAGES; i++) if (StageCleared(i)) done++;
        menuInfoText.text = "Lv." + SanguoProgress.Level + "  气血上限 " + SanguoProgress.MaxHP(SanguoProgress.Level)
            + "  |  金币 " + SanguoWallet.Gold + "  将魂 " + SanguoCards.Souls
            + "  |  已通关 " + done + "/" + SanguoStages.STAGES + " 关";
    }

    public void OpenStageSelect()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (stageSelectPanel != null) stageSelectPanel.SetActive(true);
        RefreshStages();
    }

    void RefreshStages()
    {
        for (int i = 0; i < SanguoStages.STAGES && i < stageButtons.Length; i++)
        {
            bool cleared = StageCleared(i);
            bool unlocked = StageUnlocked(i);
            if (stageButtons[i] != null) stageButtons[i].interactable = unlocked;
            if (stageLabels[i] != null)
            {
                string mark = cleared ? " ✓" : (unlocked ? "" : " (锁)");
                stageLabels[i].text = "第" + (i + 1) + "关" + mark + "\n" + SanguoStages.StageName(i);
                stageLabels[i].color = cleared ? new Color(0.62f, 1f, 0.66f)
                                     : (unlocked ? new Color(1f, 0.92f, 0.74f) : new Color(0.55f, 0.52f, 0.54f));
            }
        }
    }

    void EnterStage(int stage)
    {
        if (!StageUnlocked(stage)) return;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
        if (game == null) return;
        game.InputBlocked = false;
        if (btnHome != null) btnHome.gameObject.SetActive(true);
        game.DebugSetStage(stage, 0);
    }

    void OnDungeon()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
        if (elementSelectPanel != null) elementSelectPanel.SetActive(true);
        if (btnHome != null) btnHome.gameObject.SetActive(true);
        if (game != null) game.InputBlocked = true;
        RefreshElementButtons();
    }

    void RefreshElementButtons()
    {
        int left = SanguoElements.LeftToday;
        for (int i = 0; i < elementButtons.Length; i++)
        {
            if (elementButtons[i] == null) continue;
            elementButtons[i].interactable = left > 0;
        }
    }

    void EnterElement(int element)
    {
        if (game == null) return;
        if (!SanguoElements.CanChallenge) { RefreshElementButtons(); return; }
        if (elementSelectPanel != null) elementSelectPanel.SetActive(false);
        game.InputBlocked = false;
        if (btnHome != null) btnHome.gameObject.SetActive(true);
        game.EnterDungeon(element);
    }

    void OnShop()
    {
        if (shop == null) return;
        shop.Open();
        RefreshInfo();
    }

    // 商店充值按钮入口（挂在商店面板内）
    public void OpenRecharge()
    {
        if (recharge == null) return;
        recharge.Open();
    }

    public void Refresh()
    {
        RefreshInfo();
        if (stageSelectPanel != null && stageSelectPanel.activeSelf) RefreshStages();
    }
}
