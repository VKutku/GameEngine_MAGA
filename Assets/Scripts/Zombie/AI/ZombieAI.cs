using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(ZombieHealth))]
public class ZombieAI : MonoBehaviour
{
    [Header("Target Settings")]
    [SerializeField] private Transform target;

    [Header("Detection & Combat Ranges")]
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float loseTargetRange = 18f;
    [SerializeField] private float attackRange = 2f;

    [Header("Combat & Movement Settings")]
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float rotationSpeed = 8f;
    [SerializeField] private float pathUpdateInterval = 0.15f;

    [Header("Death Settings")]
    [SerializeField] private float deathDisableDelay = 2f;
    
    [Header("Animation Settings")]
    [SerializeField] private Animator animator;

    private static readonly int IsChasingHash = Animator.StringToHash("IsChasing");
    private static readonly int IsCrawlingHash = Animator.StringToHash("IsCrawling");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int BiteHash = Animator.StringToHash("Bite");
    private static readonly int CrawlSpeedHash = Animator.StringToHash("CrawlSpeed");

    public NavMeshAgent Agent { get; private set; }
    public ZombieHealth Health { get; private set; }
    public ZombieStateMachine StateMachine { get; private set; }

    public ZombieIdleState IdleState { get; private set; }
    public ZombieChaseState ChaseState { get; private set; }
    public ZombieAttackState AttackState { get; private set; }
    public ZombieCrawlState CrawlState { get; private set; }
    public ZombieDeadState DeadState { get; private set; }

    public float DetectionRange => detectionRange;
    public float LoseTargetRange => loseTargetRange;
    public float AttackRange => attackRange;
    public bool HasValidTarget => target != null && (targetHealth == null || !targetHealth.IsDead);
    public bool IsChasing => StateMachine != null && (StateMachine.CurrentState == ChaseState || StateMachine.CurrentState == CrawlState);
    public event Action OnAttacked;

    private PlayerHealth targetHealth;
    private float nextAttackTime = 0f;
    private float pathUpdateTimer = 0f;

    private void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        Health = GetComponent<ZombieHealth>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        StateMachine = new ZombieStateMachine();
        IdleState = new ZombieIdleState(this);
        ChaseState = new ZombieChaseState(this);
        AttackState = new ZombieAttackState(this);
        CrawlState = new ZombieCrawlState(this);
        DeadState = new ZombieDeadState(this);
    }

    private void OnEnable()
    {
        Health.OnMoveSpeedChanged += HandleMoveSpeedChanged;
        Health.OnStartedCrawling += HandleStartedCrawling;
        Health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        Health.OnMoveSpeedChanged -= HandleMoveSpeedChanged;
        Health.OnStartedCrawling -= HandleStartedCrawling;
        Health.OnDied -= HandleDied;
    }

    private void Start()
    {
        if (target == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                target = playerObj.transform;
            }
        }

        if (target != null)
        {
            targetHealth = target.GetComponent<PlayerHealth>();
        }

        Agent.speed = Health.CurrentMoveSpeed;
        StateMachine.Initialize(IdleState);
    }

    private void Update()
    {
        StateMachine.Update();
    }

    public float GetDistanceToTarget()
    {
        if (target == null) return Mathf.Infinity;
        return Vector3.Distance(transform.position, target.position);
    }

    public void StopMovement()
    {
        if (Agent == null || !Agent.enabled || !Agent.isOnNavMesh) return;

        Agent.isStopped = true;
        Agent.ResetPath();
    }

    public void ResumeMovement(float speed)
    {
        if (Agent == null || !Agent.enabled || !Agent.isOnNavMesh) return;

        Agent.speed = speed;
        Agent.isStopped = false;
        pathUpdateTimer = 0f;
    }

    public void MoveTowardsTarget()
    {
        if (target == null || Agent == null || !Agent.enabled || !Agent.isOnNavMesh) return;

        pathUpdateTimer -= Time.deltaTime;
        if (pathUpdateTimer <= 0f)
        {
            Agent.SetDestination(target.position);
            pathUpdateTimer = pathUpdateInterval;
        }
    }

    public void FaceTarget()
    {
        if (target == null) return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    public bool CanAttack()
    {
        return Time.time >= nextAttackTime;
    }

    public void PerformAttack()
    {
        nextAttackTime = Time.time + attackCooldown;

        OnAttacked?.Invoke();

        if (Health.HasNoArms)
        {
            TriggerBiteAnimation();
        }
        else
        {
            TriggerAttackAnimation();
        }

        if (targetHealth != null && !targetHealth.IsDead)
        {
            float damage = Health.CurrentAttackDamage;
            string attackType = Health.HasNoArms ? "Bit" : "Attacked";
            Debug.Log($"[ZOMBIE AI] {attackType} player for {damage} damage.");
            targetHealth.TakeDamage(damage);
        }
    }

    public void DisableAIOnDeath()
    {
        StopMovement();

        if (Agent != null)
        {
            Agent.enabled = false;
        }

        Collider[] remainingColliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in remainingColliders)
        {
            col.enabled = false;
        }

        StartCoroutine(DisableAfterDeathRoutine());
    }

    private IEnumerator DisableAfterDeathRoutine()
    {
        yield return new WaitForSeconds(deathDisableDelay);
        gameObject.SetActive(false);
    }

    private void HandleMoveSpeedChanged(float newSpeed)
    {
        if (Agent != null && Agent.enabled)
        {
            Agent.speed = newSpeed;
        }

        if (Health.IsCrawling)
        {
            float crawlAnimMultiplier = Health.DestroyedLegsCount >= 2 ? 0.5f : 1f;
            SetCrawlAnimationSpeed(crawlAnimMultiplier);
        }
    }

    private void HandleStartedCrawling()
    {
        if (Health.IsDead) return;

        SetCrawlingAnimation(true);
        SetCrawlAnimationSpeed(1f);

        if (StateMachine.CurrentState == ChaseState)
        {
            StateMachine.ChangeState(CrawlState);
        }
    }

    private void HandleDied()
    {
        StateMachine.ChangeState(DeadState);
    }

    public void SetChasingAnimation(bool isChasing)
    {
        if (animator != null)
        {
            animator.SetBool(IsChasingHash, isChasing);
        }
    }

    public void SetCrawlingAnimation(bool isCrawling)
    {
        if (animator != null)
        {
            animator.SetBool(IsCrawlingHash, isCrawling);
        }
    }

    public void TriggerAttackAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }
    }

    public void TriggerDeathAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger(DieHash);
        }
    }
    
    public void TriggerBiteAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger(BiteHash);
        }
    }

    public void SetCrawlAnimationSpeed(float speedMultiplier)
    {
        if (animator != null)
        {
            animator.SetFloat(CrawlSpeedHash, speedMultiplier);
        }
    } 

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, loseTargetRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}