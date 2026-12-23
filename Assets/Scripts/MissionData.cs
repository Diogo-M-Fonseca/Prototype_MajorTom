using UnityEngine;

[CreateAssetMenu(fileName = "NewMission", menuName = "Game/Missions/Mission")]
public class MissionData : ScriptableObject
{
    [Tooltip("Identificador da missão. Se vazio, usa o nome do asset.")]
    [SerializeField] private string _id;

    [Tooltip("Nome mostrado ao jogador.")]
    [SerializeField] private string _displayName;

    [Tooltip("Descrição mostrada na janela de confirmação.")]
    [SerializeField, TextArea(2, 5)] private string _description;

    [Tooltip("Nome da cena da missão. Sem nome, a missão fica indisponível.")]
    [SerializeField] private string _sceneName;

    [Tooltip("Missão bloqueada: aparece no mapa com realce vermelho e não se pode escolher.")]
    [SerializeField] private bool _locked;

    [Tooltip("Ícone opcional da missão.")]
    [SerializeField] private Sprite _icon;

    public string Id => _id;
    public string DisplayName => string.IsNullOrEmpty(_displayName) ? name : _displayName;
    public string Description => _description;
    public string SceneName => _sceneName;
    public bool IsLocked => _locked;

    /// <summary>
    /// Verdadeiro se se pode escolher: não está bloqueada e tem cena para abrir.
    /// </summary>
    public bool IsAvailable => !_locked && !string.IsNullOrWhiteSpace(_sceneName);
    public Sprite Icon => _icon;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_id))
            _id = name;
    }
#endif
}