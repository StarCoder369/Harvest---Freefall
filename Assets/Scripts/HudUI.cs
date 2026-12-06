using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HudUI : MonoBehaviour
{
    public RectTransform healthFill;
    public TMP_Text healthText;
    public Image[] dashPips;
    public TMP_Text metersText;
    public TMP_Text sectionText;
    public TMP_Text timerText;
    public TMP_Text killsText;
    public TMP_Text spikeText;
    public TMP_Text consumableText;
    public TMP_Text[] slotTexts;
    public Image[] slotFrames;
    public Color slotNormal = new(0f, 0f, 0f, 0.55f);
    public Color slotSelected = new(1f, 0.8f, 0.2f, 0.85f);

    public GameObject bossPanel;
    public RectTransform bossFill;
    public TMP_Text bossName;

    public RectTransform lootContainer;
    public TMP_Text lootTemplate;
    public float lootLife = 2.2f;
    public int lootMax = 5;

    class Loot
    {
        public TMP_Text text;
        public ItemData item;
        public int total;
        public float timer;
    }

    List<Loot> loots = new();
    Damageable boss;
    GameManager gm;

    void Start()
    {
        if (lootTemplate != null)
        {
            lootTemplate.gameObject.SetActive(false);
        }

        if (bossPanel != null)
        {
            bossPanel.SetActive(false);
        }

        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.ItemGained += ShowLoot;
        }
    }

    void OnDestroy()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.ItemGained -= ShowLoot;
        }
    }

    public void ShowBoss(Damageable d, string title)
    {
        boss = d;
        bossName.text = title;
        bossPanel.SetActive(true);
    }

    void Update()
    {
        if (gm == null)
        {
            gm = GameManager.Instance;

            if (gm == null)
            {
                return;
            }
        }

        UpdateStats();
        UpdateLoot();

        if (boss != null)
        {
            SetFill(bossFill, boss.health / Mathf.Max(boss.maxHealth, 0.01f));

            if (!boss.alive)
            {
                bossPanel.SetActive(false);
                boss = null;
            }
        }
    }

    static void SetFill(RectTransform r, float f)
    {
        r.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
    }

    void UpdateStats()
    {
        PlayerController p = gm.player;
        SetFill(healthFill, p.health / p.maxHealth);
        healthText.text = Mathf.CeilToInt(p.health) + " / " + Mathf.CeilToInt(p.maxHealth);

        for (int i = 0; i < dashPips.Length; i++)
        {
            dashPips[i].gameObject.SetActive(i < p.MaxDashes);
            dashPips[i].color = i < p.DashesLeft ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.6f);
        }

        bool bossMode = gm.state == GameState.Boss;
        metersText.text = bossMode ? "BOSS FIGHT" : "Boss in " + Mathf.CeilToInt(gm.MetersToBoss) + " m";
        sectionText.text = bossMode ? "" : "Checkpoint " + gm.Section + "/" + gm.totalSections + " in " + Mathf.CeilToInt(gm.MetersToNext) + " m";

        float t = gm.gameplayTime;
        timerText.text = Mathf.FloorToInt(t / 60f).ToString("00") + ":" + (t % 60f).ToString("00.0");
        killsText.text = "Kills: " + gm.kills;

        if (gm.wall != null && gm.wall.gameObject.activeInHierarchy)
        {
            float d = Mathf.Max(0f, gm.wall.Distance);
            spikeText.text = "Spikes: " + Mathf.CeilToInt(d) + " m";
            spikeText.color = d < 12f ? new Color(1f, 0.35f, 0.35f) : Color.white;
        }
        else
        {
            spikeText.text = "";
        }

        PlayerInventory inv = PlayerInventory.Instance;

        for (int i = 0; i < slotTexts.Length; i++)
        {
            WeaponData w = i == 0 ? inv.unarmed : inv.slots[i];
            slotTexts[i].text = (i + 1) + "\n" + (w != null ? w.weaponName : "-");
            slotFrames[i].color = i == gm.combat.slotIndex ? slotSelected : slotNormal;
        }

        if (inv.consumable != null)
        {
            consumableText.text = "[Q] " + inv.consumable.itemName + " x" + inv.Count(inv.consumable);
        }
        else
        {
            consumableText.text = "[Q] none";
        }
    }

    void ShowLoot(ItemData item, int amount)
    {
        foreach (Loot l in loots)
        {
            if (l.item == item && l.timer > 0.4f)
            {
                l.total += amount;
                l.timer = lootLife;
                Refresh(l);
                return;
            }
        }

        if (loots.Count >= lootMax)
        {
            Destroy(loots[0].text.gameObject);
            loots.RemoveAt(0);
        }

        Loot n = new Loot();
        n.item = item;
        n.total = amount;
        n.timer = lootLife;
        n.text = Instantiate(lootTemplate, lootContainer);
        n.text.gameObject.SetActive(true);
        n.text.color = item.color;
        Refresh(n);
        loots.Add(n);
    }

    void Refresh(Loot l)
    {
        l.text.text = "+" + l.total + " " + l.item.itemName;
    }

    void UpdateLoot()
    {
        for (int i = loots.Count - 1; i >= 0; i--)
        {
            Loot l = loots[i];
            l.timer -= Time.unscaledDeltaTime;

            if (l.timer <= 0f)
            {
                Destroy(l.text.gameObject);
                loots.RemoveAt(i);
                continue;
            }

            Color c = l.item.color;
            c.a = Mathf.Clamp01(l.timer / 0.5f);
            l.text.color = c;
        }
    }
}
