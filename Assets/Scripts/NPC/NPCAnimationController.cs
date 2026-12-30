using UnityEngine;

public class NPCAnimationController : MonoBehaviour
{
    public enum AnimState
    {
        Idle = 0, Walk = 1, Run = 2, Dizzy = 3, Sit = 4, SitSwing = 5, IdleCasC = 6
    }

    private Animator animator;
    [SerializeField] private AnimState defaultIdleState = AnimState.Idle;
    [SerializeField] private AnimState moveState = AnimState.Walk;

    private static readonly int AnimStateHash = Animator.StringToHash("animState");

    public AnimState DefaultIdleState => defaultIdleState;
    public AnimState MoveState => moveState;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        SetIdle();
    }

    public void SetState(AnimState state)
    {
        //A character-kit body with its own controller (e.g. Oksana's) has no animState: it keeps its own idle
        //instead of logging a warning every physics frame
        if (!HasStateParameter()) return;
        animator.SetInteger(AnimStateHash, (int)state);
    }

    private bool? hasStateParameter;

    private bool HasStateParameter()
    {
        if (hasStateParameter == null && animator != null && animator.runtimeAnimatorController != null)
        {
            hasStateParameter = System.Array.Exists(animator.parameters,
                p => p.nameHash == AnimStateHash && p.type == AnimatorControllerParameterType.Int);
        }
        return hasStateParameter == true;
    }

    public void SetDefaultIdleState(AnimState state, bool applyNow = true)
    {
        defaultIdleState = state;

        if (applyNow)
            SetIdle();
    }

    public void SetIdle()
    {
        SetState(defaultIdleState);
    }

    public void SetMove()
    {
        SetState(moveState);
    }
}