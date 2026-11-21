using UnityEngine;
using UnityEngine.InputSystem;

public class FeelTester : MonoBehaviour
{
    public float slowScale = 0.25f;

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
    }
}
