using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class AddOnCreator : MonoBehaviour
{
    public List<string> AvailableStats;
    public int MaxLevel;
    
    private void Awake()
    {
        var randomMod = Random.Range(0, AvailableStats.Count);
        var randomLevel = Random.Range(1, MaxLevel + 1);
        
        var modifier = new Modifier(AvailableStats[randomMod], randomLevel);
        
        Debug.Log("Created new modifier for: " + modifier.Stat + ", with level: " + modifier.Level);

        var modifiers = new List<Modifier>();
        modifiers.Add(modifier);
        
        var AddOn = new AAddOn(modifiers);
        
        Debug.Log("Created new AddOn");
    }
}
