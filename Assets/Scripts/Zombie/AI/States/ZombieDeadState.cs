using UnityEngine;

public class ZombieDeadState : IZombieState
{
    private readonly ZombieAI ai;

    public ZombieDeadState(ZombieAI ai)
    {
        this.ai = ai;
    }

    public void Enter()
    {
        Debug.Log("[ZOMBIE AI] State -> Dead");
        ai.SetChasingAnimation(false);
        ai.TriggerDeathAnimation();
        ai.DisableAIOnDeath();
    }

    public void Update() { }

    public void Exit() { }
}