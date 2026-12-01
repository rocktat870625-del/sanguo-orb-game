using UnityEngine;

// 軍械鋪左側嘅 3D 積木公仔預覽：獨立相機 + RenderTexture，
// 換衫／褲／鞋／帽即刻改色，所見即所得。
public class OutfitPreview : MonoBehaviour
{
    public RenderTexture rt;
    Camera cam;
    Transform doll;
    Material hatMat, shirtMat, pantsMat, shoeMat, skinMat, darkMat, helmetMat, helmetTrimMat, plumeMat;
    GameObject hatBrim, hatCrown, helmetDome, helmetRim, helmetGuard, helmetVisor, helmetPlume;

    const int PREVIEW_LAYER = 31;
    const float OX = 100f; // 放遠離主場景，主相機 far clip 唔會見到

    public static OutfitPreview Create(Transform parent)
    {
        GameObject go = new GameObject("OutfitPreview");
        go.transform.SetParent(parent, false);
        OutfitPreview op = go.AddComponent<OutfitPreview>();
        op.Build();
        return op;
    }

    void Build()
    {
        // 材質（Unlit 色，預覽唔受場景黃昏光影響）
        hatMat = Mat(new Color(0.42f, 0.26f, 0.14f));
        shirtMat = Mat(new Color(0.72f, 0.14f, 0.12f));
        pantsMat = Mat(new Color(0.30f, 0.34f, 0.42f));
        shoeMat = Mat(new Color(0.14f, 0.10f, 0.08f));
        skinMat = Mat(new Color(0.86f, 0.66f, 0.48f));
        darkMat = Mat(new Color(0.12f, 0.09f, 0.07f));

        doll = new GameObject("Doll").transform;
        SetLayer(doll.gameObject);

        // 頭
        Part("Head", PrimitiveType.Cube, new Vector3(0f, 1.72f, 0f), new Vector3(0.42f, 0.44f, 0.40f), skinMat);
        Part("Hair", PrimitiveType.Cube, new Vector3(0f, 1.94f, -0.02f), new Vector3(0.44f, 0.10f, 0.42f), darkMat);
        // 五官
        Part("EyeL", PrimitiveType.Sphere, new Vector3(-0.10f, 1.75f, 0.205f), new Vector3(0.055f, 0.05f, 0.03f), darkMat);
        Part("EyeR", PrimitiveType.Sphere, new Vector3(0.10f, 1.75f, 0.205f), new Vector3(0.055f, 0.05f, 0.03f), darkMat);
        Part("Mustache", PrimitiveType.Cube, new Vector3(0f, 1.63f, 0.205f), new Vector3(0.20f, 0.045f, 0.03f), darkMat);

        // 帽（可 hidden）
        hatBrim = Part("HatBrim", PrimitiveType.Cylinder, new Vector3(0f, 1.99f, 0f), new Vector3(0.72f, 0.03f, 0.66f), hatMat);
        hatCrown = Part("HatCrown", PrimitiveType.Cylinder, new Vector3(0f, 2.11f, 0f), new Vector3(0.38f, 0.12f, 0.36f), hatMat);

        // 頭盔（可 hidden；同帽二選一）
        helmetMat = Mat(new Color(0.55f, 0.57f, 0.61f));
        helmetTrimMat = Mat(new Color(0.92f, 0.90f, 0.84f));
        plumeMat = Mat(new Color(0.80f, 0.16f, 0.10f));
        helmetDome = Part("HelmetDome", PrimitiveType.Sphere, new Vector3(0f, 1.96f, 0f), new Vector3(0.52f, 0.32f, 0.50f), helmetMat);
        helmetRim = Part("HelmetRim", PrimitiveType.Cylinder, new Vector3(0f, 1.86f, 0f), new Vector3(0.60f, 0.03f, 0.56f), helmetMat);
        helmetGuard = Part("HelmetGuard", PrimitiveType.Cube, new Vector3(0f, 1.73f, 0.21f), new Vector3(0.05f, 0.22f, 0.03f), helmetTrimMat);
        helmetVisor = Part("HelmetVisor", PrimitiveType.Cube, new Vector3(0f, 1.78f, 0.225f), new Vector3(0.34f, 0.08f, 0.03f), darkMat);
        helmetPlume = Part("HelmetPlume", PrimitiveType.Cube, new Vector3(0f, 2.19f, 0f), new Vector3(0.06f, 0.20f, 0.06f), plumeMat);
        helmetDome.SetActive(false); helmetRim.SetActive(false); helmetGuard.SetActive(false);
        helmetVisor.SetActive(false); helmetPlume.SetActive(false);

        // 衫（身＋袖＋手）
        Part("Shirt", PrimitiveType.Cube, new Vector3(0f, 1.18f, 0f), new Vector3(0.52f, 0.62f, 0.34f), shirtMat);
        Part("Collar", PrimitiveType.Cube, new Vector3(0f, 1.46f, 0.10f), new Vector3(0.30f, 0.12f, 0.08f), darkMat);
        for (int s = -1; s <= 1; s += 2)
        {
            Part("Sleeve" + s, PrimitiveType.Cube, new Vector3(0.34f * s, 1.18f, 0f), new Vector3(0.18f, 0.52f, 0.24f), shirtMat);
            Part("Hand" + s, PrimitiveType.Cube, new Vector3(0.34f * s, 0.86f, 0f), new Vector3(0.17f, 0.16f, 0.19f), skinMat);
        }

        // 褲（腰＋兩腿，靠埋唔留縫）
        Part("Waist", PrimitiveType.Cube, new Vector3(0f, 0.78f, 0f), new Vector3(0.48f, 0.24f, 0.32f), pantsMat);
        for (int s = -1; s <= 1; s += 2)
            Part("Leg" + s, PrimitiveType.Cube, new Vector3(0.12f * s, 0.44f, 0f), new Vector3(0.25f, 0.62f, 0.27f), pantsMat);

        // 鞋
        for (int s = -1; s <= 1; s += 2)
        {
            Part("Boot" + s, PrimitiveType.Cube, new Vector3(0.14f * s, 0.10f, 0.05f), new Vector3(0.24f, 0.20f, 0.36f), shoeMat);
            Part("BootToe" + s, PrimitiveType.Cube, new Vector3(0.14f * s, 0.08f, 0.20f), new Vector3(0.24f, 0.14f, 0.12f), shoeMat);
        }

        // 腰帶＋皮套
        Part("Belt", PrimitiveType.Cube, new Vector3(0f, 0.87f, 0f), new Vector3(0.51f, 0.08f, 0.35f), darkMat);
        Part("Holster", PrimitiveType.Cube, new Vector3(0.30f, 0.70f, 0.06f), new Vector3(0.12f, 0.28f, 0.14f), shoeMat);

        doll.position = new Vector3(OX, 0f, 0f);

        // 獨立相機
        GameObject camGO = new GameObject("OutfitPreviewCam");
        camGO.transform.SetParent(transform, false);
        cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.20f, 0.11f, 0.06f, 1f);
        cam.cullingMask = 1 << PREVIEW_LAYER;
        cam.fieldOfView = 34f;
        camGO.transform.position = new Vector3(OX, 1.22f, 4.6f);
        camGO.transform.LookAt(new Vector3(OX, 1.15f, 0f));

