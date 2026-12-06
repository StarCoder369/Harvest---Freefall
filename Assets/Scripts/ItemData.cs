using UnityEngine;

public enum ItemKind { Material, Consumable }
public enum ConsumableEffect { None, Heal, Grenade }

[System.Serializable]
public struct ItemCost
{
    public ItemData item;
    public int amount;
}

[CreateAssetMenu(menuName = "Scriptable Objects/Item")]
public class ItemData : ScriptableObject
{
    public string itemName = "Item";
    public Sprite icon;
    public Color color = Color.white;
    [TextArea] public string description;
    public ItemKind kind;
    public int maxStack = 99;

    [Header("Consumable")]
    public ConsumableEffect effect;
    public float healAmount = 3f;
    public float damage = 14f;
    public float radius = 3.5f;
    public float throwSpeed = 16f;
    public float fuse = 1.6f;
    public float knockback = 12f;
    public GameObject throwPrefab;

    [Header("Crafting (consumables only)")]
    public ItemCost[] recipe;
    public int craftAmount = 1;
}
