using UnityEngine;
using System;
using System.Collections.Generic;

public enum PowerUpType { Shield, Magnet, SlowMotion, DoubleGems, PathWidener }

public class PowerUpSystem : MonoBehaviour
{
    public static PowerUpSystem Instance { get; private set; }

    [Header("Base Durations (Level 1)")]
    public float baseDuration = 5f;

    [Tooltip("Seconds added per each upgrade level")]
    public float timeAddedPerLevel = 2f;

    private Dictionary<PowerUpType, float> activeTimers = new Dictionary<PowerUpType, float>();

    public bool IsShieldActive => GetRemainingTime(PowerUpType.Shield) > 0;
    public bool IsMagnetActive => GetRemainingTime(PowerUpType.Magnet) > 0;
    public bool IsSlowMotionActive => GetRemainingTime(PowerUpType.SlowMotion) > 0;
    public bool IsDoubleGemsActive => GetRemainingTime(PowerUpType.DoubleGems) > 0;
    public bool IsPathWidenerActive => GetRemainingTime(PowerUpType.PathWidener) > 0;

    public event Action<PowerUpType> OnPowerUpActivated;
    public event Action<PowerUpType> OnPowerUpDeactivated;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Update()
    {
        List<PowerUpType> keys = new List<PowerUpType>(activeTimers.Keys);
        foreach (var key in keys)
        {
            if (activeTimers[key] > 0)
            {
                activeTimers[key] -= Time.deltaTime;
                if (activeTimers[key] <= 0)
                {
                    activeTimers[key] = 0;
                    OnPowerUpDeactivated?.Invoke(key);
                }
            }
        }
    }

    public void ActivatePowerUp(PowerUpType type)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPowerUp();
        if (MissionManager.Instance != null) MissionManager.Instance.AddProgress(MissionType.UsePowerUps, 1);

        int level = SecurePrefs.GetInt("Upgrade_" + type.ToString(), 1);
        float totalDuration = baseDuration + ((level - 1) * timeAddedPerLevel);

        if (!activeTimers.ContainsKey(type) || activeTimers[type] <= 0)
        {
            activeTimers[type] = totalDuration;
            OnPowerUpActivated?.Invoke(type);
        }
        else
        {
            activeTimers[type] = totalDuration;
        }
    }

    public float GetRemainingTime(PowerUpType type)
    {
        return activeTimers.ContainsKey(type) ? activeTimers[type] : 0f;
    }

    public bool ConsumeShield()
    {
        if (IsShieldActive)
        {
            activeTimers[PowerUpType.Shield] = 0;
            OnPowerUpDeactivated?.Invoke(PowerUpType.Shield);
            return true;
        }
        return false;
    }
}