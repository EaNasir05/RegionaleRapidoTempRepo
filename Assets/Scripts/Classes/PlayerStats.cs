using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public List<string> statsNames;
    public List<int> statsDefaultValue;
    
    Dictionary<string, int> stats = new();

    private void Awake()
    {
        for (int i = 0; i < statsNames.Count; i++)
        {
            stats.TryAdd(statsNames[i], statsDefaultValue[i]);
        }
    }

    private void Start()
    {
        StatManager.Instance.OnKeyPressed.Invoke(this);
    }
    
    private void Update()
    {
        //for (int i = 0; i < stats.Count; i++)
        //{
        //    Debug.Log(stats[statsNames[i]]);
        //}
    }

    public Dictionary<string, int> GetStats()
    {
        return stats;
    }

    public void AddStats(string stat, int value)
    {
        stats[stat] += value;
    }
}
