using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// rules of the map screen: creates the run map once, moves the party and starts what a node holds
public class MapController : MonoBehaviour
{
    [SerializeField] private MapConfig _config;
    [SerializeField] private MapView _mapView;

    [Header("Test Run (used when the scene is started directly)")]
    [SerializeField] private List<CharacterStats> _testParty = new List<CharacterStats>();
    // hub upgrades applied to the test run, their levels come from the save file
    [SerializeField] private List<MetaUpgrade> _testUpgrades = new List<MetaUpgrade>();
    // 0 = new random map every run, any other number always gives the same map
    [SerializeField] private int _fixedSeed;

    [Header("Scenes")]
    [SerializeField] private string _combatSceneName = "Combat";
    // empty name reloads this scene with a new test run, useful until the hub exists
    [SerializeField] private string _hubSceneName;

    [Header("Party Info (optional)")]
    [SerializeField] private TextMeshProUGUI _partyText;
    [SerializeField] private TextMeshProUGUI _seedText;

    [Header("Rest Site")]
    [SerializeField] private GameObject _restPanel;
    [SerializeField] private Button _healButton;
    [SerializeField] private Button _manaButton;
    [SerializeField] private TextMeshProUGUI _healButtonText;
    [SerializeField] private TextMeshProUGUI _manaButtonText;

    [Header("Message Panel (treasure, end of run)")]
    [SerializeField] private GameObject _messagePanel;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _messageButton;
    [SerializeField] private TextMeshProUGUI _messageButtonText;

    [Header("Blessings")]
    [SerializeField] private BlessingChoicePanel _blessingPanel;

    private MapData _map;
    private bool _isRunFinished;
    // the ambush message is open, closing it starts the fight
    private bool _isAmbushPending;

    void Start()
    {
        // scene started from the editor without the hub, begin a test run
        if (!RunState.IsRunActive) RunState.StartNewRun(_testParty, _testUpgrades);

        if (RunState.Map == null)
        {
            int seed = _fixedSeed != 0 ? _fixedSeed : Random.Range(1, int.MaxValue);
            RunState.Map = MapGenerator.Generate(_config, seed);
        }
        _map = RunState.Map;

        _healButton.onClick.AddListener(OnHealClicked);
        _manaButton.onClick.AddListener(OnManaClicked);
        _messageButton.onClick.AddListener(OnMessageClosed);

        if (_healButtonText != null) _healButtonText.text = $"Rest: heal {ToPercent(_config.RestHealPercent)} HP";
        if (_manaButtonText != null) _manaButtonText.text = $"Meditate: restore {ToPercent(_config.RestManaPercent)} MP";
        if (_seedText != null) _seedText.text = "Seed: " + _map.Seed;

        _restPanel.SetActive(false);
        _messagePanel.SetActive(false);
        _blessingPanel.Hide();

        _mapView.OnNodeClicked += HandleNodeClicked;
        _mapView.Build(_map);
        _mapView.Refresh(_map);
        _mapView.ScrollToCurrent(_map);
        UpdatePartyText();

        // a lost fight sends the player to the hub, so being back on the boss node means the boss is beaten
        if (_map.IsBossReached) FinishRun();
        else if (RunState.IsBlessingPending) OfferBlessing("VICTORY\nChoose a blessing", false, 0f);
    }

    void OnDestroy()
    {
        if (_mapView != null) _mapView.OnNodeClicked -= HandleNodeClicked;
    }

    void HandleNodeClicked(int index)
    {
        if (IsPanelOpen() || !_map.IsAvailable(index)) return;

        _map.MoveTo(index);
        _mapView.Refresh(_map);

        MapNode node = _map.Nodes[index];
        switch (node.Type)
        {
            case MapNodeType.Fight:
            case MapNodeType.Boss:
                StartFight(_config.GetPool(node));
                break;
            case MapNodeType.Elite:
                RunState.IsBlessingPending = true;
                StartFight(_config.GetPool(node));
                break;
            case MapNodeType.Rest:
                _restPanel.SetActive(true);
                break;
            case MapNodeType.Treasure:
                OpenTreasure();
                break;
            case MapNodeType.Event:
                OpenEvent();
                break;
        }
    }

    void StartFight(EncounterPool pool)
    {
        if (pool == null) Debug.LogWarning("MapController: no encounter pool for this node, combat scene will use its test enemies");

        RunState.CurrentEncounter = pool != null ? pool.GetRandom() : null;
        SceneManager.LoadScene(_combatSceneName);
    }

    // ---------- rest site ----------

    void OnHealClicked()
    {
        RunState.HealParty(_config.RestHealPercent);
        CloseRest();
    }

