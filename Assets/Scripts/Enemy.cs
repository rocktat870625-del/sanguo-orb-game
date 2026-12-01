using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int hp = 100;
    public float moveSpeed = 1.2f;
    public int scoreValue = 100;

    private Transform player;
    private GameManager gm;

    void Start()
    {
        gm = FindObjectOfType<GameManager>();
        player = Camera.main ? Camera.main.transform : null;
    }

    void Update()
    {
        if (player == null) return;
        // 朝玩家缓慢逼近（只走地面）
        Vector3 dir = (player.position - transform.position);
        dir.y = 0;
        if (dir.magnitude > 1.5f)
        {
            transform.position += dir.normalized * moveSpeed * Time.deltaTime;
            transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
        }
    }

    private Renderer[] parts;
    private MaterialPropertyBlock mpb;

    void Awake()
    {
        parts = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
    }

    // 用 MaterialPropertyBlock 闪白，唔改共享材质 asset（否则所有敌人一齐变色）
    void Flash(Color c)
    {
        if (parts == null) return;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;
            parts[i].GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            parts[i].SetPropertyBlock(mpb);
        }
    }

    public void TakeDamage(int dmg)
    {
        hp -= dmg;
        Flash(Color.white);
        CancelInvoke("ResetFlash");
        Invoke("ResetFlash", 0.08f);
        if (hp <= 0) Die();
    }

    void ResetFlash()
    {
        // 清空 property block 即恢复材质原本颜色
        FlashClear();
    }

    void FlashClear()
    {
        if (parts == null) return;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != null) parts[i].SetPropertyBlock(null);
        }
    }

    void Die()
    {
        if (gm) gm.AddScore(scoreValue);
        // 擊倒敵人賺金幣（用嚟喺軍械鋪買槍／裝扮）
        if (ShopManager.Instance != null) ShopManager.Instance.AddCoins(Mathf.Max(10, scoreValue / 5));
        Destroy(gameObject);
    }
}
