using System;
using UnityEngine;

public enum HeroUnlockType { Starter, AfterRuns, Recruit }

// how a hero joins the party, set up in the hub Inspector
[Serializable]
public class HeroUnlock
{
    [SerializeField] private CharacterStats _hero;
    [SerializeField] private HeroUnlockType _unlockType;
    // AfterRuns: finished runs needed, death and victory both count
    [SerializeField] private int _runsRequired = 1;
    // Recruit: price in shards
    [SerializeField] private int _recruitCost = 3;
    // AfterRuns: message shown when the hero joins, Recruit: text in the tavern
    [SerializeField, TextArea(2, 5)] private string _story;

    public CharacterStats Hero => _hero;
    public HeroUnlockType UnlockType => _unlockType;
    public int RunsRequired => _runsRequired;
    public int RecruitCost => _recruitCost;
    public string Story => _story;

    public bool IsUnlocked => _unlockType == HeroUnlockType.Starter || PlayerProgress.IsHeroUnlocked(_hero);
}
