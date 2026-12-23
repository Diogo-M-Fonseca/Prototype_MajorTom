using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MissionConfirmPanel : MonoBehaviour
{
    private const string CancelActionName = "UI/Cancel";

    [Tooltip("A janela inteira, que aparece e desaparece. Tem de ser outro objeto, não este.")]
    [SerializeField] private GameObject _root;

    [Tooltip("Título da janela.")]
    [SerializeField] private TMP_Text _titleText;

    [Tooltip("Formato do título.")]
    [SerializeField] private string _titleFormat = "Iniciar a missão \"{0}\"?";

    [Tooltip("Descrição da missão.")]
    [SerializeField] private TMP_Text _descriptionText;

    [Tooltip("Ícone da missão.")]
    [SerializeField] private Image _iconImage;

    [Tooltip("Botão de confirmar.")]
    [SerializeField] private Button _confirmButton;

    [Tooltip("Botão de cancelar.")]
    [SerializeField] private Button _cancelButton;

    private InputAction _cancelAction;

    public bool IsOpen => _root != null && _root.activeSelf;

    /// <summary>
    /// O jogador confirmou a missão.
    /// </summary>
    public event Action OnConfirmed;

    /// <summary>
    /// O jogador cancelou (botão ou Esc).
    /// </summary>
    public event Action OnCancelled;

    private void Awake()
    {
        _cancelAction = InputSystem.actions.FindAction(CancelActionName);
    }

    private void OnEnable()
    {
        _confirmButton.onClick.AddListener(Confirm);
        _cancelButton.onClick.AddListener(Cancel);
    }

    private void OnDisable()
    {
        _confirmButton.onClick.RemoveListener(Confirm);
        _cancelButton.onClick.RemoveListener(Cancel);
    }

    private void Start()
    {
        _root.SetActive(false);
    }

    private void Update()
    {
        if (IsOpen && _cancelAction != null && _cancelAction.WasPressedThisFrame())
            Cancel();
    }

    public void Show(MissionData mission)
    {
        if (mission == null)
            return;

        if (_titleText != null)
            _titleText.text = string.Format(_titleFormat, mission.DisplayName);

        if (_descriptionText != null)
            _descriptionText.text = mission.Description;

        if (_iconImage != null)
        {
            _iconImage.sprite = mission.Icon;
            _iconImage.enabled = mission.Icon != null;
        }

        _root.SetActive(true);
    }

    public void Hide()
    {
        _root.SetActive(false);
    }

    private void Confirm()
    {
        Hide();
        OnConfirmed?.Invoke();
    }

    private void Cancel()
    {
        Hide();
        OnCancelled?.Invoke();
    }
}