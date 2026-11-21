using Unity.Cinemachine;
using UnityEngine;

public class ScreenShake : MonoBehaviour
{
    public static ScreenShake Instance;

    public CinemachineImpulseSource source;

    void Awake()
    {
        Instance = this;
    }

    public void Shake(float force)
    {
        source.GenerateImpulseWithForce(force);
    }
}
