using UnityEngine;

public class ZombieIdleState : IZombieState
{
    private readonly ZombieAI ai;

    public ZombieIdleState(ZombieAI ai)
    {
        this.ai = ai;
    }

    public void Enter()
    {
        Debug.Log("[ZOMBIE AI] State -> Idle");
        ai.StopMovement();
        ai.SetChasingAnimation(false);
        ai.SetCrawlingAnimation(ai.Health.IsCrawling);
    }

    public void Update()
    {
        if (!ai.HasValidTarget) return;

        if (ai.GetDistanceToTarget() <= ai.DetectionRange)
        {
            if (ai.Health.IsCrawling)
            {
                ai.StateMachine.ChangeState(ai.CrawlState);
            }
            else
            {
                ai.StateMachine.ChangeState(ai.ChaseState);
            }
        }
    }

    public void Exit() { }
}