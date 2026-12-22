using UnityEngine;
using UnityEngine.UI;
using TMPro;

// HP/MP panel of one unit, any field except _unit can be left empty
public class UnitHUD : MonoBehaviour
{
    [SerializeField] private CombatUnit _unit;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _hpText;
    [SerializeField] private TextMeshProUGUI _mpText;
    // Image Type must be Filled
    [SerializeField] private Image _hpFill;
    [SerializeField] private Image _mpFill;
    // hidden while the hero has no portrait sprite
    [SerializeField] private Image _portraitImage;

    [Header("Follow Active Hero (optional)")]
    // if set, the panel switches to the hero whose turn it is and to a hero that gets hit,
    // _unit is only the first one shown
    [SerializeField] private CombatManager _combatManager;

    private CombatUnit _boundUnit;

    void Start()
    {
        // slot is not used in this fight
        if (!_unit.IsInitialized)
        {
            gameObject.SetActive(false);
            return;
        }

        if (_combatManager != null)
        {
            _combatManager.OnTurnStarted += HandleTurnStarted;
            _combatManager.OnUnitHit += HandleUnitHit;
        }

        Bind(_unit);
    }

    void OnDestroy()
    {
        if (_combatManager != null)
        {
            _combatManager.OnTurnStarted -= HandleTurnStarted;
            _combatManager.OnUnitHit -= HandleUnitHit;
        }
        Unbind();
    }

    // enemy turns keep the last hero on screen
    void HandleTurnStarted(CombatUnit unit)
    {
        if (unit.IsPlayerTeam) Bind(unit);
    }

    // the player sees whose HP just went down, the next hero turn switches back
    void HandleUnitHit(CombatUnit unit)
    {
        if (unit.IsPlayerTeam) Bind(unit);
    }

    void Bind(CombatUnit unit)
    {
        if (unit == _boundUnit) return;

        Unbind();
        _boundUnit = unit;

        if (_nameText != null) _nameText.text = unit.Stats.CharacterName;
        if (_portraitImage != null)
        {
            _portraitImage.sprite = unit.Stats.Portrait;
            _portraitImage.enabled = unit.Stats.Portrait != null;
        }

        unit.Health.OnHealthChanged += UpdateHealth;
        unit.Health.OnManaChanged += UpdateMana;

        UpdateHealth(unit.Health.CurrentHealth, unit.Health.MaxHealth);
        UpdateMana(unit.Health.CurrentMana, unit.Health.MaxMana);
    }

    void Unbind()
    {
        if (_boundUnit == null) return;

        _boundUnit.Health.OnHealthChanged -= UpdateHealth;
        _boundUnit.Health.OnManaChanged -= UpdateMana;
        _boundUnit = null;
    }

    void UpdateHealth(int current, int max)
    {
        if (_hpText != null) _hpText.text = $"HP {current} / {max}";
        if (_hpFill != null) _hpFill.fillAmount = max > 0 ? (float)current / max : 0f;
    }

    void UpdateMana(int current, int max)
    {
        if (_mpText != null) _mpText.text = $"MP {current} / {max}";
        if (_mpFill != null) _mpFill.fillAmount = max > 0 ? (float)current / max : 0f;
    }
}
