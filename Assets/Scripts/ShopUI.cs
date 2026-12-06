using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopUI : MonoBehaviour
{
    public GameObject root;
    public TMP_Text titleText;

    [Header("Catalogs (filled by Setup Scene)")]
    public WeaponData[] weaponCatalog;
    public ArmorData[] armorCatalog;
    public ItemData[] consumableCatalog;

    [Header("Craft side")]
    public Button[] tabButtons;           // Weapons, Armor, Consumables
    public RectTransform listContent;
    public Button rowTemplate;
    public Image detailIcon;
    public TMP_Text detailName;
    public TMP_Text detailDesc;
    public TMP_Text detailRecipe;
    public Button craftButton;
    public TMP_Text craftButtonText;

    [Header("Loadout side")]
    public Button[] slotButtons;          // 5, index 0 = permanent unarmed
    public TMP_Text[] slotTexts;
    public Button armorSlotButton;
    public TMP_Text armorSlotText;
    public Button consumableSlotButton;
    public TMP_Text consumableSlotText;
    public RectTransform ownedContent;
    public TMP_Text materialsText;
    public Button continueButton;

    int tab;
    int selectedSlot = 1;
    ScriptableObject selected;
    PlayerInventory inv;

    void Awake()
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int t = i;
            tabButtons[i].onClick.AddListener(() => { tab = t; selected = null; Refresh(); });
        }

        for (int i = 1; i < slotButtons.Length; i++)
        {
            int s = i;
            slotButtons[i].onClick.AddListener(() => OnSlotClicked(s));
        }

        armorSlotButton.onClick.AddListener(() => { inv.EquipArmor(null); Refresh(); });
        consumableSlotButton.onClick.AddListener(() => { inv.EquipConsumable(null); Refresh(); });
        craftButton.onClick.AddListener(OnCraft);
        continueButton.onClick.AddListener(() => GameManager.Instance.FinishShop());
    }

    public void Open(int section, int total)
    {
        inv = PlayerInventory.Instance;
        root.SetActive(true);
        titleText.text = "CHECKPOINT " + section + " / " + total;
        tab = 0;
        selected = null;
        selectedSlot = Mathf.Max(1, inv.FirstEmptySlot());
        Refresh();
    }

    public void Close()
    {
        root.SetActive(false);
    }

    void Refresh()
    {
        RefreshList();
        RefreshDetail();
        RefreshLoadout();
        RefreshMaterials();
    }

    Button AddRow(RectTransform content, string text, System.Action click)
    {
        Button b = Instantiate(rowTemplate, content);
        b.gameObject.SetActive(true);
        b.GetComponentInChildren<TMP_Text>().text = text;
        b.onClick.AddListener(() => click());
        return b;
    }

    static void Clear(RectTransform content)
    {
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }
    }

    const string Good = "<color=#8f8>";
    const string Bad = "<color=#888>";

    void RefreshList()
    {
        Clear(listContent);

        if (tab == 0)
        {
            foreach (WeaponData w in weaponCatalog)
            {
                WeaponData c = w;
                string tag = inv.OwnsWeapon(w) ? Good + "OWNED</color>" : (inv.CanAfford(w.recipe) ? Good + "READY</color>" : Bad + "need parts</color>");
                AddRow(listContent, "T" + w.tier + "  " + w.weaponName + "   " + tag, () => { selected = c; Refresh(); });
            }
        }
        else if (tab == 1)
        {
            foreach (ArmorData a in armorCatalog)
            {
                ArmorData c = a;
                string tag = inv.OwnsArmor(a) ? Good + "OWNED</color>" : (inv.CanAfford(a.recipe) ? Good + "READY</color>" : Bad + "need parts</color>");
                AddRow(listContent, "T" + a.tier + "  " + a.armorName + "   " + tag, () => { selected = c; Refresh(); });
            }
        }
        else
        {
            foreach (ItemData it in consumableCatalog)
            {
                ItemData c = it;
                string tag = inv.CanAfford(it.recipe) ? Good + "READY</color>" : Bad + "need parts</color>";
                AddRow(listContent, it.itemName + "  (have " + inv.Count(it) + ")   " + tag, () => { selected = c; Refresh(); });
            }
        }
    }

    static string WeaponStats(WeaponData w)
    {
        AttackData a = null;

        if (w.groundCombo != null && w.groundCombo.Length > 0)
        {
            a = w.groundCombo[0];
        }
        else if (w.airCombo != null && w.airCombo.Length > 0)
        {
            a = w.airCombo[0];
        }

        if (a == null)
        {
            return "";
        }

        string kind = a.kind == AttackKind.Melee ? "Melee" : "Ranged";
        int len = w.groundCombo != null ? w.groundCombo.Length : 0;
        return kind + "  |  Damage " + a.damage.ToString("0.#") + "  |  Combo x" + len;
    }

    void RefreshDetail()
    {
        if (selected == null)
        {
            detailName.text = "Select something to craft";
            detailDesc.text = "";
            detailRecipe.text = "";
            detailIcon.enabled = false;
            craftButton.gameObject.SetActive(false);
            return;
        }

        craftButton.gameObject.SetActive(true);

        ItemCost[] recipe = null;
        string desc = "";
        Sprite icon = null;
        bool blocked = false;
        string label = "CRAFT";

        if (selected is WeaponData w)
        {
            detailName.text = w.weaponName;
            desc = w.description + "\n\n" + WeaponStats(w);
            icon = w.icon;
            recipe = w.recipe;
            blocked = inv.OwnsWeapon(w);
            label = blocked ? "OWNED" : "CRAFT";
        }
        else if (selected is ArmorData a)
        {
            detailName.text = a.armorName;
            desc = a.description + "\n\n+" + a.bonusHealth + " HP   -" + Mathf.RoundToInt(a.damageReduction * 100f) + "% damage   speed x" + a.moveSpeedMult +
                (a.extraDashes > 0 ? "   +" + a.extraDashes + " dash" : "");
            icon = a.icon;
            recipe = a.recipe;
            blocked = inv.OwnsArmor(a);
            label = blocked ? "OWNED" : "CRAFT";
        }
        else if (selected is ItemData it)
        {
            detailName.text = it.itemName;
            desc = it.description;
            icon = it.icon;
            recipe = it.recipe;
            blocked = inv.Count(it) >= it.maxStack;
            label = blocked ? "STACK FULL" : "CRAFT x" + it.craftAmount;
        }

        detailDesc.text = desc;
        detailIcon.sprite = icon;
        detailIcon.enabled = icon != null;

        StringBuilder sb = new StringBuilder("Requires:\n");

        if (recipe != null)
        {
            foreach (ItemCost c in recipe)
            {
                int have = inv.Count(c.item);
                sb.Append(have >= c.amount ? "<color=#8f8>" : "<color=#f77>");
                sb.Append(c.item.itemName).Append("   ").Append(have).Append(" / ").Append(c.amount).Append("</color>\n");
            }
        }

        detailRecipe.text = sb.ToString();
        craftButton.interactable = !blocked && inv.CanAfford(recipe);
        craftButtonText.text = label;
    }

    void OnCraft()
    {
        if (selected is WeaponData w)
        {
            if (inv.OwnsWeapon(w) || !inv.Spend(w.recipe))
            {
                return;
            }

            inv.AddWeapon(w, true);
            int s = inv.FirstEmptySlot();

            if (s > 0)
            {
                inv.SetSlot(s, w);
            }
        }
        else if (selected is ArmorData a)
        {
            if (inv.OwnsArmor(a) || !inv.Spend(a.recipe))
            {
                return;
            }

            inv.AddArmor(a);

            if (inv.armor == null)
            {
                inv.EquipArmor(a);
            }
        }
        else if (selected is ItemData it)
        {
            if (inv.Count(it) >= it.maxStack || !inv.Spend(it.recipe))
            {
                return;
            }

            inv.Add(it, it.craftAmount, false);

            if (inv.consumable == null)
            {
                inv.EquipConsumable(it);
            }
        }

        Refresh();
    }

    void OnSlotClicked(int s)
    {
        if (selectedSlot == s && inv.slots[s] != null)
        {
            inv.SetSlot(s, null);   // clicking the selected slot again empties it
        }

        selectedSlot = s;
        Refresh();
    }

    void RefreshLoadout()
    {
        for (int i = 0; i < slotButtons.Length; i++)
        {
            WeaponData w = i == 0 ? inv.unarmed : inv.slots[i];
            string name = w != null ? w.weaponName : "<empty>";
            string mark = i == selectedSlot ? ">> " : "";
            slotTexts[i].text = mark + (i + 1) + "  " + name + (i == 0 ? "  (fixed)" : "");
        }

        armorSlotText.text = "Armor: " + (inv.armor != null ? inv.armor.armorName : "none") + "  (click to remove)";
        consumableSlotText.text = "Consumable: " + (inv.consumable != null ? inv.consumable.itemName + " x" + inv.Count(inv.consumable) : "none") + "  (click to remove)";

        Clear(ownedContent);

        foreach (WeaponData w in inv.OwnedWeapons)
        {
            WeaponData c = w;
            bool eq = System.Array.IndexOf(inv.slots, w) >= 0;
            AddRow(ownedContent, "[Weapon] " + w.weaponName + (eq ? "  (equipped)" : ""), () => { inv.SetSlot(selectedSlot, c); Refresh(); });
        }

        foreach (ArmorData a in inv.OwnedArmor)
        {
            ArmorData c = a;
            AddRow(ownedContent, "[Armor] " + a.armorName + (inv.armor == a ? "  (equipped)" : ""), () => { inv.EquipArmor(c); Refresh(); });
        }

        foreach (var kv in inv.Items)
        {
            if (kv.Key.kind != ItemKind.Consumable || kv.Value <= 0)
            {
                continue;
            }

            ItemData c = kv.Key;
            AddRow(ownedContent, "[Use] " + c.itemName + " x" + kv.Value + (inv.consumable == c ? "  (equipped)" : ""), () => { inv.EquipConsumable(c); Refresh(); });
        }
    }

    void RefreshMaterials()
    {
        StringBuilder sb = new StringBuilder();

        foreach (var kv in inv.Items)
        {
            if (kv.Key.kind == ItemKind.Material && kv.Value > 0)
            {
                sb.Append(kv.Key.itemName).Append(" x").Append(kv.Value).Append("    ");
            }
        }

        materialsText.text = sb.Length > 0 ? sb.ToString() : "No materials yet - kill enemies!";
    }
}
