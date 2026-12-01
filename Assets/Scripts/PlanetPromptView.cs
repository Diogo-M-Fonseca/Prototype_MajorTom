using TMPro;
using UnityEngine;

public class PlanetPromptView : MonoBehaviour
{
    [Tooltip("Texto do aviso de entrega (ex.: \"[E] Entregar recursos\").")]
    [SerializeField] private TMP_Text _promptLabel;

    [Tooltip("Texto com a informação do planeta focado pelo lock de alvo.")]
    [SerializeField] private TMP_Text _infoLabel;

    private Object _promptOwner;
    private Object _infoOwner;

    /// <summary>Instância ativa na cena (null se não houver nenhuma).</summary>
    public static PlanetPromptView Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void OnEnable()
    {
        Instance = this;
        SetActive(_promptLabel, false);
        SetActive(_infoLabel, false);
    }

    private void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Mostra o aviso de entrega. O último <paramref name="owner"/> a pedir fica com o texto.</summary>
    public void ShowPrompt(Object owner, string text, Color color, Vector2 screenPosition)
    {
        _promptOwner = owner;
        Show(_promptLabel, text, color, screenPosition);
    }

    /// <summary>Esconde o aviso, mas só se <paramref name="owner"/> for quem o está a mostrar.</summary>
    public void HidePrompt(Object owner)
    {
        if (_promptOwner != owner)
            return;

        _promptOwner = null;
        SetActive(_promptLabel, false);
    }

    /// <summary>Mostra a informação do planeta focado. O último <paramref name="owner"/> a pedir fica com o texto.</summary>
    public void ShowInfo(Object owner, string text, Color color, Vector2 screenPosition)
    {
        _infoOwner = owner;
        Show(_infoLabel, text, color, screenPosition);
    }

    /// <summary>Esconde a informação, mas só se <paramref name="owner"/> for quem a está a mostrar.</summary>
    public void HideInfo(Object owner)
    {
        if (_infoOwner != owner)
            return;

        _infoOwner = null;
        SetActive(_infoLabel, false);
    }

    private static void Show(TMP_Text label, string text, Color color, Vector2 screenPosition)
    {
        if (label == null)
            return;

        label.gameObject.SetActive(true);
        label.color = color;
        label.text = text;
        label.rectTransform.position = new Vector3(screenPosition.x, screenPosition.y, 0f);
    }

    private static void SetActive(TMP_Text label, bool active)
    {
        if (label != null)
            label.gameObject.SetActive(active);
    }
}

