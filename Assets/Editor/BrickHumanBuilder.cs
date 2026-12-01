#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

// Builds a detailed cowboy brick figure out of primitives.
// Used by BuildScript.SetupScene to create the enemy prefab.
// Every material is saved as an asset so prefab instances never go magenta.
public static class BrickHumanBuilder
{
    public static GameObject Build(string name, Color bodyColor, Color headColor)
    {
        GameObject root = new GameObject(name);

        string matDir = "Assets/Materials";
        if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder("Assets", "Materials");

        Material bodyMat  = Mat(matDir + "/BrickBody.mat",      bodyColor,                     0.22f, 0f);
        Material bodyDark = Mat(matDir + "/BrickDark.mat",      Shade(bodyColor, 0.50f),       0.18f, 0f);
        Material skinMat  = Mat(matDir + "/BrickHead.mat",      headColor,                     0.38f, 0f);
        Material skinDk   = Mat(matDir + "/BrickSkinDark.mat",  Shade(headColor, 0.80f),       0.32f, 0f);
        Material hairMat  = Mat(matDir + "/BrickHair.mat",      new Color(0.14f, 0.09f, 0.06f), 0.30f, 0f);
        Material hatMat   = Mat(matDir + "/BrickHat.mat",       new Color(0.31f, 0.20f, 0.12f), 0.28f, 0f);
        Material bandMat  = Mat(matDir + "/BrickHatBand.mat",   new Color(0.07f, 0.06f, 0.05f), 0.20f, 0f);
        Material bootMat  = Mat(matDir + "/BrickBoot.mat",      new Color(0.15f, 0.11f, 0.09f), 0.32f, 0f);
        Material metalMat = Mat(matDir + "/BrickMetal.mat",     new Color(0.74f, 0.75f, 0.78f), 0.80f, 0.85f);
        Material whiteMat = Mat(matDir + "/BrickWhite.mat",     new Color(0.96f, 0.96f, 0.93f), 0.65f, 0f);
        Material faceMat  = Mat(matDir + "/BrickFace.mat",      new Color(0.05f, 0.05f, 0.06f), 0.55f, 0f);
        Material shirtMat = Mat(matDir + "/BrickShirt.mat",     new Color(0.80f, 0.76f, 0.64f), 0.24f, 0f);
        Material scarfMat = Mat(matDir + "/BrickScarf.mat",     new Color(0.58f, 0.13f, 0.11f), 0.26f, 0f);

        // ---------- LEGS / BOOTS ----------
        for (int s = -1; s <= 1; s += 2)
        {
            string tag = s < 0 ? "_L" : "_R";
            float x = 0.13f * s;
            Part(root, "Boot" + tag, PrimitiveType.Cube, new Vector3(x, 0.10f, 0.03f),
                 new Vector3(0.22f, 0.20f, 0.34f), bootMat);
            Part(root, "BootToe" + tag, PrimitiveType.Cube, new Vector3(x, 0.055f, 0.22f),
                 new Vector3(0.22f, 0.11f, 0.12f), bootMat);
            Part(root, "Heel" + tag, PrimitiveType.Cube, new Vector3(x, 0.035f, -0.10f),
                 new Vector3(0.20f, 0.07f, 0.10f), bodyDark);
            Part(root, "Shin" + tag, PrimitiveType.Cube, new Vector3(x, 0.38f, 0f),
                 new Vector3(0.19f, 0.40f, 0.21f), bodyDark);
            Part(root, "Knee" + tag, PrimitiveType.Sphere, new Vector3(x, 0.58f, 0.01f),
                 new Vector3(0.19f, 0.15f, 0.20f), bodyDark);
            Part(root, "Thigh" + tag, PrimitiveType.Cube, new Vector3(x, 0.81f, 0f),
                 new Vector3(0.21f, 0.44f, 0.23f), bodyDark);
        }

        // ---------- WAIST / BELT ----------
        Part(root, "Belt", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f),
             new Vector3(0.47f, 0.13f, 0.29f), bootMat);
        Part(root, "Buckle", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0.155f),
             new Vector3(0.11f, 0.09f, 0.03f), metalMat);
        for (int i = 0; i < 3; i++)
        {
            Part(root, "Bullet_" + i, PrimitiveType.Cylinder,
                 new Vector3(-0.17f + i * 0.09f, 1.20f, 0.16f),
                 new Vector3(0.035f, 0.055f, 0.035f), metalMat, new Vector3(0f, 0f, -22f));
        }

        // ---------- TORSO: shirt + waistcoat + coat tails ----------
        Part(root, "Shirt", PrimitiveType.Cube, new Vector3(0f, 1.28f, 0.04f),
             new Vector3(0.18f, 0.42f, 0.20f), shirtMat);
        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, "Vest" + (s < 0 ? "_L" : "_R"), PrimitiveType.Cube,
                 new Vector3(0.15f * s, 1.28f, 0.02f),
                 new Vector3(0.16f, 0.43f, 0.28f), bodyMat);
            Part(root, "Collar" + (s < 0 ? "_L" : "_R"), PrimitiveType.Cube,
                 new Vector3(0.13f * s, 1.47f, 0.06f),
                 new Vector3(0.14f, 0.11f, 0.22f), bodyDark, new Vector3(0f, 0f, 12f * s));
            Part(root, "CoatTail" + (s < 0 ? "_L" : "_R"), PrimitiveType.Cube,
                 new Vector3(0.14f * s, 0.97f, -0.14f),
                 new Vector3(0.22f, 0.24f, 0.10f), bodyMat);
        }
        Part(root, "VestBack", PrimitiveType.Cube, new Vector3(0f, 1.28f, -0.12f),
             new Vector3(0.46f, 0.43f, 0.09f), bodyMat);
        Part(root, "Scarf", PrimitiveType.Cube, new Vector3(0f, 1.44f, 0.175f),
             new Vector3(0.30f, 0.15f, 0.06f), scarfMat);
        Part(root, "ScarfKnot", PrimitiveType.Cube, new Vector3(0f, 1.37f, 0.20f),
             new Vector3(0.12f, 0.12f, 0.07f), scarfMat);
        Part(root, "ScarfTip", PrimitiveType.Cube, new Vector3(0f, 1.28f, 0.20f),
             new Vector3(0.13f, 0.13f, 0.05f), scarfMat, new Vector3(0f, 0f, 45f));

        // ---------- ARMS ----------
        for (int s = -1; s <= 1; s += 2)
        {
            string tag = s < 0 ? "_L" : "_R";
            float x = 0.32f * s;
            Part(root, "Shoulder" + tag, PrimitiveType.Sphere, new Vector3(x, 1.43f, 0f),
                 new Vector3(0.22f, 0.19f, 0.23f), bodyMat);
            Part(root, "UpperArm" + tag, PrimitiveType.Cube, new Vector3(0.34f * s, 1.25f, 0f),
                 new Vector3(0.16f, 0.32f, 0.17f), bodyMat);
            Part(root, "Elbow" + tag, PrimitiveType.Sphere, new Vector3(0.36f * s, 1.08f, 0.01f),
                 new Vector3(0.15f, 0.14f, 0.15f), bodyDark);
            Part(root, "Forearm" + tag, PrimitiveType.Cube, new Vector3(0.37f * s, 0.93f, 0.02f),
                 new Vector3(0.15f, 0.27f, 0.16f), bodyMat);
            Part(root, "Cuff" + tag, PrimitiveType.Cube, new Vector3(0.37f * s, 0.80f, 0.02f),
                 new Vector3(0.18f, 0.07f, 0.19f), bodyDark);
            Part(root, "Hand" + tag, PrimitiveType.Sphere, new Vector3(0.37f * s, 0.71f, 0.03f),
                 new Vector3(0.15f, 0.15f, 0.14f), skinMat);
        }

        // gun holster + revolver on right hip
        Part(root, "Holster", PrimitiveType.Cube, new Vector3(0.33f, 0.89f, 0.13f),
             new Vector3(0.17f, 0.25f, 0.11f), bootMat);
        Part(root, "GunBarrel", PrimitiveType.Cube, new Vector3(0.37f, 0.81f, 0.20f),
             new Vector3(0.06f, 0.12f, 0.21f), metalMat);
        Part(root, "GunGrip", PrimitiveType.Cube, new Vector3(0.37f, 0.72f, 0.13f),
             new Vector3(0.07f, 0.13f, 0.08f), bootMat);
        Part(root, "GunTrigger", PrimitiveType.Cube, new Vector3(0.37f, 0.75f, 0.19f),
             new Vector3(0.03f, 0.05f, 0.06f), metalMat);

        // ---------- HEAD ----------
        Part(root, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 1.53f, 0f),
             new Vector3(0.15f, 0.06f, 0.15f), skinMat);
        Part(root, "Head", PrimitiveType.Cube, new Vector3(0f, 1.70f, 0f),
             new Vector3(0.38f, 0.36f, 0.34f), skinMat);
        Part(root, "HairBack", PrimitiveType.Cube, new Vector3(0f, 1.78f, -0.15f),
             new Vector3(0.36f, 0.22f, 0.08f), hairMat);
        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, "HairSide" + (s < 0 ? "_L" : "_R"), PrimitiveType.Cube,
                 new Vector3(0.18f * s, 1.73f, -0.07f),
                 new Vector3(0.06f, 0.25f, 0.19f), hairMat);
            Part(root, "Ear" + (s < 0 ? "_L" : "_R"), PrimitiveType.Sphere,
                 new Vector3(0.20f * s, 1.68f, 0f),
                 new Vector3(0.08f, 0.11f, 0.07f), skinDk);
            Part(root, "Brow" + (s < 0 ? "_L" : "_R"), PrimitiveType.Cube,
                 new Vector3(0.09f * s, 1.765f, 0.176f),
                 new Vector3(0.10f, 0.024f, 0.02f), hairMat, new Vector3(0f, 0f, -4f * s));
            Part(root, "EyeWhite" + (s < 0 ? "_L" : "_R"), PrimitiveType.Sphere,
                 new Vector3(0.088f * s, 1.708f, 0.176f),
                 new Vector3(0.064f, 0.043f, 0.020f), whiteMat);
            Part(root, "Pupil" + (s < 0 ? "_L" : "_R"), PrimitiveType.Sphere,
                 new Vector3(0.084f * s, 1.703f, 0.190f),
                 new Vector3(0.028f, 0.032f, 0.014f), faceMat);
            Part(root, "Glint" + (s < 0 ? "_L" : "_R"), PrimitiveType.Sphere,
                 new Vector3(0.072f * s, 1.716f, 0.198f),
                 new Vector3(0.012f, 0.012f, 0.008f), whiteMat);
            Part(root, "Mustache" + (s < 0 ? "_L" : "_R"), PrimitiveType.Cube,
                 new Vector3(0.060f * s, 1.615f, 0.179f),
                 new Vector3(0.09f, 0.024f, 0.02f), hairMat, new Vector3(0f, 0f, 6f * s));
        }
        Part(root, "Nose", PrimitiveType.Cube, new Vector3(0f, 1.665f, 0.187f),
             new Vector3(0.07f, 0.09f, 0.07f), skinDk);
        Part(root, "Mouth", PrimitiveType.Cube, new Vector3(0f, 1.583f, 0.176f),
             new Vector3(0.12f, 0.026f, 0.02f), faceMat);
        Part(root, "Beard", PrimitiveType.Cube, new Vector3(0f, 1.545f, 0.158f),
             new Vector3(0.18f, 0.055f, 0.045f), hairMat);

        // ---------- COWBOY HAT ----------
        Part(root, "HatBrim", PrimitiveType.Cylinder, new Vector3(0f, 1.895f, 0f),
             new Vector3(0.76f, 0.016f, 0.70f), hatMat);
        Part(root, "HatBand", PrimitiveType.Cylinder, new Vector3(0f, 1.922f, 0f),
             new Vector3(0.37f, 0.020f, 0.35f), bandMat);
        Part(root, "HatCrown", PrimitiveType.Cylinder, new Vector3(0f, 1.975f, 0f),
             new Vector3(0.36f, 0.055f, 0.34f), hatMat);
        Part(root, "HatTop", PrimitiveType.Cylinder, new Vector3(0f, 2.030f, 0f),
             new Vector3(0.31f, 0.010f, 0.29f), hatMat);

        // ---------- COLLIDER ----------
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 1.03f, 0f);
        bc.size = new Vector3(0.72f, 2.12f, 0.55f);

        return root;
    }

    static Color Shade(Color c, float k)
    {
        return new Color(c.r * k, c.g * k, c.b * k, 1f);
    }

    static Material Mat(string path, Color color, float smooth, float metallic)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Part(GameObject parent, string name, PrimitiveType type,
        Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default(Vector3))
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent.transform);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localEulerAngles = euler;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        Collider c = g.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
        return g;
    }
}
#endif
