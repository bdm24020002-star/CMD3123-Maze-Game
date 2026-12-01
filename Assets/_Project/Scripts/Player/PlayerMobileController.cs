using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMobileController : MonoBehaviour
{
    [Header("UI 引用")]
    public Joystick joystick;        // 拖入场景中的 Fixed Joystick
    public HoldButton boostButton;   // 拖入场景中的 BoostButton

    [Header("移动参数")]
    public float normalSpeed = 5f;   // 正常移动速度
    public float boostSpeed = 9f;    // 加速时的移动速度

    private Rigidbody2D rb;
    private Vector2 moveDirection;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // 1. 获取摇杆的水平和垂直输入（范围 -1 到 1）
        float moveX = joystick.Horizontal;
        float moveY = joystick.Vertical;
        moveDirection = new Vector2(moveX, moveY);

        // 防止斜向移动速度过快，限制最大向量长度为 1
        if (moveDirection.magnitude > 1f)
        {
            moveDirection.Normalize();
        }
    }

    void FixedUpdate()
    {
        // 2. 判断是否按住加速键，决定当前速度
        float currentSpeed = (boostButton != null && boostButton.isPressed) ? boostSpeed : normalSpeed;

        // 3. 移动角色（如果是 2D 游戏使用 Rigidbody2D）
        if (rb != null)
        {
            rb.linearVelocity = moveDirection * currentSpeed; // Unity 6 写法；若是旧版 Unity 请改为 rb.velocity
        }
        else
        {
            // 如果角色没有刚体，直接修改 Transform
            transform.Translate(moveDirection * currentSpeed * Time.fixedDeltaTime);
        }
    }
}