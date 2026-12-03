using UnityEngine;
using UnityEngine.UI;

// 武将卡牌商店：将魂抽卡 + 同名卡合成升级。52 位武将分 7 页展示。
public class SanguoCardShop : MonoBehaviour
{
    public const int PAGE_SIZE = 8;

    public GameObject panel;
    public SanguoOrbGame game;
    public SanguoMainMenu menu;
    public Text soulText;
    public Text coinText;
    public Text tipText;
    public Text pageText;
    public Button btnPrev;
    public Button btnNext;
    public GameObject[] cardCell = new GameObject[PAGE_SIZE];
    public Text[] cardName = new Text[PAGE_SIZE];
    public Text[] cardInfo = new Text[PAGE_SIZE];
    public Text[] cardCount = new Text[PAGE_SIZE];
    public Image[] cardArt = new Image[PAGE_SIZE];
    public Sprite[] allSprites;
    public Button[] fuseBtn = new Button[PAGE_SIZE];
    public Button[] sellBtn = new Button[PAGE_SIZE];
    public Button btnDraw1;
    public Button btnDraw10;
    public Button btnClose;
    public Button btnOpen;
    public Button btnRecharge;
    public Button btnExchange;

    int page = 0;
    public int Page { get { return page; } }
    public int PageCount { get { return (SanguoCards.CARD_COUNT + PAGE_SIZE - 1) / PAGE_SIZE; } }
    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    void Awake()
    {
        // btnOpen 嘅 onClick 已由场景构建脚本写成持久化监听（商店面板初始 inactive，
        // Awake 未必及时跑），呢度唔再重复绑定，避免打开商店时双重触发。
        if (btnDraw1 != null) btnDraw1.onClick.AddListener(delegate { Draw(1); });
        if (btnDraw10 != null) btnDraw10.onClick.AddListener(delegate { Draw(10); });
        if (btnClose != null) btnClose.onClick.AddListener(Close);
        if (btnPrev != null) btnPrev.onClick.AddListener(Prev);
        if (btnNext != null) btnNext.onClick.AddListener(Next);
        if (btnRecharge != null) btnRecharge.onClick.AddListener(delegate { if (menu != null) menu.OpenRecharge(); });
        if (btnExchange != null) btnExchange.onClick.AddListener(ExchangeGold);
        for (int i = 0; i < fuseBtn.Length; i++)
        {
            if (fuseBtn[i] != null)
            {
                int slot = i;
                fuseBtn[i].onClick.AddListener(delegate { FuseSlot(slot); });
            }
            if (sellBtn != null && sellBtn[i] != null)
            {
                int slot = i;
                sellBtn[i].onClick.AddListener(delegate { SellSlot(slot); });
            }
        }
    }

    public void Open()
    {
        if (panel == null) return;
        panel.SetActive(true);
        tipText.text = "单抽100 / 十连1000送2 · 卖卡按知名度×等级定价 · 合成永久提升攻击";
        Refresh();
    }

    public void Close() { if (panel != null) panel.SetActive(false); }
    public void Prev() { page = Mathf.Max(0, page - 1); Refresh(); }
    public void Next() { page = Mathf.Min(PageCount - 1, page + 1); Refresh(); }

    public void Draw(int times)
    {
        if (!SanguoCards.CanDraw(times))
        {
            tipText.text = "将魂不足，继续通关积累将魂";
            Refresh();
            return;
        }
        int got = SanguoCards.Draw(times);
        tipText.text = "抽到 " + got + " 张武将卡" + (times >= 10 ? "（十连送2）" : "") + " · 卖卡可换将魂";
        Refresh();
    }

    // 金币兑换将魂：一次兑换 100 金币 = 1000 将魂
    void ExchangeGold()
    {
        int cost = 100;
        if (!SanguoWallet.CanExchange(cost))
        {
            tipText.text = "金币不足，请先充值";
            Refresh();
            return;
        }
        int got = SanguoWallet.Exchange(cost);
        tipText.text = "兑换成功 · 金币 -" + cost + " → 将魂 +" + got;
        Refresh();
    }

