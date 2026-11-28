using System;
using UnityEngine;

public class StatManager : MonoBehaviour
{
    public Action<PlayerStats> OnKeyPressed;
    
    private static StatManager instance;

    public static StatManager Instance
    {
        get
        {
            if (instance == null)
            {
                Debug.LogError("The singleton is null!");
            }
            
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(this);
            return;
        }

        instance = this;
        
        Debug.Log("the StatManager instance is created as: " + gameObject.name);
    }
}