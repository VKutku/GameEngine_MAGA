using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(ZombieHealth))]
public class ZombieAudio : MonoBehaviour
{
    [Header("Audio Clips")]
    [SerializeField] private AudioClip[] growlClips;
    [SerializeField] private AudioClip[] attackClips;
    [SerializeField] private AudioClip[] fleshHitClips;
    [SerializeField] private AudioClip limbSeverClip;
    [SerializeField] private AudioClip[] deathClips;

    [Header("Volume Settings")]
    [SerializeField, Range(0f, 1f)] private float idleGrowlVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float chaseGrowlVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float attackVolume = 0.75f;
    [SerializeField, Range(0f, 1f)] private float hitVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float limbSeverVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float deathVolume = 1f;

    [Header("Growl Timing & Anti-Spam")]
    [SerializeField] private Vector2 idleGrowlInterval = new Vector2(3.5f, 7.5f);
    [SerializeField] private Vector2 chaseGrowlInterval = new Vector2(2f, 4.5f);
    [SerializeField] private float globalGrowlCooldown = 0.45f;
    [SerializeField] private float hitSoundCooldown = 0.08f;

    [Header("3D Spatial & Pitch Settings")]
    [SerializeField] private float minDistance = 5f;
    [SerializeField] private float maxDistance = 32f;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.88f, 1.12f);

    private static float nextGlobalGrowlTime;

    private AudioSource audioSource;
    private ZombieHealth health;
    private ZombieAI zombieAI;
    private float growlTimer;
    private float nextHitSoundTime;
    private bool wasChasing;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        health = GetComponent<ZombieHealth>();
        zombieAI = GetComponent<ZombieAI>();

        Configure3DAudio();
    }

    private void Configure3DAudio()
    {
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = maxDistance;
    }

    private void OnEnable()
    {
        health.OnDamaged += HandleDamaged;
        health.OnLimbSevered += HandleLimbSevered;
        health.OnDied += HandleDied;

        if (zombieAI != null)
        {
            zombieAI.OnAttacked += HandleAttacked;
        }

        if (Time.time < nextGlobalGrowlTime - 10f)
        {
            nextGlobalGrowlTime = 0f;
        }

        wasChasing = false;
        growlTimer = Random.Range(0.5f, idleGrowlInterval.x);
    }

    private void OnDisable()
    {
        health.OnDamaged -= HandleDamaged;
        health.OnLimbSevered -= HandleLimbSevered;
        health.OnDied -= HandleDied;

        if (zombieAI != null)
        {
            zombieAI.OnAttacked -= HandleAttacked;
        }
    }

    private void Update()
    {
        if (health.IsDead) return;

        bool isChasing = zombieAI != null && zombieAI.IsChasing;

        // Immediately growl when spotting the player (Idle -> Chase/Crawl)
        if (isChasing && !wasChasing)
        {
            wasChasing = true;
            TryPlayGrowl(ignoreGlobalCooldown: true);
            ResetGrowlTimer(true);
            return;
        }

        wasChasing = isChasing;

        growlTimer -= Time.deltaTime;
        if (growlTimer <= 0f)
        {
            TryPlayGrowl(ignoreGlobalCooldown: false);
            ResetGrowlTimer(isChasing);
        }
    }

    private void TryPlayGrowl(bool ignoreGlobalCooldown)
    {
        if (growlClips == null || growlClips.Length == 0) return;
        if (!ignoreGlobalCooldown && Time.time < nextGlobalGrowlTime) return;

        bool isChasing = zombieAI != null && zombieAI.IsChasing;
        float volume = isChasing ? chaseGrowlVolume : idleGrowlVolume;

        PlayRandomClip(growlClips, volume);
        nextGlobalGrowlTime = Time.time + globalGrowlCooldown;
    }

    private void ResetGrowlTimer(bool isChasing)
    {
        Vector2 range = isChasing ? chaseGrowlInterval : idleGrowlInterval;
        growlTimer = Random.Range(range.x, range.y);
    }

    private void HandleAttacked()
    {
        if (health.IsDead) return;
        PlayRandomClip(attackClips, attackVolume);
    }

    private void HandleDamaged()
    {
        if (Time.time < nextHitSoundTime) return;

        nextHitSoundTime = Time.time + hitSoundCooldown;
        PlayRandomClip(fleshHitClips, hitVolume);
    }

    private void HandleLimbSevered()
    {
        if (limbSeverClip == null) return;

        audioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        audioSource.PlayOneShot(limbSeverClip, limbSeverVolume);
    }

    private void HandleDied()
    {
        audioSource.Stop();
        PlayRandomClip(deathClips, deathVolume);
    }

    private void PlayRandomClip(AudioClip[] clips, float volume)
    {
        if (clips == null || clips.Length == 0) return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        audioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        audioSource.PlayOneShot(clip, volume);
    }
}