    void FuseSlot(int slot)
    {
        Fuse(page * PAGE_SIZE + slot);
    }

    void SellSlot(int slot)
    {
        Sell(page * PAGE_SIZE + slot);
    }

    public void Sell(int id)
    {
        if (id < 0 || id >= SanguoCards.CARD_COUNT) return;
        if (!SanguoCards.CanSell(id))
        {
            tipText.text = "无卡可卖，先去抽卡或打 Boss 掉落";
            Refresh();
            return;
        }
        string name = SanguoCards.NAMES[id];
        string rar = SanguoCards.RARITY[id];
        int price = SanguoCards.SellPrice(id);
        SanguoCards.Sell(id);
        tipText.text = "卖出 " + name + "（" + rar + "）→ 将魂 +" + price;
        Refresh();
    }

    public void Fuse(int id)
    {
        if (id < 0 || id >= SanguoCards.CARD_COUNT) return;
        if (!SanguoCards.CanFuse(id))
        {
            tipText.text = "同名卡不足，需要 " + SanguoCards.Need(id) + " 张";
            Refresh();
            return;
        }
        string name = SanguoCards.NAMES[id];
        SanguoCards.Fuse(id);
        tipText.text = name + " 合成成功 → Lv." + SanguoCards.Level(id) + "  攻击提升";
        Refresh();
    }

    public void Refresh()
    {
        if (soulText != null) soulText.text = "将魂  " + SanguoCards.Souls;
        if (coinText != null) coinText.text = "金币  " + SanguoWallet.Gold;
        if (pageText != null) pageText.text = "第 " + (page + 1) + " / " + PageCount + " 页";
        if (btnPrev != null) btnPrev.interactable = page > 0;
        if (btnNext != null) btnNext.interactable = page < PageCount - 1;
        if (btnDraw1 != null) btnDraw1.interactable = SanguoCards.CanDraw(1);
        if (btnDraw10 != null) btnDraw10.interactable = SanguoCards.CanDraw(10);

        for (int slot = 0; slot < PAGE_SIZE; slot++)
        {
            int id = page * PAGE_SIZE + slot;
            bool valid = id < SanguoCards.CARD_COUNT;
            if (cardCell[slot] != null) cardCell[slot].SetActive(valid);
            if (cardArt[slot] != null) cardArt[slot].gameObject.SetActive(valid);
            if (cardName[slot] != null) cardName[slot].gameObject.SetActive(valid);
            if (cardInfo[slot] != null) cardInfo[slot].gameObject.SetActive(valid);
            if (cardCount[slot] != null) cardCount[slot].gameObject.SetActive(valid);
            if (fuseBtn[slot] != null) fuseBtn[slot].gameObject.SetActive(valid);
            if (sellBtn != null && sellBtn[slot] != null) sellBtn[slot].gameObject.SetActive(valid);
            if (!valid) continue;
            int lv = SanguoCards.Level(id);
            int ct = SanguoCards.Count(id);
            int need = SanguoCards.Need(id);
            if (cardArt[slot] != null && allSprites != null && id < allSprites.Length) cardArt[slot].sprite = allSprites[id];
            if (cardName[slot] != null) cardName[slot].text = SanguoCards.NAMES[id];
            if (cardInfo[slot] != null) cardInfo[slot].text = SanguoCards.BonusText(id);
            if (cardCount[slot] != null) cardCount[slot].text = SanguoCards.ROLE[id] + "  " + ct + "/" + need;
            if (fuseBtn[slot] != null)
            {
                var t = fuseBtn[slot].GetComponentInChildren<Text>();
                if (t != null) t.text = ct >= need ? "合成 ↑" : "缺 " + (need - ct);
                fuseBtn[slot].interactable = ct >= need;
            }
            if (sellBtn != null && sellBtn[slot] != null)
            {
                var st = sellBtn[slot].GetComponentInChildren<Text>();
                if (st != null) st.text = "卖 +" + SanguoCards.SellPrice(id);
                sellBtn[slot].interactable = ct >= 1;
            }
        }
    }
}
