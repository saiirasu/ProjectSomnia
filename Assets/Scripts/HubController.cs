using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// hub screen between runs: spend currency on upgrades, shards on abilities, start a new run
public class HubController : MonoBehaviour
{
    [Header("Run")]
    [SerializeField] private List<CharacterStats> _party = new List<CharacterStats>();
    [SerializeField] private string _mapSceneName = "Map";
    [SerializeField] private Button _startRunButton;

    [Header("Wallet")]
    [SerializeField] private TextMeshProUGUI _walletText;

    [Header("Upgrades (bought with currency)")]
    [SerializeField] private List<MetaUpgrade> _upgrades = new List<MetaUpgrade>();
    // one button per upgrade, same order as the list above
    [SerializeField] private List<Button> _upgradeButtons = new List<Button>();
    [SerializeField] private List<TextMeshProUGUI> _upgradeTexts = new List<TextMeshProUGUI>();

    [Header("Abilities (bought with shards)")]
    // buttons are filled with locked abilities of the party heroes, extra buttons are hidden
    [SerializeField] private List<Button> _abilityButtons = new List<Button>();
    [SerializeField] private List<TextMeshProUGUI> _abilityTexts = new List<TextMeshProUGUI>();

    [Header("Debug (optional)")]
    [SerializeField] private Button _resetProgressButton;

    private readonly List<AbilityData> _shopAbilities = new List<AbilityData>();

    void Start()
    {
        // the hub is only reached after a run ended, but clear it anyway in case of a direct scene start
        RunState.EndRun();

        CollectShopAbilities();

        _startRunButton.onClick.AddListener(OnStartRunClicked);
        if (_resetProgressButton != null) _resetProgressButton.onClick.AddListener(OnResetClicked);

        for (int i = 0; i < _upgradeButtons.Count; i++)
        {
            int index = i;
            _upgradeButtons[i].onClick.AddListener(() => OnUpgradeClicked(index));
        }
        for (int i = 0; i < _abilityButtons.Count; i++)
        {
            int index = i;
            _abilityButtons[i].onClick.AddListener(() => OnAbilityClicked(index));
        }

        Refresh();
    }

    // every ability of the party that has to be bought, already bought ones stay in the list as "owned"
    void CollectShopAbilities()
    {
        _shopAbilities.Clear();
        foreach (CharacterStats hero in _party)
        {
            if (hero == null) continue;

            foreach (AbilityData ability in hero.Abilities)
            {
                if (ability == null || ability.IsUnlockedByDefault || _shopAbilities.Contains(ability)) continue;
                _shopAbilities.Add(ability);
            }
        }
    }

    void OnUpgradeClicked(int index)
    {
        if (PlayerProgress.TryBuyUpgrade(_upgrades[index])) Refresh();
    }

    void OnAbilityClicked(int index)
    {
        if (PlayerProgress.TryBuyAbility(_shopAbilities[index])) Refresh();
    }

    void OnStartRunClicked()
    {
        RunState.StartNewRun(_party, _upgrades);
        SceneManager.LoadScene(_mapSceneName);
    }

    void OnResetClicked()
    {
        PlayerProgress.ResetProgress();
        Refresh();
    }

    // ---------- UI ----------

    void Refresh()
    {
        if (_walletText != null) _walletText.text = $"Currency: {PlayerProgress.Currency}   Shards: {PlayerProgress.Shards}";

        RefreshUpgrades();
        RefreshAbilities();
    }

    void RefreshUpgrades()
    {
        for (int i = 0; i < _upgradeButtons.Count; i++)
        {
            bool hasUpgrade = i < _upgrades.Count && _upgrades[i] != null;
            _upgradeButtons[i].gameObject.SetActive(hasUpgrade);
            if (!hasUpgrade) continue;

            MetaUpgrade upgrade = _upgrades[i];
            int level = PlayerProgress.GetUpgradeLevel(upgrade);
            bool isMaxed = level >= upgrade.MaxLevel;

            string price = isMaxed ? "MAX" : $"{upgrade.GetCost(level)} currency";
            if (i < _upgradeTexts.Count) _upgradeTexts[i].text = $"{upgrade.UpgradeName}  Lv {level}/{upgrade.MaxLevel}\n{upgrade.Description}\n{price}";

            _upgradeButtons[i].interactable = PlayerProgress.CanBuyUpgrade(upgrade);
        }
    }

    void RefreshAbilities()
    {
        for (int i = 0; i < _abilityButtons.Count; i++)
        {
            bool hasAbility = i < _shopAbilities.Count;
            _abilityButtons[i].gameObject.SetActive(hasAbility);
            if (!hasAbility) continue;

            AbilityData ability = _shopAbilities[i];
            bool isOwned = PlayerProgress.IsAbilityUnlocked(ability);

            string price = isOwned ? "OWNED" : $"{ability.UnlockCost} shards";
            if (i < _abilityTexts.Count) _abilityTexts[i].text = $"{ability.AbilityName}\n{ability.Description}\n{price}";

            _abilityButtons[i].interactable = !isOwned && PlayerProgress.Shards >= ability.UnlockCost;
        }
    }
}
