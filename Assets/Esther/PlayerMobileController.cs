using PinePie.SimpleJoystick;
using UnityEngine;

public class PlayerMobileController : MonoBehaviour
{
    [Header("UI References")]
    public JoystickController joystick;
    public GameObject boostButtonObject;

    [Header("Movement Settings")]
    public float normalSpeed = 3.5f;
    public float boostSpeed = 6f;
    public float turnSpeed = 720f;

    private CharacterController charController;
    private bool isBoosting = false;

    void Start()
    {
        charController = GetComponent<CharacterController>();

        // Enable mobile controls only on Android/iOS; hide & disable on Windows/PC
#if UNITY_ANDROID || UNITY_IOS
        if (joystick != null) joystick.gameObject.SetActive(true);
        if (boostButtonObject != null) boostButtonObject.SetActive(true);
#else
            if (joystick != null) joystick.gameObject.SetActive(false);
            if (boostButtonObject != null) boostButtonObject.SetActive(false);
            this.enabled = false;
#endif
    }

    public void StartBoost()
    {
        isBoosting = true;
    }

    public void StopBoost()
    {
        isBoosting = false;
    }

    void Update()
    {
        if (charController == null || joystick == null) return;

        Vector2 input = joystick.InputDirection;
        Vector3 moveDirection = new Vector3(input.x, 0f, input.y);

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            if (moveDirection.magnitude > 1f)
            {
                moveDirection.Normalize();
            }

            float currentSpeed = isBoosting ? boostSpeed : normalSpeed;
            charController.Move(moveDirection * currentSpeed * Time.deltaTime);

            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }
}