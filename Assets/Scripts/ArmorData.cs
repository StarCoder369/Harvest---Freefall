using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Armor")]
public class ArmorData : ScriptableObject
{
    public string armorName = "Armor";
    public Sprite icon;
    [TextArea] public string description;
    public int tier = 1;

    public float bonusHealth = 2f;
    [Range(0f, 0.8f)] public float damageReduction = 0.05f;
    public float moveSpeedMult = 1f;
    public int extraDashes;

    public ItemCost[] recipe;
}
