using UnityEngine;

// permanent upgrade bought in the hub for currency, every level adds the bonuses again
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Somnia/Meta Upgrade")]
public class MetaUpgrade : ScriptableObject
{
    [SerializeField] private string _upgradeName;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private int _maxLevel = 3;
    // empty = the upgrade works for the whole party
    [SerializeField] private CharacterStats _hero;

    [Header("Cost")]
    [SerializeField] private int _baseCost = 50;
    // every bought level makes the next one more expensive by this amount
    [SerializeField] private int _costPerLevel = 25;

    [Header("Stat Bonuses Per Level")]
    [SerializeField] private int _maxHealth;
    [SerializeField] private int _maxMana;
    [SerializeField] private int _attack;
    [SerializeField] private int _defense;
    [SerializeField] private int _speed;

    public string UpgradeName => _upgradeName;
    public string Description => _description;
    public int MaxLevel => _maxLevel;
    public CharacterStats Hero => _hero;
    public bool IsPartyUpgrade => _hero == null;
    public int MaxHealth => _maxHealth;
    public int MaxMana => _maxMana;
    public int Attack => _attack;
    public int Defense => _defense;
    public int Speed => _speed;

    public bool AppliesTo(CharacterStats hero)
    {
        return _hero == null || _hero == hero;
    }

    public int GetCost(int currentLevel)
    {
        return _baseCost + _costPerLevel * currentLevel;
    }
}
