using System.Collections.Generic;
using UnityEngine;

public struct AAddOn
{
    private Dictionary<Modifier, int> Modifiers;

    public AAddOn(List<Modifier> modifier)
    {
        Modifiers = new Dictionary<Modifier, int>();

        for (int i = 0; i < modifier.Count; i++)
        {
            Modifiers.TryAdd(modifier[i], modifier[i].Level);
        }

        if (StatManager.Instance != null)
        {
            StatManager.Instance.OnKeyPressed += ApplyEffect;
        }
    }

    public void ApplyEffect(PlayerStats playerStats)
    {
        foreach (var modifier in Modifiers)
        {
            if (playerStats.GetStats().ContainsKey(modifier.Key.Stat))
            {
                playerStats.AddStats(modifier.Key.Stat, modifier.Key.Level);
                
                Debug.Log("Stat: " + modifier.Key.Stat + ", Value: " + playerStats.GetStats()[modifier.Key.Stat]);
            }
        }
    }
}
