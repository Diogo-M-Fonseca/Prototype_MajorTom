using TMPro;
using UnityEngine;

public class DialogueView : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _speakerText;
    [SerializeField] private TMP_Text _bodyText;
    [Tooltip("Opcional: ícone 'continuar' mostrado quando o texto está completo.")]
    [SerializeField] private GameObject _continueIcon;

    private void Awake() => SetVisible(false);

    public void SetVisible(bool visible)
    {
        if (_root != null) _root.SetActive(visible);
    }

    public void ShowLine(string speaker, string text)
    {
        if (_speakerText != null)
        {
            _speakerText.text = speaker;
            _speakerText.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
        }
        _bodyText.text = text;
        _bodyText.maxVisibleCharacters = 0;
        SetContinueIcon(false);
    }

    public int CharCount()
    {
        _bodyText.ForceMeshUpdate();
        return _bodyText.textInfo.characterCount;
    }

    public void SetVisibleChars(int count) => _bodyText.maxVisibleCharacters = count;
    public void SetContinueIcon(bool on) { if (_continueIcon != null) _continueIcon.SetActive(on); }
}
