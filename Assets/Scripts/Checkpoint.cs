using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class Checkpoint : LevelChunk, IPoolable
{
    public Transform floorPoint;
    public float halfWidth = 12f;
    public float arrivalHeight = 3f;

    [Header("Open animation")]
    public Animator animator;
    public string openTrigger = "Open";
    public float openDelay = 0.6f;
    public Collider2D[] floorColliders;
    public GameObject[] hideOnOpen;
    public UnityEvent onOpen;

    public bool used;
    public bool isOpen;

    public float FloorY
    {
        get
        {
            return floorPoint != null ? floorPoint.position.y : bottomAnchor.position.y;
        }
    }

    public void OnSpawned()
    {
        StopAllCoroutines();
        used = false;
        isOpen = false;

        foreach (Collider2D c in floorColliders)
        {
            c.enabled = true;
        }

        foreach (GameObject g in hideOnOpen)
        {
            g.SetActive(true);
        }

        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;

        if (used || gm == null || gm.state != GameState.Playing)
        {
            return;
        }

        PlayerController p = gm.player;
        Vector2 pos = p.rb.position;

        bool inside = Mathf.Abs(pos.x - transform.position.x) < halfWidth + 1f &&
            pos.y < FloorY + arrivalHeight && pos.y > FloorY - 1f;

        if (inside && p.grounded)
        {
            used = true;
            gm.OnCheckpointReached(this);
        }
    }

    public void Open()
    {
        if (isOpen)
        {
            return;
        }

        isOpen = true;

        if (animator != null && openTrigger.Length > 0)
        {
            animator.SetTrigger(openTrigger);
        }

        onOpen.Invoke();
        StartCoroutine(OpenRoutine());
    }

    IEnumerator OpenRoutine()
    {
        yield return new WaitForSeconds(openDelay);

        foreach (Collider2D c in floorColliders)
        {
            c.enabled = false;
        }

        foreach (GameObject g in hideOnOpen)
        {
            g.SetActive(false);
        }
    }
}
