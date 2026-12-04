using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// hub screen between runs: upgrades and abilities by tabs, heroes joining the party, tavern, new run
public class HubController : MonoBehaviour
{
    [Header("Heroes")]
    // every hero of the game and how they join, list order = party order in combat
    [SerializeField] private List<HeroUnlock> _heroes = new List<HeroUnlock>();

    [Header("Run")]
    [SerializeField] private string _mapSceneName = "Map";
    [SerializeField] private Button _startRunButton;

    [Header("Wallet")]
    [SerializeField] private TextMeshProUGUI _walletText;

    [Header("Tabs")]
    // first button = Party, then one per hero in the same order as _heroes, labels are set by code
    [SerializeField] private List<Button> _tabButtons = new List<Button>();

    [Header("Upgrades (bought with currency)")]
    // all upgrades of the game, buttons show only the ones of the selected tab
    [SerializeField] private List<MetaUpgrade> _upgrades = new List<MetaUpgrade>();
    [SerializeField] private List<Button> _upgradeButtons = new List<Button>();
    [SerializeField] private List<TextMeshProUGUI> _upgradeTexts = new List<TextMeshProUGUI>();

    [Header("Abilities (bought with shards)")]
    // filled with locked abilities of the selected tab, extra buttons are hidden
    [SerializeField] private List<Button> _abilityButtons = new List<Button>();
    [SerializeField] private List<TextMeshProUGUI> _abilityTexts = new List<TextMeshProUGUI>();

    [Header("Tavern")]
    [SerializeField] private Button _tavernButton;
    [SerializeField] private GameObject _tavernPanel;
    [SerializeField] private TextMeshProUGUI _tavernText;
    [SerializeField] private Button _recruitButton;
    [SerializeField] private TextMeshProUGUI _recruitButtonText;
    [SerializeField] private Button _tavernCloseButton;

    [Header("Message")]
    // shown when a hero joins after a run
    [SerializeField] private GameObject _messagePanel;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _messageCloseButton;

    [Header("Debug (optional)")]
    [SerializeField] private Button _resetProgressButton;

    private readonly List<CharacterStats> _party = new List<CharacterStats>();
    private readonly List<MetaUpgrade> _shownUpgrades = new List<MetaUpgrade>();
    private readonly List<AbilityData> _shownAbilities = new List<AbilityData>();

    // 0 = Party tab, 1.. = hero tabs (index in _heroes + 1)
    private int _selectedTab;

    void Start()
    {
        // the hub is only reached after a run ended, but clear it anyway in case of a direct scene start
        RunState.EndRun();

        _startRunButton.onClick.AddListener(OnStartRunClicked);
        if (_resetProgressButton != null) _resetProgressButton.onClick.AddListener(OnResetClicked);
        if (_tavernButton != null) _tavernButton.onClick.AddListener(OpenTavern);
        if (_recruitButton != null) _recruitButton.onClick.AddListener(OnRecruitClicked);
        if (_tavernCloseButton != null) _tavernCloseButton.onClick.AddListener(() => _tavernPanel.SetActive(false));
        if (_messageCloseButton != null) _messageCloseButton.onClick.AddListener(() => _messagePanel.SetActive(false));

        for (int i = 0; i < _tabButtons.Count; i++)
        {
            int index = i;
            _tabButtons[i].onClick.AddListener(() => SelectTab(index));
        }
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

        if (_tavernPanel != null) _tavernPanel.SetActive(false);
        if (_messagePanel != null) _messagePanel.SetActive(false);

        CheckHeroesJoining();
        Refresh();
    }

    // ---------- heroes ----------

    // heroes that join after N runs are unlocked here, the first time the hub sees enough runs
    void CheckHeroesJoining()
    {
        string message = "";
        foreach (HeroUnlock unlock in _heroes)
        {
            if (unlock.Hero == null || unlock.UnlockType != HeroUnlockType.AfterRuns) continue;
            if (unlock.IsUnlocked || PlayerProgress.RunsFinished < unlock.RunsRequired) continue;

            PlayerProgress.UnlockHero(unlock.Hero);
            message += $"{unlock.Hero.CharacterName} joined the party!\n{unlock.Story}\n\n";
        }

        if (message != "" && _messagePanel != null)
        {
            _messageText.text = message.Trim();
            _messagePanel.SetActive(true);
        }
    }

    void CollectParty()
    {
        _party.Clear();
        foreach (HeroUnlock unlock in _heroes)
        {
            if (unlock.Hero != null && unlock.IsUnlocked) _party.Add(unlock.Hero);
        }
    }

    // null on the Party tab
    CharacterStats GetSelectedHero()
    {
        if (_selectedTab == 0) return null;
        return _heroes[_selectedTab - 1].Hero;
    }

    // ---------- tavern ----------

    // the tavern offers the first recruitable hero that has not joined yet
    HeroUnlock GetTavernHero()
    {
        foreach (HeroUnlock unlock in _heroes)
        {
            if (unlock.Hero != null && unlock.UnlockType == HeroUnlockType.Recruit && !unlock.IsUnlocked) return unlock;
        }
        return null;
    }

    void OpenTavern()
    {
        _tavernPanel.SetActive(true);
        RefreshTavern();
    }

