using UnityEngine;

public class BossArena : MonoBehaviour
{
    public Transform topAnchor;     // lines up with the bottom of the last checkpoint
    public Transform bossSpawn;
    public Transform cameraPoint;   // camera locks at this point here
    public float cameraSize = 13f;  // orthographic size that fits the whole room (hopefully the default I set is right)
}
