using UnityEngine;

public class SpikeWall : MonoBehaviour
{
    public Transform player;
    public PlayerController playerController;
    public bool running;

    public float startSpeed = 1.4f;
    public float maxSpeed = 4.5f;
    public float acceleration = 0.012f;
    public float catchUpDistance = 45f;
    public float catchUpMult = 2.5f;

    public float shakeFar = 25f;
    public float shakeNear = 4f;
    public float maxShake = 0.5f;
    public float shakeInterval = 0.1f;

    float elapsed;
    float shakeTimer;

    public float Distance
    {
        get
        {
            return transform.position.y - player.position.y;
        }
    }

    public void SetTipY(float y)
    {
        Vector3 p = transform.position;
        p.y = y;
        transform.position = p;
    }

    void Update()
    {
        if (!running || player == null)
        {
            return;
        }

        float dt = Time.deltaTime;
        elapsed += dt;

        float speed = Mathf.Min(maxSpeed, startSpeed + acceleration * elapsed);

        if (Distance > catchUpDistance)
        {
            speed *= catchUpMult;
        }

        transform.position += Vector3.down * speed * dt;

        float d = Distance;

        if (d < shakeFar && ScreenShake.Instance != null)
        {
            shakeTimer -= dt;

            if (shakeTimer <= 0f)
            {
                float t = 1f - Mathf.InverseLerp(shakeNear, shakeFar, d);
                ScreenShake.Instance.Shake(maxShake * t * t);
                shakeTimer = shakeInterval;
            }
        }

        if (d <= 0f && playerController != null)
        {
            playerController.Kill();
        }
    }
}
