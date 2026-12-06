using UnityEngine;

public class CameraTarget : MonoBehaviour
{
    public Transform player;
    public Rigidbody2D playerBody;
    public float fixedX = 0f;
    public float leadPerSpeed = 0.25f;
    public float maxLeadDown = 4f;
    public float maxLeadUp = 1.5f;
    public float leadSmoothing = 6f;
    public float lockSmoothing = 3f;

    float currentLead;
    bool locked;
    Vector2 lockPos;

    public void LockTo(Vector2 pos)
    {
        locked = true;
        lockPos = pos;
    }

    public void Unlock()
    {
        locked = false;
    }

    void LateUpdate()
    {
        if (locked)
        {
            float b = 1f - Mathf.Exp(-lockSmoothing * Time.unscaledDeltaTime);
            Vector3 p = Vector3.Lerp(transform.position, new Vector3(lockPos.x, lockPos.y, 0f), b);
            p.z = 0f;
            transform.position = p;
            return;
        }

        float targetLead = Mathf.Clamp(playerBody.linearVelocity.y * leadPerSpeed, -maxLeadDown, maxLeadUp);
        float blend = 1f - Mathf.Exp(-leadSmoothing * Time.unscaledDeltaTime);
        currentLead = Mathf.Lerp(currentLead, targetLead, blend);

        transform.position = new Vector3(fixedX, player.position.y + currentLead, 0f);
    }
}
