using UnityEngine;

public class ZombieChaseState : IZombieState
{
    private readonly ZombieAI ai;

    public ZombieChaseState(ZombieAI ai)
    {
        this.ai = ai;
    }

    public void Enter()
    {
        Debug.Log("[ZOMBIE AI] State -> Chase");
        ai.ResumeMovement(ai.Health.CurrentMoveSpeed);
        ai.SetChasingAnimation(true);
        ai.SetCrawlingAnimation(false);
    }

    public void Update()
    {
        if (!ai.HasValidTarget)
        {
            ai.StateMachine.ChangeState(ai.IdleState);
            return;
        }

        float distance = ai.GetDistanceToTarget();

        if (distance > ai.LoseTargetRange)
        {
            ai.StateMachine.ChangeState(ai.IdleState);
            return;
        }

        if (distance <= ai.AttackRange && ai.Health.CurrentAttackDamage > 0f)
        {
            ai.StateMachine.ChangeState(ai.AttackState);
            return;
        }

        ai.MoveTowardsTarget();
    }

    public void Exit() { }
}