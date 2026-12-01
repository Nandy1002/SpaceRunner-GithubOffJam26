using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(PlayerState))]
public class DashAbility : MonoBehaviour, IAbility
{
    [Header("Dash")]
    [SerializeField, Min(0.01f)] private float dashDuration = 0.2f;
    [SerializeField, Min(0f)] private float dashCooldown = 0.5f;
    [SerializeField, Min(0f)] private float dashDistance = 10f;

    private Rigidbody rb;
    private PlayerState playerState;
    private bool isDashing;
    private float dashTimeRemaining;
    private float cooldownRemaining;
    private float currentDashSpeed;
    private Vector3 dashDirection;
    private PlayerStateEnum stateBeforeDash;
    private float exitSpeed;

    public bool IsActive => isDashing;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerState = GetComponent<PlayerState>();
    }

    private void Update()
    {
        if (InputManager.Instance != null && InputManager.Instance.DashPressedThisFrame)
        {
            TryStartDash();
        }
    }

    private void FixedUpdate()
    {
        if (cooldownRemaining > 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.fixedDeltaTime);
        }

        if (!isDashing)
        {
            return;
        }

        dashTimeRemaining -= Time.fixedDeltaTime;

<<<<<<< Updated upstream
        Vector3 velocity = rb.linearVelocity;
        velocity.x = dashDirection.x * currentDashSpeed;
        velocity.z = dashDirection.z * currentDashSpeed;
        rb.linearVelocity = velocity;
=======
        // Obstacle sweep check before advancing to prevent wall penetration / clipping
        if (playerCapsule != null)
        {
            Vector3 center = transform.TransformPoint(playerCapsule.center);
            Vector3 scale = transform.lossyScale;
            float radius = playerCapsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float halfHeight = Mathf.Max(0f, playerCapsule.height * Mathf.Abs(scale.y) * 0.5f - radius);
            Vector3 capsuleUp = transform.up;
            Vector3 point1 = center + capsuleUp * halfHeight;
            Vector3 point2 = center - capsuleUp * halfHeight;
            float castRadius = radius * 0.95f;

            if (Physics.CapsuleCast(point1, point2, castRadius, dashDirection, out RaycastHit hit,
                    stepDistance + 0.1f, obstacleLayerMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.transform != transform && !hit.transform.IsChildOf(transform))
                {
                    // Stop dash cleanly at the obstacle contact without penetrating
                    float safeDistance = Mathf.Max(0f, hit.distance - 0.05f);
                    rb.position += dashDirection * safeDistance;
                    EndDash();

                    // Strip any forward velocity into the wall
                    Vector3 v = rb.linearVelocity;
                    float velIntoWall = Vector3.Dot(v, dashDirection);
                    if (velIntoWall > 0f)
                    {
                        v -= dashDirection * velIntoWall;
                    }
                    rb.linearVelocity = v;
                    return;
                }
            }
        }

        // Clamp vertical velocity along gravity up so depenetration impulses cannot build up into a super jump
        Vector3 verticalVel = Vector3.Project(rb.linearVelocity, gravityUp);
        if (Vector3.Dot(verticalVel, gravityUp) > 0f)
        {
            verticalVel = Vector3.zero;
        }

        rb.linearVelocity = dashDirection * currentDashSpeed + verticalVel;
>>>>>>> Stashed changes

        if (dashTimeRemaining <= 0f)
        {
            EndDash();
        }
    }

    private void TryStartDash()
    {
        if (isDashing || cooldownRemaining > 0f || !CanDashFromState(playerState.GetCurrentState()))
        {
            return;
        }

        Vector2 moveInput = InputManager.Instance.Move;
        Vector3 localDirection = new Vector3(moveInput.x, 0f, moveInput.y);
        dashDirection = localDirection.sqrMagnitude > 0.01f
            ? transform.TransformDirection(localDirection).normalized
            : transform.forward;
        dashDirection = Vector3.ProjectOnPlane(dashDirection, Vector3.up).normalized;
        currentDashSpeed = dashDistance / dashDuration;

        exitSpeed = Mathf.Max(Vector3.ProjectOnPlane(rb.linearVelocity, gravityUp).magnitude,
            playerController != null ? playerController.walkSpeed : 0f);
        stateBeforeDash = playerState.GetCurrentState();
        isDashing = true;
        dashTimeRemaining = dashDuration;
        cooldownRemaining = dashCooldown;
        playerState.SetCurrentState(PlayerStateEnum.Dashing);
    }

    private bool CanDashFromState(PlayerStateEnum state)
    {
        return state == PlayerStateEnum.Idle
            || state == PlayerStateEnum.Walk
            || state == PlayerStateEnum.Run
            || state == PlayerStateEnum.OnAir
            || state == PlayerStateEnum.Crouch;
    }

    private void EndDash()
    {
        isDashing = false;
        dashTimeRemaining = 0f;

<<<<<<< Updated upstream
        if (playerState.IsInState(PlayerStateEnum.Dashing))
=======
        // Ensure vertical velocity along gravity up is clamped so player does not launch into sky
        Vector3 gravityUp = GravityUp;
        Vector3 vert = Vector3.Project(rb.linearVelocity, gravityUp);
        if (Vector3.Dot(vert, gravityUp) > 3f)
        {
            vert = gravityUp * 3f;
        }

        // Return to the pre-dash speed so air control does not carry the burst speed onward.
        Vector3 horizontal = Vector3.ProjectOnPlane(rb.linearVelocity, gravityUp);
        if (horizontal.magnitude > exitSpeed)
        {
            horizontal = horizontal.normalized * exitSpeed;
        }
        rb.linearVelocity = horizontal + vert;

        if (playerState != null && playerState.IsInState(PlayerStateEnum.Dashing))
>>>>>>> Stashed changes
        {
            playerState.SetCurrentState(stateBeforeDash);
        }
    }

    private void OnDisable()
    {
        if (isDashing)
        {
            EndDash();
        }
        cooldownRemaining = 0;
    }
}
