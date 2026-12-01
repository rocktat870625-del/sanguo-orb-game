using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float sprintSpeed = 8f;
    public float jumpSpeed = 6f;
    public float gravity = 18f;
    public float mouseSensitivity = 2f;
    public float lookXLimit = 80f;

    [Header("References")]
    public Camera playerCamera;
    public Joystick moveJoystick;

    private CharacterController controller;
    private Vector3 moveDir = Vector3.zero;
    private float rotationX = 0f;
    private bool canMove = true;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        if (!canMove) return;

        // ---- 键盘 ----
        float inputX = Input.GetAxis("Horizontal");
        float inputY = Input.GetAxis("Vertical");

        // ---- 手机摇杆叠加 ----
        if (moveJoystick != null)
        {
            inputX += moveJoystick.input.x;
            inputY += moveJoystick.input.y;
        }

        inputX = Mathf.Clamp(inputX, -1f, 1f);
        inputY = Mathf.Clamp(inputY, -1f, 1f);

        bool sprint = Input.GetKey(KeyCode.LeftShift);
        float speed = sprint ? sprintSpeed : moveSpeed;

        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        float curSpeedX = speed * inputY;
        float curSpeedY = speed * inputX;
        float moveDirY = moveDir.y;

        moveDir = (forward * curSpeedX) + (right * curSpeedY);
        moveDir.y = moveDirY;

        if (Input.GetButtonDown("Jump") && controller.isGrounded)
        {
            moveDir.y = jumpSpeed;
        }

        moveDir.y -= gravity * Time.deltaTime;
        controller.Move(moveDir * Time.deltaTime);

        // ---- 鼠标转视角（桌面）----
        if (Input.GetMouseButton(1) || Input.GetMouseButton(0) == false && Application.isEditor == false)
        {
            // 桌面拖拽看：按住右键转视角
        }
        float mx = Input.GetAxis("Mouse X");
        float my = Input.GetAxis("Mouse Y");
        if (mx != 0 || my != 0)
        {
            rotationX += -my * mouseSensitivity;
            rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);
            playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
            transform.rotation *= Quaternion.Euler(0, mx * mouseSensitivity, 0);
        }

        // 触屏拖拽看（手机）
        TouchLook();
    }

    private Vector2 lastTouch;
    private bool touching;
    void TouchLook()
    {
        if (Input.touchCount == 0) { touching = false; return; }
        // 用非 UI 的手指做视角
        foreach (var t in Input.touches)
        {
            if (t.position.x < Screen.width * 0.35f) continue; // 左手区域留给摇杆
            if (!touching)
            {
                lastTouch = t.position;
                touching = true;
            }
            else
            {
                Vector2 d = t.position - lastTouch;
                lastTouch = t.position;
                rotationX += -d.y * mouseSensitivity * 0.4f;
                rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);
                playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
                transform.rotation *= Quaternion.Euler(0, d.x * mouseSensitivity * 0.4f, 0);
            }
        }
    }
}
