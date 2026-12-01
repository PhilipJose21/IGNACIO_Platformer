using UnityEngine;

// Only job: read input, apply gravity, and move the player against CollisionManager.
public class PlayerController
{
    // Tweak these from EnhancedMeshGenerator or here.
    public float JumpSpeed = 15f;          // big launch speed = fast rise
    public float RiseGravityScale = 3f;    // extra gravity going up keeps the rise snappy
    public float FallGravityScale = 7.5f; // weak gravity going down = slow, floaty fall
    public float MaxFallSpeed = 20f;        // caps the descent speed
    public float AirSpeedMultiplier = 1f; // half speed while airborne

    public Vector3 Position => position;

    public float VelocityY => velocity.y;


    private const float GroundProbe = 0.05f;

    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float gravity;

    private Vector3 position;
    private Vector3 velocity;
    private bool isGrounded;

    public PlayerController(BoxWorld world, PlayerCameraFollow cameraFollow, Vector3 startPosition, float speed, float gravity)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;
        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        isGrounded = velocity.y <= 0f && IsBlocked(position + Vector3.down * GroundProbe);

        HandleJump();
        ApplyGravity(deltaTime);
        MoveHorizontal(deltaTime);
        MoveVertical(deltaTime);

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);
    }

    private void HandleJump()
    {
        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            velocity.y = JumpSpeed;
            isGrounded = false;
        }
    }

    private void ApplyGravity(float deltaTime)
    {
        if (isGrounded)
        {
            velocity.y = 0f;
            return;
        }

        float scale = velocity.y > 0f ? RiseGravityScale : FallGravityScale;
        velocity.y -= gravity * scale * deltaTime;
        velocity.y = Mathf.Max(velocity.y, -MaxFallSpeed);
    }

    private void MoveHorizontal(float deltaTime)
    {
        float input = 0f;
        if (Input.GetKey(KeyCode.A)) input -= 1f;
        if (Input.GetKey(KeyCode.D)) input += 1f;

        float currentSpeed = isGrounded ? speed : speed * AirSpeedMultiplier;

        Vector3 target = position;
        target.x += input * currentSpeed * deltaTime;

        if (!IsBlocked(target))
        {
            position.x = target.x;
        }
    }

    private void MoveVertical(float deltaTime)
    {
        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        if (IsBlocked(target))
        {
            velocity.y = 0f;
        }
        else
        {
            position.y = target.y;
        }
    }

    private bool IsBlocked(Vector3 proposedPosition)
    {
        return CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out _);
    }

    public void Bounce(float speed)
    {
        velocity.y = speed;
        isGrounded = false;
    }
}