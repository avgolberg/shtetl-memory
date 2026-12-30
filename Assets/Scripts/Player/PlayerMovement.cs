using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 8f;
    [SerializeField] float accel = 12f;
    [SerializeField] float stopThreshold = 0.05f;

    [Header("Footsteps")]
    [SerializeField] float minSpeedForStep = 0.5f;     
    [SerializeField] float stepIntervalWalk = 0.7f;  
    [SerializeField] float stepIntervalRun = 0.45f;

    [Header("Running (Shift or the left trigger)")]
    [SerializeField] float runFactor = 1.7f;

    public static PlayerMovement Current { get; private set; }
    Vector2 moveInput;
    float Speed => moveSpeed * (Running ? runFactor : 1f);
    static bool Running => Keyboard.current?.shiftKey.isPressed == true || Gamepad.current?.leftTrigger.isPressed == true;
    Rigidbody2D rb;
    Animator animator;
    Vector3 baseScale;

    float stepTimer;
   
    public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;

    void Awake()
    {
        Current = this;
        baseScale = transform.localScale;
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }
    
    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    void Update()
    {
        if (PauseController.IsGamePaused)
        {
            if(rb.linearVelocity != Vector2.zero)
                rb.linearVelocity = Vector2.zero;

            animator.SetFloat("speed", 0f);
            stepTimer = 0f;
            return;
        }

        FlipSprite();
    }

    void FixedUpdate()
    {
        if (PauseController.IsGamePaused)
            return;

        Move();
        UpdateFootsteps();
    }

    void Move()
    {
        float targetX = moveInput.x * Speed;
        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetX, accel * Time.fixedDeltaTime);
        if (Mathf.Abs(newX) < stopThreshold) newX = 0f;

        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);

        float speed01 = Mathf.Clamp01(Mathf.Abs(rb.linearVelocity.x) / moveSpeed);
        animator.SetFloat("speed", speed01);
    }

    void UpdateFootsteps()
    {
        bool hasInput = Mathf.Abs(moveInput.x) > 0.01f;

        float speedAbs = Mathf.Abs(rb.linearVelocity.x);
        bool canStep = hasInput && speedAbs > minSpeedForStep;

        if (!canStep)
        {
            stepTimer = 0f;
            return;
        }

        float t = Mathf.Clamp01(speedAbs / moveSpeed);
        float interval = Mathf.Lerp(stepIntervalWalk, stepIntervalRun, t);

        stepTimer += Time.fixedDeltaTime;
        if (stepTimer >= interval)
        {
            stepTimer = 0f;
            PlayFootstep();
        }
    }

    //A talk begins: a step back to a natural distance, face to face (time runs, but walking is off)
    public void StandBeside(Transform other)
    {
        const float Distance = 2.9f;
        float side = transform.position.x < other.position.x ? -1 : 1;
        if (!Free(side)) side = -side;
        StartCoroutine(Step(other.position.x + side * Distance, -side));

        bool Free(float s)
        {
            float to = other.position.x + s * Distance - transform.position.x;
            foreach (RaycastHit2D hit in Physics2D.RaycastAll((Vector2)transform.position + Vector2.up * .5f, new Vector2(Mathf.Sign(to), 0), Mathf.Abs(to) + .8f))
                if (!hit.collider.isTrigger && hit.collider.attachedRigidbody == null) return false;
            return true;
        }
    }

    System.Collections.IEnumerator Step(float x, float facing)
    {
        if (Mathf.Abs(x - transform.position.x) > .3f && Mathf.Abs(x - transform.position.x) < 7f)
        {
            float from = transform.position.x, time = Mathf.Clamp(Mathf.Abs(x - from) / 9f, .12f, .6f);
            transform.localScale = new Vector2(Mathf.Sign(x - from) * Mathf.Abs(baseScale.x), baseScale.y);
            for (float t = 0; t < time; t += Time.unscaledDeltaTime)
            {
                rb.position = new Vector2(Mathf.Lerp(from, x, Mathf.SmoothStep(0, 1, t / time)), rb.position.y);
                animator.SetFloat("speed", .6f);
                yield return null;
            }
        }
        animator.SetFloat("speed", 0f);
        transform.localScale = new Vector2(facing * Mathf.Abs(baseScale.x), baseScale.y);
    }

    void FlipSprite()
    {
        float vx = rb.linearVelocity.x;
        if (Mathf.Abs(vx) > 0.001f)
            transform.localScale = new Vector2(Mathf.Sign(vx) * Mathf.Abs(baseScale.x), baseScale.y);
    }
    
    void PlayFootstep()
    {
        if (PauseController.IsGamePaused) return;
        SoundEffectManager.Play("Footstep", true);
    }
}
