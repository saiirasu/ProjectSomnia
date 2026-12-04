using System;
using System.IO;
using UnityEngine;

// meta-progression shared between runs (currency, shards, unlocks, upgrades), saved as JSON
public static class PlayerProgress
{
    private const string FileName = "save.json";

    private static SaveData _data;

    public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    // the file is read on first use, after that the game works with the copy in memory
    private static SaveData Data
    {
        get
        {
            if (_data == null) _data = Load();
            return _data;
        }
    }

    public static int Currency => Data.Currency;

    // rare meta currency from elites, bosses, events and lost runs
    public static int Shards => Data.Shards;

    // static data survives between play sessions when domain reload is disabled in the editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        _data = null;
    }

    // ---------- currency and shards ----------

    public static void AddCurrency(int amount)
    {
        if (amount <= 0) return;

        Data.Currency += amount;
        Save();
    }

    public static bool SpendCurrency(int amount)
    {
        if (amount > Currency) return false;

        Data.Currency -= amount;
        Save();
        return true;
    }

    public static void AddShards(int amount)
    {
        if (amount <= 0) return;

        Data.Shards += amount;
        Save();
    }

    public static bool SpendShards(int amount)
    {
        if (amount > Shards) return false;

        Data.Shards -= amount;
        Save();
        return true;
    }

    // ---------- runs and heroes ----------

    public static int RunsFinished => Data.RunsFinished;

    public static void RegisterRunFinished()
    {
        Data.RunsFinished++;
        Save();
    }

    public static bool IsHeroUnlocked(CharacterStats hero)
    {
        return Data.UnlockedHeroes.Contains(hero.name);
    }

    public static void UnlockHero(CharacterStats hero)
    {
        if (IsHeroUnlocked(hero)) return;

        Data.UnlockedHeroes.Add(hero.name);
        Save();
    }

    // tavern purchase: heroes are recruited with shards
    public static bool TryRecruitHero(CharacterStats hero, int cost)
    {
        if (IsHeroUnlocked(hero)) return false;
        if (!SpendShards(cost)) return false;

        UnlockHero(hero);
        return true;
    }

    // ---------- abilities ----------

    public static bool IsAbilityUnlocked(AbilityData ability)
    {
        return ability.IsUnlockedByDefault || Data.UnlockedAbilities.Contains(ability.name);
    }

    public static void UnlockAbility(AbilityData ability)
    {
        if (Data.UnlockedAbilities.Contains(ability.name)) return;

        Data.UnlockedAbilities.Add(ability.name);
        Save();
    }

    // hub purchase: abilities are unlocked with shards
    public static bool TryBuyAbility(AbilityData ability)
    {
        if (IsAbilityUnlocked(ability)) return false;
        if (!SpendShards(ability.UnlockCost)) return false;

        UnlockAbility(ability);
        return true;
    }

    // ---------- upgrades ----------

    public static int GetUpgradeLevel(MetaUpgrade upgrade)
    {
        UpgradeLevel entry = FindUpgrade(upgrade);
        return entry != null ? entry.Level : 0;
    }

    public static bool CanBuyUpgrade(MetaUpgrade upgrade)
    {
        int level = GetUpgradeLevel(upgrade);
        return level < upgrade.MaxLevel && Currency >= upgrade.GetCost(level);
    }

    // hub purchase: upgrades are bought with currency, one level at a time
    public static bool TryBuyUpgrade(MetaUpgrade upgrade)
    {
        if (!CanBuyUpgrade(upgrade)) return false;

        int level = GetUpgradeLevel(upgrade);
        SpendCurrency(upgrade.GetCost(level));

        UpgradeLevel entry = FindUpgrade(upgrade);
        if (entry == null)
        {
            entry = new UpgradeLevel { Id = upgrade.name };
            Data.Upgrades.Add(entry);
        }
        entry.Level = level + 1;

        Save();
        return true;
    }

    static UpgradeLevel FindUpgrade(MetaUpgrade upgrade)
    {
        // upgrades are found by asset name, so renaming an asset loses its saved level
        foreach (UpgradeLevel entry in Data.Upgrades)
        {
            if (entry.Id == upgrade.name) return entry;
        }
        return null;
    }

    // ---------- file ----------

    // wipes all meta-progression, for testing and a future "new game" button
    public static void ResetProgress()
    {
        _data = new SaveData();
        Save();
    }

    static SaveData Load()
    {
        if (!File.Exists(SavePath)) return new SaveData();

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            return data != null ? data : new SaveData();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"PlayerProgress: could not read save file, starting with empty progress ({e.Message})");
            return new SaveData();
        }
    }

    static void Save()
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"PlayerProgress: could not write save file ({e.Message})");
        }
    }
}
