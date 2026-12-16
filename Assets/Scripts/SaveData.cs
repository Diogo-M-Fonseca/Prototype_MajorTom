using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;

    [SerializeField] private int _version = CurrentVersion;
    [SerializeField] private int _money;
    [SerializeField] private int _resources;
    [SerializeField] private List<string> _storedUpgrades = new List<string>();
    [SerializeField] private List<SavedPlacement> _placements = new List<SavedPlacement>();
    [SerializeField] private List<string> _ownedWeapons = new List<string>();
    [SerializeField] private List<SavedSlot> _equippedWeapons = new List<SavedSlot>();

    public int Version => _version;
    public int Money { get => _money; set => _money = value; }
    public int Resources { get => _resources; set => _resources = value; }
    public List<string> StoredUpgrades => _storedUpgrades;
    public List<SavedPlacement> Placements => _placements;
    public List<string> OwnedWeapons => _ownedWeapons;
    public List<SavedSlot> EquippedWeapons => _equippedWeapons;
}
