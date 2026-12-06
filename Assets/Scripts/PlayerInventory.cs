using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance;
    public const int SlotCount = 5;

    public WeaponData unarmed;
    public WeaponData[] startingWeapons;
    public WeaponData[] startingLoadout;   // fills hotbar slots 2 to 5
    public ItemData startingConsumable;
    public int startingConsumableCount = 2;

    public WeaponData[] slots = new WeaponData[SlotCount];
    public ArmorData armor;
    public ItemData consumable;

    readonly Dictionary<ItemData, int> counts = new();
    readonly List<WeaponData> ownedWeapons = new();
    readonly List<ArmorData> ownedArmor = new();

    public event System.Action Changed;
    public event System.Action<ItemData, int> ItemGained;

    public IReadOnlyList<WeaponData> OwnedWeapons => ownedWeapons;
    public IReadOnlyList<ArmorData> OwnedArmor => ownedArmor;
    public IEnumerable<KeyValuePair<ItemData, int>> Items => counts;

    void Awake()
    {
        Instance = this;
        slots = new WeaponData[SlotCount];
        slots[0] = unarmed;

        if (startingWeapons != null)
        {
            foreach (WeaponData w in startingWeapons)
            {
                AddWeapon(w, false);
            }
        }

        if (startingLoadout != null)
        {
            for (int i = 0; i < startingLoadout.Length && i + 1 < SlotCount; i++)
            {
                slots[i + 1] = startingLoadout[i];
                AddWeapon(startingLoadout[i], false);
            }
        }

        if (startingConsumable != null)
        {
            consumable = startingConsumable;
            Add(startingConsumable, startingConsumableCount, false);
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public int Count(ItemData item)
    {
        int n;
        return item != null && counts.TryGetValue(item, out n) ? n : 0;
    }

    public void Add(ItemData item, int amount, bool announce = true)
    {
        if (item == null || amount <= 0)
        {
            return;
        }

        int cur = Count(item);
        int add = Mathf.Min(amount, item.maxStack - cur);

        if (add <= 0)
        {
            return;
        }

        counts[item] = cur + add;

        // first consumable you ever pick up gets equipped automatically
        if (item.kind == ItemKind.Consumable && consumable == null)
        {
            consumable = item;
        }

        if (announce)
        {
            ItemGained?.Invoke(item, add);
        }

        Changed?.Invoke();
    }

    public bool Remove(ItemData item, int amount)
    {
        if (Count(item) < amount)
        {
            return false;
        }

        counts[item] = Count(item) - amount;
        Changed?.Invoke();
        return true;
    }

    public bool CanAfford(ItemCost[] recipe)
    {
        if (recipe == null)
        {
            return false;
        }

        foreach (ItemCost c in recipe)
        {
            if (Count(c.item) < c.amount)
            {
                return false;
            }
        }

        return true;
    }

    public bool Spend(ItemCost[] recipe)
    {
        if (!CanAfford(recipe))
        {
            return false;
        }

        foreach (ItemCost c in recipe)
        {
            counts[c.item] = Count(c.item) - c.amount;
        }

        Changed?.Invoke();
        return true;
    }

    public bool OwnsWeapon(WeaponData w)
    {
        return w == unarmed || ownedWeapons.Contains(w);
    }

    public void AddWeapon(WeaponData w, bool notify = true)
    {
        if (w == null || w == unarmed || ownedWeapons.Contains(w))
        {
            return;
        }

        ownedWeapons.Add(w);

        if (notify)
        {
            Changed?.Invoke();
        }
    }

    public bool OwnsArmor(ArmorData a)
    {
        return ownedArmor.Contains(a);
    }

    public void AddArmor(ArmorData a)
    {
        if (a != null && !ownedArmor.Contains(a))
        {
            ownedArmor.Add(a);
            Changed?.Invoke();
        }
    }

    public int FirstEmptySlot()
    {
        for (int i = 1; i < SlotCount; i++)
        {
            if (slots[i] == null)
            {
                return i;
            }
        }

        return -1;
    }

    public void SetSlot(int index, WeaponData w)
    {
        if (index < 1 || index >= SlotCount)
        {
            return;
        }

        if (w != null)
        {
            for (int i = 1; i < SlotCount; i++)
            {
                if (slots[i] == w)
                {
                    slots[i] = null;
                }
            }
        }

        slots[index] = w;
        Changed?.Invoke();
    }

    public void EquipArmor(ArmorData a)
    {
        armor = a;
        Changed?.Invoke();
    }

    public void EquipConsumable(ItemData c)
    {
        consumable = c;
        Changed?.Invoke();
    }

    public void RollDrops(DropEntry[] drops)
    {
        if (drops == null)
        {
            return;
        }

        foreach (DropEntry d in drops)
        {
            if (d.item == null || Random.value > d.chance)
            {
                continue;
            }

            int n = Random.Range(d.amount.x, d.amount.y + 1);

            if (n > 0)
            {
                Add(d.item, n);
            }
        }
    }
}
