using UnityEngine;

// temporary bonus for the whole party, lasts until the run ends
[CreateAssetMenu(fileName = "NewBlessing", menuName = "Somnia/Run Blessing")]
public class RunBlessing : ScriptableObject
{
    [SerializeField] private string _blessingName;
    [SerializeField, TextArea] private string _description;

    [Header("Stat Bonuses")]
    [SerializeField] private int _maxHealth;
    [SerializeField] private int _maxMana;
    [SerializeField] private int _attack;
    [SerializeField] private int _defense;
    [SerializeField] private int _speed;

    public string BlessingName => _blessingName;
    public string Description => _description;
    public int MaxHealth => _maxHealth;
    public int MaxMana => _maxMana;
    public int Attack => _attack;
    public int Defense => _defense;
    public int Speed => _speed;
}
