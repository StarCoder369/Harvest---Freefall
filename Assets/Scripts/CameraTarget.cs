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

    float currentLead;

    void LateUpdate()
    {
        float targetLead = Mathf.Clamp(playerBody.linearVelocity.y * leadPerSpeed, -maxLeadDown, maxLeadUp);
        float blend = 1f - Mathf.Exp(-leadSmoothing * Time.unscaledDeltaTime);
        currentLead = Mathf.Lerp(currentLead, targetLead, blend);

        transform.position = new Vector3(fixedX, player.position.y + currentLead, 0f);
    }
}
