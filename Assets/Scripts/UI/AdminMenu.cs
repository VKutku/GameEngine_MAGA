using System;
using System.Collections.Generic;
using LowPolyMapGen;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class AdminMenu : MonoBehaviour
{
    private class MenuItem
    {
        public string label;
        public Func<string> stateText;
        public Action onExecute;
    }

    private static AdminMenu instance;

    private readonly List<MenuItem> items = new List<MenuItem>();
    private bool isOpen;
    private int selectedIndex;
    private bool timerPaused;

    private GUIStyle normalStyle;
    private GUIStyle selectedStyle;
    private GUIStyle shadowStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        GameObject obj = new GameObject("AdminMenu");
        instance = obj.AddComponent<AdminMenu>();
        DontDestroyOnLoad(obj);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        BuildMenuEntries();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isOpen = false;
        timerPaused = false;
        FirearmWeapon.UnlimitedAmmo = false;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.f10Key.wasPressedThisFrame)
        {
            isOpen = !isOpen;
            return;
        }

        if (!isOpen) return;

        if (kb.downArrowKey.wasPressedThisFrame)
        {
            selectedIndex = (selectedIndex + 1) % items.Count;
        }
        else if (kb.upArrowKey.wasPressedThisFrame)
        {
            selectedIndex = (selectedIndex - 1 + items.Count) % items.Count;
        }
        else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            if (selectedIndex >= 0 && selectedIndex < items.Count)
                items[selectedIndex].onExecute?.Invoke();
        }
    }

    private void BuildMenuEntries()
    {
        items.Clear();

        items.Add(new MenuItem
        {
            label = "God Mode",
            stateText = () =>
            {
                PlayerHealth ph = FindPlayerHealth();
                return ph != null && ph.GodMode ? "[ON]" : "[OFF]";
            },
            onExecute = ToggleGodMode
        });

        items.Add(new MenuItem
        {
            label = "Unlimited Ammo",
            stateText = () => FirearmWeapon.UnlimitedAmmo ? "[ON]" : "[OFF]",
            onExecute = ToggleUnlimitedAmmo
        });

        items.Add(new MenuItem
        {
            label = "Unlimited Stamina",
            stateText = () =>
            {
                PlayerMovement pm = FindPlayerMovement();
                return pm != null && pm.AdminInfiniteStamina ? "[ON]" : "[OFF]";
            },
            onExecute = ToggleUnlimitedStamina
        });

        items.Add(new MenuItem
        {
            label = "Freeze Raid Timer",
            stateText = () => timerPaused ? "[ON]" : "[OFF]",
            onExecute = ToggleRaidTimer
        });

        items.Add(new MenuItem
        {
            label = "Full Heal (100 HP)",
            onExecute = FullHeal
        });

        items.Add(new MenuItem
        {
            label = "Give AK47 + Rifle Ammo",
            onExecute = () => GiveWeaponWithAmmo("AK Rifle", "Rifle", 90)
        });

        items.Add(new MenuItem
        {
            label = "Give Shotgun + Shotgun Ammo",
            onExecute = () => GiveWeaponWithAmmo("Shotgun", "Shotgun", 24)
        });

        items.Add(new MenuItem
        {
            label = "Give Sniper + Sniper Ammo",
            onExecute = () => GiveWeaponWithAmmo("Sniper Rifle", "Sniper", 20)
        });

        items.Add(new MenuItem
        {
            label = "Give Revolver + Revolver Ammo",
            onExecute = () => GiveWeaponWithAmmo("Revolver", "Revolver", 30)
        });

        items.Add(new MenuItem
        {
            label = "Give Fire Axe",
            onExecute = () => GiveItemByName("Fire Axe", 1)
        });

        items.Add(new MenuItem
        {
            label = "Give Baseball Bat",
            onExecute = () => GiveItemByName("Baseball Bat", 1)
        });

        items.Add(new MenuItem
        {
            label = "Give Medical Pack",
            onExecute = GiveMedicalPack
        });

        items.Add(new MenuItem
        {
            label = "Give All Ammo (+60 Each)",
            onExecute = GiveAllAmmo
        });

        items.Add(new MenuItem
        {
            label = "Give Legendary Loot (+$5,800)",
            onExecute = GiveLegendaryLoot
        });

        items.Add(new MenuItem
        {
            label = "Teleport to Nearest Extraction",
            onExecute = TeleportToNearestExtraction
        });

        items.Add(new MenuItem
        {
            label = "Kill Nearby Zombies (30m)",
            onExecute = KillNearbyZombies
        });
    }

    private void ToggleGodMode()
    {
        PlayerHealth ph = FindPlayerHealth();
        if (ph == null) { SetStatus("PlayerHealth not found"); return; }
        ph.GodMode = !ph.GodMode;
        if (ph.GodMode) ph.Heal(ph.MaxHealth);
        SetStatus(ph.GodMode ? "God Mode ENABLED (Full HP)" : "God Mode DISABLED");
    }

    private void ToggleUnlimitedAmmo()
    {
        FirearmWeapon.UnlimitedAmmo = !FirearmWeapon.UnlimitedAmmo;
        foreach (FirearmWeapon fw in FindObjectsByType<FirearmWeapon>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            fw.RefreshAmmoDisplay();
        SetStatus(FirearmWeapon.UnlimitedAmmo ? "Unlimited Ammo ENABLED" : "Unlimited Ammo DISABLED");
    }

    private void ToggleUnlimitedStamina()
    {
        PlayerMovement pm = FindPlayerMovement();
        if (pm == null) { SetStatus("PlayerMovement not found"); return; }
        pm.AdminInfiniteStamina = !pm.AdminInfiniteStamina;
        SetStatus(pm.AdminInfiniteStamina ? "Unlimited Stamina ENABLED" : "Unlimited Stamina DISABLED");
    }

    private void ToggleRaidTimer()
    {
        RaidTimer rt = FindAnyObjectByType<RaidTimer>();
        if (rt == null) { SetStatus("RaidTimer not found"); return; }
        timerPaused = !timerPaused;
        if (timerPaused) rt.PauseTimer();
        else rt.StartTimer();
        SetStatus(timerPaused ? "Raid Timer PAUSED" : "Raid Timer RESUMED");
    }

    private void FullHeal()
    {
        PlayerHealth ph = FindPlayerHealth();
        if (ph == null) { SetStatus("PlayerHealth not found"); return; }
        ph.Heal(ph.MaxHealth);
        SetStatus("Healed to 100 HP");
    }

    private void GiveWeaponWithAmmo(string weaponName, string ammoKeyword, int ammoAmount)
    {
        PlayerInventory inv = FindPlayerInventory();
        LootDatabase db = FindLootDatabase();
        if (inv == null || db == null) { SetStatus("Inventory or LootDatabase not found"); return; }

        ItemDefinition weaponItem = FindItem(db, weaponName);
        if (weaponItem != null) inv.AddItem(weaponItem, 1);

        ItemDefinition ammoItem = FindAmmoItem(db, ammoKeyword);
        if (ammoItem != null) inv.AddItem(ammoItem, ammoAmount);

        SetStatus(weaponItem != null ? $"Added {weaponItem.ItemName} + {ammoAmount} Ammo" : $"Item '{weaponName}' not found");
    }

    private void GiveItemByName(string itemName, int amount)
    {
        PlayerInventory inv = FindPlayerInventory();
        LootDatabase db = FindLootDatabase();
        if (inv == null || db == null) { SetStatus("Inventory or LootDatabase not found"); return; }

        ItemDefinition item = FindItem(db, itemName);
        if (item == null) { SetStatus($"Item '{itemName}' not found"); return; }
        inv.AddItem(item, amount);
        SetStatus($"Added {item.ItemName} x{amount}");
    }

    private void GiveMedicalPack()
    {
        PlayerInventory inv = FindPlayerInventory();
        LootDatabase db = FindLootDatabase();
        if (inv == null || db == null) { SetStatus("Inventory or LootDatabase not found"); return; }

        ItemDefinition bandage = FindItem(db, "Bandage");
        ItemDefinition medkit = FindItem(db, "First Aid Kit");
        ItemDefinition adrenaline = FindItem(db, "Adrenaline Syringe");
        if (bandage != null) inv.AddItem(bandage, 3);
        if (medkit != null) inv.AddItem(medkit, 2);
        if (adrenaline != null) inv.AddItem(adrenaline, 2);
        SetStatus("Added Medical Pack (3 Bandage, 2 Medkit, 2 Adrenaline)");
    }

    private void GiveAllAmmo()
    {
        PlayerInventory inv = FindPlayerInventory();
        LootDatabase db = FindLootDatabase();
        if (inv == null || db == null) { SetStatus("Inventory or LootDatabase not found"); return; }

        List<ItemDefinition> ammos = db.GetItemsByCategory(ItemCategory.MilitaryAmmo);
        for (int i = 0; i < ammos.Count; i++)
            inv.AddItem(ammos[i], 60);
        SetStatus($"Added +60 of all {ammos.Count} ammo types");
    }

    private void GiveLegendaryLoot()
    {
        PlayerInventory inv = FindPlayerInventory();
        LootDatabase db = FindLootDatabase();
        if (inv == null || db == null) { SetStatus("Inventory or LootDatabase not found"); return; }

        ItemDefinition bio = FindItem(db, "Classified Bio-Sample Case");
        ItemDefinition box = FindItem(db, "Encrypted Black Box");
        if (bio != null) inv.AddItem(bio, 1);
        if (box != null) inv.AddItem(box, 1);
        SetStatus("Added Bio-Sample Case + Encrypted Black Box");
    }

    private void TeleportToNearestExtraction()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        ExtractionPoint[] points = FindObjectsByType<ExtractionPoint>(FindObjectsSortMode.None);
        if (player == null || points.Length == 0) { SetStatus("No Extraction Point found"); return; }

        ExtractionPoint nearest = points[0];
        float bestDist = Vector3.Distance(player.transform.position, nearest.transform.position);
        for (int i = 1; i < points.Length; i++)
        {
            float d = Vector3.Distance(player.transform.position, points[i].transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                nearest = points[i];
            }
        }

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.transform.position = nearest.transform.position + new Vector3(1.4f, 1.0f, 0f);
        if (cc != null) cc.enabled = true;

        PlayerMovement pm = player.GetComponent<PlayerMovement>();
        if (pm != null) pm.ResetFallTracking();

        SetStatus($"Teleported to {nearest.PointName}");
    }

    private void KillNearbyZombies()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) { SetStatus("Player not found"); return; }

        ZombieHealth[] zombies = FindObjectsByType<ZombieHealth>(FindObjectsSortMode.None);
        int killed = 0;
        Vector3 pos = player.transform.position;
        for (int i = 0; i < zombies.Length; i++)
        {
            if (zombies[i] == null || zombies[i].IsDead) continue;
            if (Vector3.Distance(pos, zombies[i].transform.position) <= 30f)
            {
                zombies[i].TakeMainDamage(9999f);
                killed++;
            }
        }
        SetStatus($"Eliminated {killed} nearby zombies");
    }

    private void SetStatus(string msg)
    {
        Debug.Log($"[AdminMenu] {msg}");
    }

    private static PlayerHealth FindPlayerHealth()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.GetComponent<PlayerHealth>() : FindAnyObjectByType<PlayerHealth>();
    }

    private static PlayerMovement FindPlayerMovement()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.GetComponent<PlayerMovement>() : FindAnyObjectByType<PlayerMovement>();
    }

    private static PlayerInventory FindPlayerInventory()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.GetComponent<PlayerInventory>() : FindAnyObjectByType<PlayerInventory>();
    }

    private static LootDatabase FindLootDatabase()
    {
        LootChest chest = FindAnyObjectByType<LootChest>();
        if (chest != null && chest.Database != null) return chest.Database;

        LootDatabase[] all = Resources.FindObjectsOfTypeAll<LootDatabase>();
        return all != null && all.Length > 0 ? all[0] : null;
    }

    private static ItemDefinition FindItem(LootDatabase db, string name)
    {
        for (int i = 0; i < db.AllItems.Count; i++)
        {
            ItemDefinition it = db.AllItems[i];
            if (it != null && string.Equals(it.ItemName, name, StringComparison.OrdinalIgnoreCase))
                return it;
        }
        for (int i = 0; i < db.AllItems.Count; i++)
        {
            ItemDefinition it = db.AllItems[i];
            if (it != null && it.ItemName.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                return it;
        }
        return null;
    }

    private static ItemDefinition FindAmmoItem(LootDatabase db, string keyword)
    {
        List<ItemDefinition> ammos = db.GetItemsByCategory(ItemCategory.MilitaryAmmo);
        for (int i = 0; i < ammos.Count; i++)
        {
            if (ammos[i].ItemName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || ammos[i].name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return ammos[i];
        }
        return null;
    }

    private void EnsureStyles()
    {
        if (normalStyle != null) return;

        normalStyle = new GUIStyle(GUI.skin.label);
        normalStyle.fontSize = 16;
        normalStyle.fontStyle = FontStyle.Bold;
        normalStyle.normal.textColor = Color.white;

        selectedStyle = new GUIStyle(normalStyle);
        selectedStyle.normal.textColor = new Color(0.25f, 1f, 0.42f);

        shadowStyle = new GUIStyle(normalStyle);
        shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
    }

    private void OnGUI()
    {
        if (!isOpen) return;
        EnsureStyles();

        float x = 20f;
        float y = 20f;
        float w = 360f;
        float rowH = 24f;

        for (int i = 0; i < items.Count; i++)
        {
            MenuItem entry = items[i];
            bool sel = i == selectedIndex;
            string suffix = entry.stateText != null ? $" {entry.stateText()}" : string.Empty;
            string line = $"{entry.label}{suffix}";

            GUI.Label(new Rect(x + 1f, y + 1f, w, rowH), line, shadowStyle);
            GUI.Label(new Rect(x, y, w, rowH), line, sel ? selectedStyle : normalStyle);
            y += rowH;
        }
    }
}
