using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float runSpeedMultiplier = 1.5f;
    private Rigidbody2D rb;
    private Animator anim;
    private Vector2 moveInput;
    private bool isRunning;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        moveInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        ).normalized;
        UpdateFacingX(moveInput.x);
        isRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (anim != null)
        {
            anim.SetFloat("Speed", moveInput.magnitude * (isRunning ? runSpeedMultiplier : 1f));
            bool isMoving = moveInput.sqrMagnitude > 0f;
            bool isRunningNow = isMoving && isRunning;
            anim.SetBool("IsWalking", isMoving && !isRunningNow);
            anim.SetBool("IsRunning", isRunningNow);
        }
    }

    void FixedUpdate()
    {
        float currentSpeed = isRunning ? moveSpeed * runSpeedMultiplier : moveSpeed;
        rb.linearVelocity = moveInput * currentSpeed;
    }

    private void UpdateFacingX(float directionX)
    {
        if (Mathf.Abs(directionX) < 0.05f)
            return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (directionX < 0f ? -1f : 1f);
        transform.localScale = scale;
    }

    public void IncreaseMoveSpeed(float amount)
    {
        moveSpeed += Mathf.Max(0f, amount);
    }

    public void DecreaseMoveSpeed(float amount)
    {
        moveSpeed -= Mathf.Max(0f, amount);
    }
}
