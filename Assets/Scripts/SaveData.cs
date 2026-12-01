using System;
using System.Collections.Generic;

// everything that survives between runs, written to save.json by PlayerProgress
[Serializable]
public class SaveData
{
    public int Currency;
    public int Shards;
    public List<string> UnlockedAbilities = new List<string>();
    public List<UpgradeLevel> Upgrades = new List<UpgradeLevel>();
}

// JsonUtility cannot save a Dictionary, so upgrade levels are stored as a list of pairs
[Serializable]
public class UpgradeLevel
{
    public string Id;
    public int Level;
}
