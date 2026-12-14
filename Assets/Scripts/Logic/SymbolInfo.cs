using System;
using UnityEngine;

[Serializable]
public class SymbolInfo
{
    public string id;
    public Sprite sprite;
    public int payoutMultiplier;
    [Min(1)] public int weight = 10;
    public bool triggersFreeSpins;
}
