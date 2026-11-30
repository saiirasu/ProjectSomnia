using System.Collections.Generic;
using UnityEngine;

// all blessings that can be offered in one world
[CreateAssetMenu(fileName = "NewBlessingPool", menuName = "Somnia/Blessing Pool")]
public class BlessingPool : ScriptableObject
{
    [SerializeField] private List<RunBlessing> _blessings = new List<RunBlessing>();

    // up to count different blessings in random order
    public List<RunBlessing> GetRandomChoices(int count)
    {
        List<RunBlessing> shuffled = new List<RunBlessing>();
        foreach (RunBlessing blessing in _blessings)
        {
            if (blessing != null && !shuffled.Contains(blessing)) shuffled.Add(blessing);
        }

        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        if (shuffled.Count > count) shuffled.RemoveRange(count, shuffled.Count - count);
        return shuffled;
    }
}
