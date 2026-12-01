using UnityEngine;
using UnityEngine.UI;

// 商店充值面板：选档位 -> 微信/支付宝支付（本作为单机演示，模拟扣款成功）-> 金币入账。
// 真实接入需商户号/服务端签名回调，本脚本预留 PayVia(channel) 接口，演示版直接发放金币。
public class SanguoRecharge : MonoBehaviour
{
    public GameObject panel;
    public GameObject confirmPanel;
    public Text goldText;
    public Text tipText;
    public Text confirmText;
    public Button[] tierBtns = new Button[6];
    public Button payWechat;
    public Button payAlipay;
    public Button btnClose;
    public Button confirmYes;
    public Button confirmNo;

    // 充值档位：人民币价格 -> 金币数量
    public static readonly int[] PRICE = { 6, 30, 68, 128, 328, 648 };
    public static readonly int[] COINS = { 60, 300, 680, 1280, 3280, 6480 };

    int tier = 0;
    int channel = 0; // 0 微信 1 支付宝

    void Awake()
    {
        for (int i = 0; i < tierBtns.Length; i++)
        {
            if (tierBtns[i] != null)
            {
                int k = i;
                tierBtns[i].onClick.AddListener(delegate { SelectTier(k); });
            }
        }
        if (payWechat != null) payWechat.onClick.AddListener(delegate { AskPay(0); });
        if (payAlipay != null) payAlipay.onClick.AddListener(delegate { AskPay(1); });
        if (btnClose != null) btnClose.onClick.AddListener(Close);
        if (confirmYes != null) confirmYes.onClick.AddListener(ConfirmPay);
        if (confirmNo != null) confirmNo.onClick.AddListener(delegate { confirmPanel.SetActive(false); });
    }

    public void Open()
    {
        if (panel == null) return;
        panel.SetActive(true);
        if (confirmPanel != null) confirmPanel.SetActive(false);
        tipText.text = "选择档位后用微信 / 支付宝支付，金币即时到账";
        Refresh();
    }

    public void Close()
    {
        if (panel == null) return;
        if (confirmPanel != null) confirmPanel.SetActive(false);
        panel.SetActive(false);
    }

    public void SelectTier(int index)
    {
        tier = Mathf.Clamp(index, 0, PRICE.Length - 1);
        if (tipText != null) tipText.text = "已选 " + PRICE[tier] + " 元档 = " + COINS[tier] + " 金币";
        Refresh();
    }

    public void ShowPayConfirm(int ch) { AskPay(ch); }

    void AskPay(int ch)
    {
        channel = ch;
        string way = ch == 0 ? "微信支付" : "支付宝";
        if (confirmText != null)
            confirmText.text = "确认用" + way + "支付 " + PRICE[tier] + " 元？\n购买 " + COINS[tier] + " 金币";
        if (confirmPanel != null) confirmPanel.SetActive(true);
    }

    // 演示支付：直接入账金币。真实支付时在这里调用服务端校验订单后再发货。
    void ConfirmPay()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);
        int coins = COINS[tier];
        string way = channel == 0 ? "微信" : "支付宝";
        SanguoWallet.AddGold(coins);
        if (tipText != null) tipText.text = way + "支付成功 · 金币 +" + coins + "（演示版模拟到账）";
        Refresh();
    }

    // 预留：真实支付渠道接入点
    void PayVia(int ch)
    {
        AskPay(ch);
    }

    void Refresh()
    {
        if (goldText != null) goldText.text = "金币  " + SanguoWallet.Gold;
        for (int i = 0; i < tierBtns.Length; i++)
        {
            if (tierBtns[i] == null) continue;
            var img = tierBtns[i].GetComponent<Image>();
            if (img != null) img.color = i == tier ? new Color(0.95f, 0.72f, 0.32f, 1f) : new Color(0.32f, 0.22f, 0.26f, 1f);
        }
    }
}
