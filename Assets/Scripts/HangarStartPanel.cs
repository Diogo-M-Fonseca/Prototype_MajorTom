using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HangarStartPanel : MonoBehaviour
{
    [Tooltip("Estado do hangar.")]
    [SerializeField] private HangarController _hangar;

    [Tooltip("Objeto do botão que aparece e desaparece (o botão inteiro).")]
    [SerializeField] private GameObject _panel;

    [Tooltip("Botão de começar a missão.")]
    [SerializeField] private Button _button;

    [Tooltip("Grava o progresso antes de mudar de cena.")]
    [SerializeField] private ProgressSaver _saver;

    [Tooltip("Nome da cena da missão (tem de estar nos Build Settings).")]
    [SerializeField] private string _sceneName = "Concept_Mission";

    [Tooltip("Segundos a esperar antes de mostrar o botão ao voltar ao Hub (para a câmara chegar).")]
    [SerializeField, Min(0f)] private float _showDelay = 0.6f;

    private Coroutine _showRoutine;
    private bool _launching;

    private void OnEnable()
    {
        _hangar.OnStateChanged += HandleStateChanged;
        _button.onClick.AddListener(Launch);
    }

    private void OnDisable()
    {
        _hangar.OnStateChanged -= HandleStateChanged;
        _button.onClick.RemoveListener(Launch);
    }

    private void Start()
    {
        _panel.SetActive(_hangar.State == HangarState.Hub);
    }

    private void HandleStateChanged(HangarState state)
    {
        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
            _showRoutine = null;
        }

        if (state == HangarState.Hub)
            _showRoutine = StartCoroutine(ShowAfterDelay());
        else
            _panel.SetActive(false);
    }

    private IEnumerator ShowAfterDelay()
    {
        yield return new WaitForSecondsRealtime(_showDelay);
        _panel.SetActive(true);
        _showRoutine = null;
    }

    private void Launch()
    {
        if (_launching)
            return;

        _launching = true;
        _button.interactable = false;

        if (_saver != null)
            _saver.SaveNow();

        SceneManager.LoadScene(_sceneName);
    }
}