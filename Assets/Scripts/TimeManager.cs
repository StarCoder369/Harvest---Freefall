using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance;

    public float baseFixedDelta = 0.02f;
    public float hitstopScale = 0.02f;
    public float slowRampIn = 0.08f;
    public float slowRampOut = 0.12f;

    float slowTarget = 1f;
    float slowCurrent = 1f;
    float hitstopTimer;
    bool paused;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDelta;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDelta;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        float ramp;
        if (slowTarget < slowCurrent)
        {
            ramp = slowRampIn;
        }
        else
        {
            ramp = slowRampOut;
        }

        slowCurrent = Mathf.MoveTowards(slowCurrent, slowTarget, dt / ramp);

        if (hitstopTimer > 0f)
        {
            hitstopTimer -= dt;
        }

        float scale = slowCurrent;

        if (hitstopTimer > 0f)
        {
            scale = Mathf.Min(scale, hitstopScale);
        }

        if (paused)
        {
            scale = 0f;
        }

        Time.timeScale = scale;

        if (scale > 0f)
        {
            Time.fixedDeltaTime = baseFixedDelta * Mathf.Max(scale, 0.01f);
        }
    }

    public void SetSlow(float scale)
    {
        slowTarget = Mathf.Clamp(scale, 0.01f, 1f);
    }

    public void ClearSlow()
    {
        slowTarget = 1f;
    }

    public void Hitstop(float seconds)
    {
        hitstopTimer = Mathf.Max(hitstopTimer, seconds);
    }

    public void SetPaused(bool value)
    {
        paused = value;
    }
}
