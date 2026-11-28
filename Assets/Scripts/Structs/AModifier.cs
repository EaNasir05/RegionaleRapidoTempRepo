using System.Collections.Generic;
using UnityEngine;

public struct Modifier
{
    public string Stat;
    
    public int Level;

    public Modifier(string stat, int level)
    {
        Stat = stat;
        
        Level = level;
    }
}
