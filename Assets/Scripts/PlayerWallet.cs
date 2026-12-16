using System;
using UnityEngine;

public class PlayerWallet : MonoBehaviour, ISaveParticipant
{
    [Tooltip("Dinheiro de um jogo novo (ignorado se existir save).")]
    [SerializeField, Min(0)] private int _startMoney;

    [Tooltip("Recursos de um jogo novo (ignorado se existir save).")]
    [SerializeField, Min(0)] private int _startResources;

    private int _money;
    private int _resources;

    public int Money => _money;
    public int Resources => _resources;

    public event Action OnChanged;

    private void Awake()
    {
        _money = _startMoney;
        _resources = _startResources;
    }

    public bool CanAfford(UpgradeCost cost)
    {
        return cost == null || (_money >= cost.Money && _resources >= cost.Resources);
    }

    public bool TrySpend(UpgradeCost cost)
    {
        if (!CanAfford(cost))
            return false;

        if (cost != null)
        {
            _money -= cost.Money;
            _resources -= cost.Resources;
        }
        OnChanged?.Invoke();
        return true;
    }

    public void Add(int money, int resources)
    {
        _money += Mathf.Max(0, money);
        _resources += Mathf.Max(0, resources);
        OnChanged?.Invoke();
    }

    public void Capture(SaveData data)
    {
        data.Money = _money;
        data.Resources = _resources;
    }

    public void Restore(SaveData data)
    {
        _money = data.Money;
        _resources = data.Resources;
        OnChanged?.Invoke();
    }
}
