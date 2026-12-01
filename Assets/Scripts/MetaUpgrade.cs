using UnityEngine;

// permanent party upgrade bought in the hub for currency, every level adds the bonuses again
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Somnia/Meta Upgrade")]
public class MetaUpgrade : ScriptableObject
{
    [SerializeField] private string _upgradeName;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private int _maxLevel = 3;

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
    public int MaxHealth => _maxHealth;
    public int MaxMana => _maxMana;
    public int Attack => _attack;
    public int Defense => _defense;
    public int Speed => _speed;

    public int GetCost(int currentLevel)
    {
        return _baseCost + _costPerLevel * currentLevel;
    }
}
