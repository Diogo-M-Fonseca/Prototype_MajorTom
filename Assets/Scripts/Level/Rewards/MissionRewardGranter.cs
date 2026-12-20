using System;
using TMPro;
using UnityEngine;

public class MissionRewardGranter : MonoBehaviour
{
    [Tooltip("Recompensa desta missão.")]
    [SerializeField] private MissionRewardData _reward;

    [Tooltip("LevelManager da cena. Vazio = procura-o sozinho.")]
    [SerializeField] private LevelManager _levelManager;

    [Header("Texto (opcional)")]
    [Tooltip("Texto onde mostrar o que foi recebido (por exemplo dentro do painel de vitória).")]
    [SerializeField] private TMP_Text _summaryText;

    [Tooltip("Formato do texto: {0} = dinheiro, {1} = recursos.")]
    [SerializeField] private string _summaryFormat = "+{0} $    +{1} recursos";

    private bool _paid;
    private LevelManager _bound;

    /// <summary>
    /// Dinheiro e recursos entregues, e se foi vitória.
    /// </summary>
    public event Action<int, int, bool> OnRewardGranted;

    private void OnEnable()
    {
        Bind(_levelManager);
    }

    private void Start()
    {
        if (_bound == null)
            Bind(FindFirstObjectByType<LevelManager>());
    }

    private void OnDisable()
    {
        Bind(null);
    }

    private void Bind(LevelManager manager)
    {
        if (_bound == manager)
            return;

        if (_bound != null)
        {
            _bound.OnLevelCompleted -= HandleVictory;
            _bound.OnLevelFailed -= HandleDefeat;
        }

        _bound = manager;

        if (_bound != null)
        {
            _bound.OnLevelCompleted += HandleVictory;
            _bound.OnLevelFailed += HandleDefeat;
        }
    }

    private void HandleVictory()
    {
        Grant(1f, true);
    }

    private void HandleDefeat()
    {
        float fraction = _reward != null ? _reward.DefeatFraction : 0f;
        Grant(fraction, false);
    }

    private void Grant(float fraction, bool victory)
    {
        if (_paid || _reward == null)
            return;

        _paid = true;

        int money = Mathf.RoundToInt(_reward.Money * fraction);
        int resources = Mathf.RoundToInt(_reward.Resources * fraction);

        RewardPayout.Pay(money, resources);

        if (_summaryText != null && (money > 0 || resources > 0))
            _summaryText.text = string.Format(_summaryFormat, money, resources);

        OnRewardGranted?.Invoke(money, resources, victory);
    }
}
