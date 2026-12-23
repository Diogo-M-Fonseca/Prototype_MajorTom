using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LeadSceneButton : MonoBehaviour
{
    [Tooltip("Botão que dispara a mudança de cena.")]
    [SerializeField] private Button _button;

    [Tooltip("Nome da cena a carregar (tem de estar nos Build Settings).")]
    [SerializeField] private string _sceneName = "Mission_Map";

    [Tooltip("Grava o progresso antes de mudar de cena (opcional).")]
    [SerializeField] private ProgressSaver _saver;

    [Tooltip("Limpa a missão escolhida ao sair (use ao voltar ao mapa).")]
    [SerializeField] private bool _clearMissionSelection = true;

    private bool _loading;

    private void OnEnable()
    {
        _button.onClick.AddListener(Load);
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(Load);
    }

    private void Load()
    {
        if (_loading)
            return;

        _loading = true;

        if (_saver != null)
            _saver.SaveNow();

        if (_clearMissionSelection)
            MissionSelection.Clear();

        SceneManager.LoadScene(_sceneName);
    }
}
