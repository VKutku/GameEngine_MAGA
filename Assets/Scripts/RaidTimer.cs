using System;
using UnityEngine;

public class RaidTimer : MonoBehaviour
{
    [Header("Raid Duration")]
    [SerializeField, Min(0f)] private float raidDurationMinutes = 10f;
    [SerializeField, Range(0, 59)] private int extraSeconds = 0;
    [SerializeField, Min(0f)] private float warningThresholdSeconds = 60f;
    [SerializeField] private bool autoStartOnPlay = true;

    private float totalSeconds;
    private float remainingSeconds;
    private bool isRunning;
    private bool isTimeUp;

    public float TotalSeconds => totalSeconds;
    public float RemainingSeconds => remainingSeconds;
    public float WarningThresholdSeconds => warningThresholdSeconds;
    public bool IsRunning => isRunning;
    public bool IsTimeUp => isTimeUp;

    public event Action<float> OnTimerUpdated;
    public event Action OnTimeUp;

    private void Awake()
    {
        totalSeconds = Mathf.Max(1f, raidDurationMinutes * 60f + extraSeconds);
        remainingSeconds = totalSeconds;
    }

    private void Start()
    {
        OnTimerUpdated?.Invoke(remainingSeconds);
        if (autoStartOnPlay)
            isRunning = true;
    }

    private void Update()
    {
        if (!isRunning || isTimeUp) return;

        remainingSeconds -= Time.deltaTime;
        if (remainingSeconds <= 0f)
        {
            remainingSeconds = 0f;
            isRunning = false;
            isTimeUp = true;
            OnTimerUpdated?.Invoke(remainingSeconds);
            OnTimeUp?.Invoke();
            return;
        }

        OnTimerUpdated?.Invoke(remainingSeconds);
    }

    public void StartTimer()
    {
        if (!isTimeUp) isRunning = true;
    }

    public void PauseTimer() => isRunning = false;

    public void ResetTimer()
    {
        totalSeconds = Mathf.Max(1f, raidDurationMinutes * 60f + extraSeconds);
        remainingSeconds = totalSeconds;
        isTimeUp = false;
        isRunning = autoStartOnPlay;
        OnTimerUpdated?.Invoke(remainingSeconds);
    }

    public string GetFormattedTime()
    {
        int total = Mathf.CeilToInt(remainingSeconds);
        int mins = total / 60;
        int secs = total % 60;
        return $"{mins:00}:{secs:00}";
    }
}
