using UnityEngine;

public class Stompable : MonoBehaviour
{
    public int maxHealth = 2;

    int health;

    void Awake()
    {
        health = maxHealth;
    }

    public void TakeStomp(int damage)
    {
        health -= damage;

        if (health <= 0)
        {
            // ----- REMEMBER ------
            // I have to add better logic here, along with effects and stuff.
            gameObject.SetActive(false);
        }
    }

    public void Revive()
    {
        health = maxHealth;
        gameObject.SetActive(true);
    }
}
