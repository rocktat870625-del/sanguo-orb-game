using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("Setup")]
    public Camera playerCamera;
    public Transform muzzleFlash;
    public float fireRange = 200f;
    public float fireCooldown = 0.18f;

    [Header("Recoil / position")]
    public Vector3 gunRestPos = new Vector3(0.22f, -0.18f, 0.45f);
    public float recoilAmount = 0.06f;

    private float lastFire;
    private Transform gunRoot;
    private GameManager gm;

    void Start()
    {
        gm = FindObjectOfType<GameManager>();
        if (playerCamera == null) playerCamera = Camera.main;
        BuildGunModel();
        if (muzzleFlash) muzzleFlash.gameObject.SetActive(false);
    }

    ShopManager.GunDef Gun()
    {
        return ShopManager.Instance != null ? ShopManager.Instance.EquippedGun() : null;
    }
    int Damage() { var g = Gun(); return g != null ? g.damage : 25; }
    float Cooldown() { var g = Gun(); return g != null ? g.cooldown : fireCooldown; }

    // 裝備切換後由商店呼叫，即時改建槍模型
    public void RebuildForShop()
    {
        Transform old = playerCamera.transform.Find("GunRoot");
        if (old != null) Destroy(old.gameObject);
        BuildGunModel();
    }

    void Update()
    {
        // 鼠标左键 / 触屏开火（右半屏）
        bool wantFire = Input.GetMouseButton(0);
        if (Application.isMobilePlatform)
        {
            foreach (var t in Input.touches)
            {
                if (t.position.x > Screen.width * 0.35f && t.phase != TouchPhase.Ended)
                    wantFire = true;
            }
        }
        if (wantFire) TryFire();

        // 枪回归静止位（后坐力回弹）
        if (gunRoot != null)
            gunRoot.localPosition = Vector3.Lerp(gunRoot.localPosition, gunRestPos, Time.deltaTime * 12f);
    }

    void TryFire()
    {
        if (Time.time - lastFire < Cooldown()) return;
        lastFire = Time.time;

        // 后坐力
        if (gunRoot != null) gunRoot.localPosition += Vector3.forward * recoilAmount;

        // 枪口闪光
        if (muzzleFlash)
        {
            muzzleFlash.gameObject.SetActive(true);
            muzzleFlash.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
            CancelInvoke("HideFlash");
            Invoke("HideFlash", 0.05f);
        }

        // 射线命中
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, fireRange))
        {
            Enemy e = hit.collider.GetComponentInParent<Enemy>();
            if (e != null) e.TakeDamage(Damage());
        }
    }

    void HideFlash() { if (muzzleFlash) muzzleFlash.gameObject.SetActive(false); }

    // 给 UI 开火按钮调用
    public void FirePressed() { TryFire(); }

    // 程序化生成银色手枪 + 黑色手套，挂在相机下
    void BuildGunModel()
    {
        gunRoot = new GameObject("GunRoot").transform;
        gunRoot.SetParent(playerCamera.transform);
        gunRoot.localPosition = gunRestPos;
        gunRoot.localRotation = Quaternion.identity;

        // 枪身颜色 / 枪管长度按装备枪款即时变化
        ShopManager.GunDef def = Gun();
        Color metalColor = def != null ? def.color : new Color(0.85f, 0.86f, 0.88f);
        float len = def != null ? def.length : 1.0f;

        Material silver = new Material(Shader.Find("Standard"));
        silver.color = metalColor;
        silver.SetFloat("_Metallic", 0.9f);
        silver.SetFloat("_Glossiness", 0.7f);

        // 黑色材质（握把 / 手套）
        Material black = new Material(Shader.Find("Standard"));
        black.color = new Color(0.08f, 0.08f, 0.09f);
        black.SetFloat("_Metallic", 0.2f);
        black.SetFloat("_Glossiness", 0.3f);

        // 套筒（slide）
        var slide = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slide.transform.SetParent(gunRoot);
        slide.transform.localScale = new Vector3(0.06f, 0.05f, 0.34f * len);
        slide.transform.localPosition = new Vector3(0, 0.02f, 0.02f * len);
        slide.GetComponent<Renderer>().material = silver;

        // 枪管口
        var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.transform.SetParent(gunRoot);
        barrel.transform.localScale = new Vector3(0.05f, 0.12f * len, 0.05f);
        barrel.transform.localRotation = Quaternion.Euler(90, 0, 0);
        barrel.transform.localPosition = new Vector3(0, 0.02f, 0.14f * len);
        barrel.GetComponent<Renderer>().material = silver;

        // 照门 + 准星小件
        var sight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sight.transform.SetParent(gunRoot);
        sight.transform.localScale = new Vector3(0.02f, 0.03f, 0.02f);
        sight.transform.localPosition = new Vector3(0, 0.06f, -0.1f);
        sight.GetComponent<Renderer>().material = black;

        // 握把
        var grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        grip.transform.SetParent(gunRoot);
        grip.transform.localScale = new Vector3(0.06f, 0.18f, 0.09f);
        grip.transform.localRotation = Quaternion.Euler(-12, 0, 0);
        grip.transform.localPosition = new Vector3(0, -0.1f, -0.1f);
        grip.GetComponent<Renderer>().material = black;

        // 扳机护圈（Unity 无内置 Torus，改用 4 段细方块拼成方环）
        var guard = new GameObject("TriggerGuard");
        guard.transform.SetParent(gunRoot);
        guard.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
        guard.transform.localRotation = Quaternion.Euler(0, 0, 0);
        guard.transform.localPosition = new Vector3(0, -0.04f, -0.02f);
        // 左右两条
        var gSideL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gSideL.transform.SetParent(guard.transform);
        gSideL.transform.localScale = new Vector3(0.12f, 1.6f, 0.12f);
        gSideL.transform.localPosition = new Vector3(-0.5f, 0, 0);
        gSideL.GetComponent<Renderer>().material = black;
        var gSideR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gSideR.transform.SetParent(guard.transform);
        gSideR.transform.localScale = new Vector3(0.12f, 1.6f, 0.12f);
        gSideR.transform.localPosition = new Vector3(0.5f, 0, 0);
        gSideR.GetComponent<Renderer>().material = black;
        // 上下两条
        var gTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gTop.transform.SetParent(guard.transform);
        gTop.transform.localScale = new Vector3(1.1f, 0.12f, 0.12f);
        gTop.transform.localPosition = new Vector3(0, 0.7f, 0);
        gTop.GetComponent<Renderer>().material = black;
        var gBot = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gBot.transform.SetParent(guard.transform);
        gBot.transform.localScale = new Vector3(1.1f, 0.12f, 0.12f);
        gBot.transform.localPosition = new Vector3(0, -0.7f, 0);
        gBot.GetComponent<Renderer>().material = black;

        // 弹匣
        var mag = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mag.transform.SetParent(gunRoot);
        mag.transform.localScale = new Vector3(0.05f, 0.14f, 0.07f);
        mag.transform.localPosition = new Vector3(0, -0.12f, -0.08f);
        mag.GetComponent<Renderer>().material = black;

        // ---- 黑色手套（手掌 + 手指）----
        var palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        palm.transform.SetParent(gunRoot);
        palm.transform.localScale = new Vector3(0.1f, 0.13f, 0.06f);
        palm.transform.localRotation = Quaternion.Euler(-10, 0, 0);
        palm.transform.localPosition = new Vector3(0, -0.16f, -0.06f);
        palm.GetComponent<Renderer>().material = black;

        // 四指（弯曲握住握把）
        for (int i = 0; i < 4; i++)
        {
            var finger = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            finger.transform.SetParent(gunRoot);
            finger.transform.localScale = new Vector3(0.018f, 0.05f, 0.018f);
            finger.transform.localRotation = Quaternion.Euler(90, 0, 0);
            finger.transform.localPosition = new Vector3(-0.04f + i * 0.027f, -0.1f, 0.0f);
            finger.GetComponent<Renderer>().material = black;
        }
        // 拇指
        var thumb = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        thumb.transform.SetParent(gunRoot);
        thumb.transform.localScale = new Vector3(0.02f, 0.06f, 0.02f);
        thumb.transform.localRotation = Quaternion.Euler(0, 0, 60);
        thumb.transform.localPosition = new Vector3(0.06f, -0.08f, 0.02f);
        thumb.GetComponent<Renderer>().material = black;

        // 手腕
        var wrist = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wrist.transform.SetParent(gunRoot);
        wrist.transform.localScale = new Vector3(0.07f, 0.12f, 0.07f);
        wrist.transform.localRotation = Quaternion.Euler(90, 0, 20);
        wrist.transform.localPosition = new Vector3(0, -0.26f, 0.0f);
        wrist.GetComponent<Renderer>().material = black;

        // 枪口闪光
        muzzleFlash = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
        muzzleFlash.SetParent(gunRoot);
        muzzleFlash.localScale = new Vector3(0.08f, 0.08f, 0.08f);
        muzzleFlash.localPosition = new Vector3(0, 0.02f, 0.20f * len + 0.08f);
        var mfMat = new Material(Shader.Find("Standard"));
        mfMat.color = new Color(1f, 0.9f, 0.4f);
        mfMat.EnableKeyword("_EMISSION");
        mfMat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.2f));
        muzzleFlash.GetComponent<Renderer>().material = mfMat;
        muzzleFlash.gameObject.SetActive(false);
    }
}