    void OnRecruitClicked()
    {
        HeroUnlock unlock = GetTavernHero();
        if (unlock == null) return;

        if (PlayerProgress.TryRecruitHero(unlock.Hero, unlock.RecruitCost))
        {
            _tavernText.text = $"{unlock.Hero.CharacterName} joined the party!";
            _recruitButton.gameObject.SetActive(false);
            Refresh(false);
        }
    }

    // ---------- buttons ----------

    void SelectTab(int index)
    {
        _selectedTab = index;
        Refresh();
    }

    void OnUpgradeClicked(int index)
    {
        if (PlayerProgress.TryBuyUpgrade(_shownUpgrades[index])) Refresh();
    }

    void OnAbilityClicked(int index)
    {
        if (PlayerProgress.TryBuyAbility(_shownAbilities[index])) Refresh();
    }

    void OnStartRunClicked()
    {
        CollectParty();
        RunState.StartNewRun(_party, _upgrades);
        SceneManager.LoadScene(_mapSceneName);
    }

    void OnResetClicked()
    {
        PlayerProgress.ResetProgress();
        _selectedTab = 0;
        Refresh();
    }

    // ---------- UI ----------

    // the tavern refreshes itself after a recruit, so it can pass false here
    void Refresh(bool refreshTavern = true)
    {
        CollectParty();

        // a tab of a hero that is locked again (after a reset) cannot stay selected
        if (_selectedTab > 0 && !_heroes[_selectedTab - 1].IsUnlocked) _selectedTab = 0;

        if (_walletText != null) _walletText.text = $"Currency: {PlayerProgress.Currency}   Shards: {PlayerProgress.Shards}";

        RefreshTabs();
        RefreshUpgrades();
        RefreshAbilities();
        if (refreshTavern && _tavernPanel != null && _tavernPanel.activeSelf) RefreshTavern();
    }

    void RefreshTabs()
    {
        for (int i = 0; i < _tabButtons.Count; i++)
        {
            bool isShown = i == 0 || (i - 1 < _heroes.Count && _heroes[i - 1].Hero != null && _heroes[i - 1].IsUnlocked);
            _tabButtons[i].gameObject.SetActive(isShown);
            if (!isShown) continue;

            TextMeshProUGUI label = _tabButtons[i].GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = i == 0 ? "Party" : _heroes[i - 1].Hero.CharacterName;

            // the selected tab is shown as a disabled button
            _tabButtons[i].interactable = i != _selectedTab;
        }
    }

    void RefreshUpgrades()
    {
        CharacterStats selectedHero = GetSelectedHero();

        _shownUpgrades.Clear();
        foreach (MetaUpgrade upgrade in _upgrades)
        {
            if (upgrade != null && upgrade.Hero == selectedHero) _shownUpgrades.Add(upgrade);
        }

        for (int i = 0; i < _upgradeButtons.Count; i++)
        {
            bool hasUpgrade = i < _shownUpgrades.Count;
            _upgradeButtons[i].gameObject.SetActive(hasUpgrade);
            if (!hasUpgrade) continue;

            MetaUpgrade upgrade = _shownUpgrades[i];
            int level = PlayerProgress.GetUpgradeLevel(upgrade);
            bool isMaxed = level >= upgrade.MaxLevel;

            string price = isMaxed ? "MAX" : $"{upgrade.GetCost(level)} currency";
            if (i < _upgradeTexts.Count) _upgradeTexts[i].text = $"{upgrade.UpgradeName}  Lv {level}/{upgrade.MaxLevel}\n{upgrade.Description}\n{price}";

            _upgradeButtons[i].interactable = PlayerProgress.CanBuyUpgrade(upgrade);
        }
    }

    // abilities belong to one hero, so the Party tab has none,
    // already bought ones stay in the list as "owned"
    void RefreshAbilities()
    {
        CharacterStats selectedHero = GetSelectedHero();

        _shownAbilities.Clear();
        if (selectedHero != null)
        {
            foreach (AbilityData ability in selectedHero.Abilities)
            {
                if (ability == null || ability.IsUnlockedByDefault) continue;
                _shownAbilities.Add(ability);
            }
        }

        for (int i = 0; i < _abilityButtons.Count; i++)
        {
            bool hasAbility = i < _shownAbilities.Count;
            _abilityButtons[i].gameObject.SetActive(hasAbility);
            if (!hasAbility) continue;

            AbilityData ability = _shownAbilities[i];
            bool isOwned = PlayerProgress.IsAbilityUnlocked(ability);

            string price = isOwned ? "OWNED" : $"{ability.UnlockCost} shards";
            if (i < _abilityTexts.Count) _abilityTexts[i].text = $"{ability.AbilityName}\n{ability.Description}\n{price}";

            _abilityButtons[i].interactable = !isOwned && PlayerProgress.Shards >= ability.UnlockCost;
        }
    }

    void RefreshTavern()
    {
        HeroUnlock unlock = GetTavernHero();
        if (unlock == null)
        {
            _tavernText.text = "The tavern is quiet. Nobody is looking for work.";
            _recruitButton.gameObject.SetActive(false);
            return;
        }

        _tavernText.text = $"{unlock.Hero.CharacterName}\n{unlock.Story}";
        _recruitButton.gameObject.SetActive(true);
        _recruitButton.interactable = PlayerProgress.Shards >= unlock.RecruitCost;
        if (_recruitButtonText != null) _recruitButtonText.text = $"Recruit ({unlock.RecruitCost} shards)";
    }
}