        rt = new RenderTexture(360, 500, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
    }

    Material Mat(Color c)
    {
        Material m = new Material(Shader.Find("Unlit/Color"));
        m.color = c;
        return m;
    }

    GameObject Part(string name, PrimitiveType t, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(doll, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().material = mat;
        Collider c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        SetLayer(g);
        return g;
    }

    void SetLayer(GameObject g)
    {
        g.layer = PREVIEW_LAYER;
        // Part 逐个设咗，呢度只处理 root
    }

    public void SetOutfit(Color hat, bool hatOn, Color shirt, Color pants, Color boots, Color helmet, string helmetKey)
    {
        hatMat.color = hat;
        shirtMat.color = shirt;
        pantsMat.color = pants;
        shoeMat.color = boots;
        helmetMat.color = helmet;
        bool hmOn = !string.IsNullOrEmpty(helmetKey) && helmetKey != "none";
        hatBrim.SetActive(hatOn && !hmOn);
        hatCrown.SetActive(hatOn && !hmOn);
        helmetDome.SetActive(hmOn);
        helmetRim.SetActive(hmOn);
        helmetGuard.SetActive(hmOn && (helmetKey == "iron" || helmetKey == "knight"));
        helmetVisor.SetActive(hmOn && helmetKey == "knight");
        helmetPlume.SetActive(hmOn && helmetKey == "knight");
        Render();
    }

    public void Render()
    {
        if (cam == null || rt == null) return;
        cam.targetTexture = rt;
        cam.Render();
    }

    void OnDestroy()
    {
        if (rt != null) { rt.Release(); Destroy(rt); }
    }
}
