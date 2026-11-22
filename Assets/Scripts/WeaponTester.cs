using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponTester : MonoBehaviour
{
    public PlayerCombat combat;
    public WeaponData[] weapons;

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        for (int i = 0; i < weapons.Length && i < 9; i++)
        {
            Key key = (Key)((int)Key.Digit1 + i);

            if (keyboard[key].wasPressedThisFrame)
            {
                combat.Equip(weapons[i]);
            }
        }
    }
}
