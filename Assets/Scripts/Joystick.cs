using UnityEngine;
using UnityEngine.UI;

public class Joystick : MonoBehaviour
{
    public Image bg;
    public Image handle;
    public Vector2 input = Vector2.zero;

    private Vector2 startPos;
    private float radius;

    void Start()
    {
        if (bg) { startPos = bg.rectTransform.position; radius = bg.rectTransform.sizeDelta.x * 0.5f; }
    }

    void Update()
    {
        input = Vector2.zero;
        if (Input.touchCount == 0) { ResetHandle(); return; }

        foreach (var t in Input.touches)
        {
            // 左手区域（屏幕左 35%）作为摇杆
            if (t.position.x < Screen.width * 0.35f)
            {
                Vector2 p = t.position;
                Vector2 delta = p - startPos;
                delta = Vector2.ClampMagnitude(delta, radius);
                input = delta / radius;
                if (handle) handle.rectTransform.position = startPos + delta;
            }
        }
    }

    void ResetHandle()
    {
        if (handle) handle.rectTransform.position = startPos;
    }
}
