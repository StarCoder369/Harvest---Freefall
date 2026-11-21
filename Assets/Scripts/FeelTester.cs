
using UnityEngine;
using UnityEngine.InputSystem;

public class FeelTester : MonoBehaviour
{
    public float slowScale = 0.25f;

    public float hitstopTime = 0.08f;
    public float shakeForce = 1f;

    bool paused;

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.tKey.wasPressedThisFrame)
        {
            TimeManager.Instance.SetSlow(slowScale);
        }

        if (keyboard.tKey.wasReleasedThisFrame)
        {
            TimeManager.Instance.ClearSlow();
        }

        if (keyboard.pKey.wasPressedThisFrame)
        {
            paused = !paused;
            TimeManager.Instance.SetPaused(paused);
        }

        if (keyboard.gKey.wasPressedThisFrame)
        {
            TimeManager.Instance.Hitstop(hitstopTime);
        }

        if (keyboard.hKey.wasPressedThisFrame)
        {
            ScreenShake.Instance.Shake(shakeForce);
        }
    }
}