    void OnManaClicked()
    {
        RunState.RestoreManaParty(_config.RestManaPercent);
        CloseRest();
    }

    void CloseRest()
    {
        _restPanel.SetActive(false);
        UpdatePartyText();
    }

    // ---------- treasure ----------

    void OpenTreasure()
    {
        int currency = Random.Range(_config.TreasureCurrencyMin, _config.TreasureCurrencyMax + 1);
        PlayerProgress.AddCurrency(currency);
        PlayerProgress.AddShards(_config.TreasureShards);

        string text = $"TREASURE\n+{currency} currency";
        if (_config.TreasureShards > 0) text += $"\n+{_config.TreasureShards} shards";
        ShowMessage(text, "Take");
    }

    // ---------- events ----------

    // the ? node becomes one of three events, rolled when the player enters it
    void OpenEvent()
    {
        int totalWeight = _config.ShrineWeight + _config.BargainWeight + _config.AmbushWeight;
        int roll = Random.Range(0, Mathf.Max(totalWeight, 1));

        if (roll < _config.ShrineWeight)
        {
            OfferBlessing("SHRINE\nA quiet place in the dream. Choose a blessing", false, 0f);
        }
        else if (roll < _config.ShrineWeight + _config.BargainWeight)
        {
            string cost = ToPercent(_config.BargainHealthCost);
            OfferBlessing($"BARGAIN\nA voice offers power for {cost} of your HP", true, _config.BargainHealthCost);
        }
        else
        {
            _isAmbushPending = true;
            ShowMessage("AMBUSH!\nWin the fight to earn a blessing", "Fight");
        }
    }

    void StartAmbush()
    {
        _isAmbushPending = false;
        RunState.IsBlessingPending = true;
        StartFight(_config.GetFightPool(_map.CurrentNode.Floor));
    }

    // ---------- blessings ----------

    // healthCost is paid only if a blessing is taken, 0 means the blessing is free
    void OfferBlessing(string title, bool canLeave, float healthCost)
    {
        RunState.IsBlessingPending = false;

        List<RunBlessing> choices = _config.BlessingPool != null
            ? _config.BlessingPool.GetRandomChoices(_config.BlessingChoiceCount)
            : new List<RunBlessing>();

        if (choices.Count == 0)
        {
            Debug.LogWarning("MapController: blessing pool is empty or not set in MapConfig");
            return;
        }

        _blessingPanel.Show(title, choices, canLeave, blessing =>
        {
            if (blessing == null) return;

            if (healthCost > 0f) RunState.DamageParty(healthCost);
            RunState.AddBlessing(blessing);
            UpdatePartyText();
        });
    }

    // ---------- end of run ----------

    void FinishRun()
    {
        _isRunFinished = true;
        PlayerProgress.RegisterRunFinished();
        ShowMessage($"THE WORLD IS CLEARED\nFights won: {RunState.FightsWon}\nCurrency: {PlayerProgress.Currency}  Shards: {PlayerProgress.Shards}", "Return to hub");
    }

    void OnMessageClosed()
    {
        _messagePanel.SetActive(false);

        if (_isAmbushPending)
        {
            StartAmbush();
            return;
        }
        if (!_isRunFinished) return;

        RunState.EndRun();
        if (string.IsNullOrEmpty(_hubSceneName)) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        else SceneManager.LoadScene(_hubSceneName);
    }

    // ---------- helpers ----------

    void ShowMessage(string text, string buttonText)
    {
        _messageText.text = text;
        if (_messageButtonText != null) _messageButtonText.text = buttonText;
        _messagePanel.SetActive(true);
    }

    bool IsPanelOpen()
    {
        return _restPanel.activeSelf || _messagePanel.activeSelf || _blessingPanel.IsOpen;
    }

    void UpdatePartyText()
    {
        if (_partyText == null) return;

        StringBuilder builder = new StringBuilder();
        foreach (CharacterStats hero in RunState.Party)
        {
            builder.AppendLine($"{hero.CharacterName}  HP {RunState.GetHealth(hero)}/{RunState.GetMaxHealth(hero)}  MP {RunState.GetMana(hero)}/{RunState.GetMaxMana(hero)}");
        }

        if (RunState.Blessings.Count > 0)
        {
            builder.Append("Blessings:");
            foreach (RunBlessing blessing in RunState.Blessings) builder.Append(" " + blessing.BlessingName + ",");
            builder.Length--;
        }
        _partyText.text = builder.ToString();
    }

    string ToPercent(float value)
    {
        return Mathf.RoundToInt(value * 100f) + "%";
    }
}
