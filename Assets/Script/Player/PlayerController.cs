using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraPivot;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float sprintSpeed = 6f;
    [SerializeField] private float sprintStaminaPerSecond = 15f;
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float gravity = -20f;

    [Header("Footstep Sound")]
    [Tooltip("발소리가 한 번 날 때까지 걷는 거리(m)")]
    [SerializeField, Min(0.1f)] private float walkStepDistance = 2f;
    [SerializeField, Min(0.1f)] private float sprintStepDistance = 2.2f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    private CharacterController controller;
    private PlayerStamina stamina;
    private PlayerEating eating;
    private PlayerStatusEffects effects;

    private Vector3 velocity;
    private float pitch;

    // 스태미나를 다 쓰면 Shift를 뗐다가 다시 누를 때까지 걷는다.
    private bool sprintExhausted;

    // 계단이나 경사에서 잠깐 떨어진 것은 착지로 보지 않는다.
    private const float MinAirTimeForLanding = 0.2f;

    private float stepProgress;
    private float airTime;
    private bool hasTouchedGround;

    private Vector3 knockbackMove; // 밀려날 방향과 전체 거리
    private float knockbackDuration;
    private float knockbackElapsed;
    private Bounds knockbackArea;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stamina = GetComponent<PlayerStamina>();
        eating = GetComponent<PlayerEating>();
        effects = GetComponent<PlayerStatusEffects>();
    }

    private void Start()
    {
        if (!UIFocus.IsOpen)
            UIFocus.SetCursorLocked(true);
    }

    private void Update()
    {
        HandleCursor();
        HandleLook();
        HandleMovement();
    }

    private void HandleCursor()
    {
        // 다른 창에 갔다 오면 커서가 풀려 있으므로 게임 화면을 클릭하면 다시 잠근다.
        if (!UIFocus.IsOpen &&
            !UIFocus.IsCursorHeld &&
            Cursor.lockState != CursorLockMode.Locked &&
            Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            UIFocus.SetCursorLocked(true);
        }
    }

    private void HandleLook()
    {
        if (UIFocus.IsOpen || Cursor.lockState != CursorLockMode.Locked || Mouse.current == null)
            return;

        ProfileData options = PlayerProfile.Data;
        Vector2 look = Mouse.current.delta.ReadValue() * (mouseSensitivity * options.mouse_sensitivity / 100f);

        if (options.invert_y)
            look.y = -look.y;

        transform.Rotate(Vector3.up * look.x);

        pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        Vector2 input = Vector2.zero;
        bool jump = false;
        bool sprint = false;

        if (Keyboard.current != null && !UIFocus.BlocksInput)
        {
            if (Keyboard.current.wKey.isPressed)
                input.y += 1f;

            if (Keyboard.current.sKey.isPressed)
                input.y -= 1f;

            if (Keyboard.current.aKey.isPressed)
                input.x -= 1f;

            if (Keyboard.current.dKey.isPressed)
                input.x += 1f;

            input = Vector2.ClampMagnitude(input, 1f);
            jump = Keyboard.current.spaceKey.wasPressedThisFrame;
            sprint = Keyboard.current.leftShiftKey.isPressed;
        }

        if (effects != null && effects.IsStunned)
        {
            input = Vector2.zero;
            jump = false;
        }

        bool isSprinting = UpdateSprint(sprint, input != Vector2.zero);
        float speed = (isSprinting ? sprintSpeed : walkSpeed) + PlayerRewards.Get(PlayerRewards.FeatherCharm);

        // 향신료를 먹으면 달릴 때만 빨라진다.
        if (isSprinting && effects != null)
            speed *= effects.SprintSpeedRate;

        if (effects != null)
            speed *= effects.MoveSpeedRate;

        if (eating != null)
            speed *= eating.MoveSpeedRate;

        Vector3 pushed = UpdateKnockback();
        Vector3 previousPosition = transform.position;

        Vector3 move =
            transform.right * input.x +
            transform.forward * input.y;

        // 아래로 움직이지 않는 Move를 부르면 isGrounded가 풀리므로 먼저 읽어 둔다.
        bool isGrounded = controller.isGrounded;

        if (pushed != Vector3.zero)
        {
            controller.Move(pushed);
            previousPosition = transform.position; // 밀려난 거리로는 발소리를 내지 않는다.
        }

        controller.Move(move * speed * Time.deltaTime);

        if (isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        if (isGrounded && jump)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            GameSoundPlayer.Play(GameSound.Jump);
        }

        velocity.y += gravity * Time.deltaTime;

        controller.Move(Vector3.up * velocity.y * Time.deltaTime);

        UpdateMoveSounds(transform.position - previousPosition, isSprinting);
    }

    /// <summary>
    /// 맞은 방향으로 정해진 거리만큼 밀려난다. 벽, 창살, 몬스터에 막히면 거기서 멈춘다.
    /// 열린 문으로 방 밖까지 밀려나지 않게 지금 있는 방 안에서만 민다. 문 사이에 서 있으면 밀지 않고 false.
    /// </summary>
    public bool Knockback(Vector3 direction, float distance, float seconds, float hopHeight)
    {
        direction.y = 0f;

        if (distance <= 0f || direction.sqrMagnitude < 0.0001f || !TryFindRoomArea(out knockbackArea))
            return false;

        knockbackMove = direction.normalized * distance;
        knockbackDuration = seconds;
        knockbackElapsed = 0f;

        if (controller.isGrounded)
            velocity.y = Mathf.Sqrt(hopHeight * -2f * gravity);

        return true;
    }

    /// <summary>몸이 문틀에 걸치지 않을 만큼 안쪽으로 줄인 현재 방의 범위</summary>
    private bool TryFindRoomArea(out Bounds area)
    {
        foreach (Room room in FindObjectsByType<Room>(FindObjectsSortMode.None))
        {
            if (!room.ContainsPosition(transform.position))
                continue;

            area = room.GetComponent<RoomBounds>().GetWorldBounds();
            area.Expand(new Vector3(-2f * controller.radius, 0f, -2f * controller.radius));
            return true;
        }

        area = default;
        return false;
    }

    /// <summary>이번 프레임에 밀려날 만큼. 처음에 빠르고 끝에서 느려진다.</summary>
    private Vector3 UpdateKnockback()
    {
        if (knockbackElapsed >= knockbackDuration)
            return Vector3.zero;

        float before = 1f - knockbackElapsed / knockbackDuration;
        knockbackElapsed = Mathf.Min(knockbackDuration, knockbackElapsed + Time.deltaTime);
        float after = 1f - knockbackElapsed / knockbackDuration;

        Vector3 from = transform.position;
        Vector3 to = from + knockbackMove * (before * before - after * after);

        // 이미 문 쪽에 가까이 있으면 그 자리보다 더 밖으로만 나가지 않게 한다.
        to.x = Mathf.Clamp(to.x, Mathf.Min(knockbackArea.min.x, from.x), Mathf.Max(knockbackArea.max.x, from.x));
        to.z = Mathf.Clamp(to.z, Mathf.Min(knockbackArea.min.z, from.z), Mathf.Max(knockbackArea.max.z, from.z));

        return to - from;
    }

    /// <summary>실제로 움직인 거리로 발소리를 내므로 벽에 막혀 제자리걸음을 하면 나지 않는다.</summary>
    private void UpdateMoveSounds(Vector3 moved, bool isSprinting)
    {
        if (!controller.isGrounded)
        {
            airTime += Time.deltaTime;
            return;
        }

        // 게임을 시작하며 바닥에 내려앉을 때는 소리를 내지 않는다.
        if (hasTouchedGround && airTime >= MinAirTimeForLanding)
        {
            GameSoundPlayer.Play(GameSound.Land);
            stepProgress = 0f;
        }

        hasTouchedGround = true;
        airTime = 0f;

        moved.y = 0f;

        // 멈췄다가 다시 걸으면 금방 첫 발소리가 나게 한다.
        if (moved.sqrMagnitude < 0.000001f)
        {
            stepProgress = 0.7f;
            return;
        }

        stepProgress += moved.magnitude / (isSprinting ? sprintStepDistance : walkStepDistance);

        if (stepProgress < 1f)
            return;

        stepProgress -= Mathf.Floor(stepProgress);

        // 같은 소리가 반복되는 느낌을 줄이려고 음높이를 조금씩 바꾼다.
        GameSoundPlayer.Play(GameSound.Footstep, Random.Range(0.94f, 1.06f));
    }

    private bool UpdateSprint(bool sprintHeld, bool isMoving)
    {
        if (!sprintHeld)
            sprintExhausted = false;

        if (!sprintHeld || !isMoving || sprintExhausted)
            return false;

        if (stamina == null)
            return true;

        if (!stamina.Drain(sprintStaminaPerSecond * Time.deltaTime))
            sprintExhausted = true;

        return !sprintExhausted;
    }
}
