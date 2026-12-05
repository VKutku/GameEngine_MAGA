using UnityEngine;

public class ZombieAttackState : IZombieState
{
    private readonly ZombieAI ai;

    public ZombieAttackState(ZombieAI ai)
    {
        this.ai = ai;
    }

    public void Enter()
    {
        Debug.Log("[ZOMBIE AI] State -> Attack");
        ai.StopMovement();
        ai.SetChasingAnimation(false);
    }

    public void Update()
    {
        if (!ai.HasValidTarget)
        {
            ai.StateMachine.ChangeState(ai.IdleState);
            return;
        }

        if (ai.Health.CurrentAttackDamage <= 0f || ai.GetDistanceToTarget() > ai.AttackRange)
        {
            if (ai.Health.IsCrawling)
            {
                ai.StateMachine.ChangeState(ai.CrawlState);
            }
            else
            {
                ai.StateMachine.ChangeState(ai.ChaseState);
            }
            return;
        }

        ai.FaceTarget();

        if (ai.CanAttack())
        {
            ai.PerformAttack();
        }
    }

    public void Exit() { }
}