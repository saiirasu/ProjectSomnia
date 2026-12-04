using System.Collections.Generic;
using UnityEngine;

// data of the current run (party, wounds, blessings, next fight), lives in memory until the run ends
public static class RunState
{
    private class UnitState
    {
        public int Health;
        public int Mana;
    }

    private static readonly List<CharacterStats> _party = new List<CharacterStats>();
    private static readonly Dictionary<CharacterStats, UnitState> _unitStates = new Dictionary<CharacterStats, UnitState>();
    private static readonly List<RunBlessing> _blessings = new List<RunBlessing>();
    // permanent hub upgrades, their levels are read from PlayerProgress
    private static readonly List<MetaUpgrade> _upgrades = new List<MetaUpgrade>();

    public static bool IsRunActive { get; private set; }
    public static IReadOnlyList<CharacterStats> Party => _party;
    public static IReadOnlyList<RunBlessing> Blessings => _blessings;
    public static int FightsWon { get; private set; }

    // set by the node map before loading the combat scene
    public static EncounterData CurrentEncounter { get; set; }

    // map of this run, generated once by the map scene and kept between scene loads
    public static MapData Map { get; set; }

    // set by the map before an elite or ambush fight. A lost fight ends the run and clears it,
    // so if it is still true back on the map, the fight was won and a blessing must be offered
    public static bool IsBlessingPending { get; set; }

    // static data survives between play sessions when domain reload is disabled in the editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        EndRun();
    }

    public static void StartNewRun(IReadOnlyList<CharacterStats> party, IReadOnlyList<MetaUpgrade> upgrades = null)
    {
        EndRun();

        // upgrades go first, so heroes start the run with the upgraded max HP and MP
        if (upgrades != null)
        {
            foreach (MetaUpgrade upgrade in upgrades)
            {
                if (upgrade != null) _upgrades.Add(upgrade);
            }
        }

        foreach (CharacterStats hero in party)
        {
            if (hero == null) continue;

            _party.Add(hero);
            _unitStates[hero] = new UnitState { Health = GetMaxHealth(hero), Mana = GetMaxMana(hero) };
        }

        IsRunActive = true;
    }

    public static void EndRun()
    {
        _party.Clear();
        _unitStates.Clear();
        _blessings.Clear();
        _upgrades.Clear();
        CurrentEncounter = null;
        Map = null;
        IsBlessingPending = false;
        FightsWon = 0;
        IsRunActive = false;
    }

    public static void RegisterWin()
    {
        FightsWon++;
    }

    // ---------- stats with blessings and upgrades ----------

    // an upgrade of another hero counts as level 0, so its bonus is multiplied away
    static int GetUpgradeLevel(MetaUpgrade upgrade, CharacterStats hero)
    {
        return upgrade.AppliesTo(hero) ? PlayerProgress.GetUpgradeLevel(upgrade) : 0;
    }

    public static int GetMaxHealth(CharacterStats hero)
    {
        int bonus = 0;
        foreach (RunBlessing blessing in _blessings) bonus += blessing.MaxHealth;
        foreach (MetaUpgrade upgrade in _upgrades) bonus += upgrade.MaxHealth * GetUpgradeLevel(upgrade, hero);
        return Mathf.Max(hero.MaxHealth + bonus, 1);
    }

    public static int GetMaxMana(CharacterStats hero)
    {
        int bonus = 0;
        foreach (RunBlessing blessing in _blessings) bonus += blessing.MaxMana;
        foreach (MetaUpgrade upgrade in _upgrades) bonus += upgrade.MaxMana * GetUpgradeLevel(upgrade, hero);
        return Mathf.Max(hero.MaxMana + bonus, 0);
    }

    public static int GetAttack(CharacterStats hero)
    {
        int bonus = 0;
        foreach (RunBlessing blessing in _blessings) bonus += blessing.Attack;
        foreach (MetaUpgrade upgrade in _upgrades) bonus += upgrade.Attack * GetUpgradeLevel(upgrade, hero);
        return hero.Attack + bonus;
    }

    public static int GetDefense(CharacterStats hero)
    {
        int bonus = 0;
        foreach (RunBlessing blessing in _blessings) bonus += blessing.Defense;
        foreach (MetaUpgrade upgrade in _upgrades) bonus += upgrade.Defense * GetUpgradeLevel(upgrade, hero);
        return hero.Defense + bonus;
    }

    public static int GetSpeed(CharacterStats hero)
    {
        int bonus = 0;
        foreach (RunBlessing blessing in _blessings) bonus += blessing.Speed;
        foreach (MetaUpgrade upgrade in _upgrades) bonus += upgrade.Speed * GetUpgradeLevel(upgrade, hero);
        return hero.Speed + bonus;
    }

    // the same blessing can be taken twice, bonuses stack
    public static void AddBlessing(RunBlessing blessing)
    {
        if (blessing == null) return;

        _blessings.Add(blessing);

        // extra max HP and MP also fill up, otherwise the bonus would feel empty until the next rest
        foreach (CharacterStats hero in _party)
        {
            UnitState state = _unitStates[hero];
            state.Health = Mathf.Clamp(state.Health + blessing.MaxHealth, 1, GetMaxHealth(hero));
            state.Mana = Mathf.Clamp(state.Mana + blessing.MaxMana, 0, GetMaxMana(hero));
        }
    }

    // ---------- current HP and MP ----------

    public static int GetHealth(CharacterStats hero)
    {
        return _unitStates.TryGetValue(hero, out UnitState state) ? state.Health : GetMaxHealth(hero);
    }

    public static int GetMana(CharacterStats hero)
    {
        return _unitStates.TryGetValue(hero, out UnitState state) ? state.Mana : GetMaxMana(hero);
    }

    public static void SaveUnit(CharacterStats hero, int health, int mana)
    {
        if (!_unitStates.TryGetValue(hero, out UnitState state)) return;

        state.Health = Mathf.Clamp(health, 0, GetMaxHealth(hero));
        state.Mana = Mathf.Clamp(mana, 0, GetMaxMana(hero));
    }

    // rest site option: heal every hero by a percent of max HP (0.3 = 30%)
    public static void HealParty(float percent)
    {
        foreach (CharacterStats hero in _party)
        {
            UnitState state = _unitStates[hero];
            int amount = Mathf.RoundToInt(GetMaxHealth(hero) * percent);
            state.Health = Mathf.Min(state.Health + amount, GetMaxHealth(hero));
        }
    }

    // rest site option: restore MP of every hero by a percent of max MP
    public static void RestoreManaParty(float percent)
    {
        foreach (CharacterStats hero in _party)
        {
            UnitState state = _unitStates[hero];
            int amount = Mathf.RoundToInt(GetMaxMana(hero) * percent);
            state.Mana = Mathf.Min(state.Mana + amount, GetMaxMana(hero));
        }
    }

    // event cost: every hero loses a percent of max HP, but nobody dies from it
    public static void DamageParty(float percent)
    {
        foreach (CharacterStats hero in _party)
        {
            UnitState state = _unitStates[hero];
            int amount = Mathf.RoundToInt(GetMaxHealth(hero) * percent);
            state.Health = Mathf.Max(state.Health - amount, 1);
        }
    }
}
