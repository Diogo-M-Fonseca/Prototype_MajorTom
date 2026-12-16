using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Game/Upgrades/Upgrade")]
public class UpgradeData : ScriptableObject
{
    [Tooltip("Identificador estável (usado em saves). Não mudar depois de lançado.")]
    [SerializeField] private string _id;

    [Tooltip("Nome mostrado ao jogador.")]
    [SerializeField] private string _displayName;

    [Tooltip("Descrição mostrada ao jogador.")]
    [SerializeField, TextArea(2, 4)] private string _description;

    [Tooltip("Ícone do upgrade.")]
    [SerializeField] private Sprite _icon;

    [Tooltip("Cor de destaque da peça na grelha.")]
    [SerializeField] private Color _color = Color.cyan;

    [Tooltip("Preço em dinheiro e/ou recursos.")]
    [SerializeField] private UpgradeCost _cost;

    [Tooltip("Forma que ocupa na grelha da nave.")]
    [SerializeField] private UpgradeShape _shape;

    [Tooltip("Efeitos aplicados enquanto o upgrade está instalado.")]
    [SerializeField] private UpgradeEffect[] _effects;

    public string Id => _id;
    public string DisplayName => _displayName;
    public string Description => _description;
    public Sprite Icon => _icon;
    public Color Color => _color;
    public UpgradeCost Cost => _cost;
    public UpgradeShape Shape => _shape;
    public UpgradeEffect[] Effects => _effects;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_id))
            _id = name;
    }
#endif
}