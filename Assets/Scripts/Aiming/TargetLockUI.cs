using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TargetLockUI : MonoBehaviour
{
    [Header("Raiz")]
    [Tooltip("Objeto que se ativa quando há um alvo bloqueado e se desativa quando não há.")]
    [SerializeField] private RectTransform _root;

    [Header("Linha")]
    [Tooltip("Linha que liga a caixa do alvo à caixa de lead.")]
    [SerializeField] private RectTransform _line;
    [Tooltip("Imagem da linha.")]
    [SerializeField] private Image _lineImage;

    [Header("Caixa do alvo")]
    [Tooltip("Retículo em cantos à volta do alvo bloqueado.")]
    [SerializeField] private RectTransform _targetBox;
    [Tooltip("Imagem da caixa do alvo (recebe a cor do estado).")]
    [SerializeField] private Image _targetImage;
    [Tooltip("Texto com a distância ao alvo, em metros.")]
    [SerializeField] private TMP_Text _distanceLabel;

    [Header("Caixa de lead")]
    [Tooltip("Quadrado que mostra para onde apontar para acertar no alvo.")]
    [SerializeField] private RectTransform _leadBox;
    [Tooltip("Imagem da caixa de lead (recebe a cor do estado).")]
    [SerializeField] private Image _leadImage;

    [Header("Posição prevista")]
    [Tooltip("Anel que mostra onde o alvo vai estar quando o projétil chegar.")]
    [SerializeField] private RectTransform _predictBox;
    [Tooltip("Imagem do anel de posição prevista.")]
    [SerializeField] private Image _predictImage;

    public RectTransform Root => _root;
    public RectTransform Line => _line;
    public Image LineImage => _lineImage;
    public RectTransform TargetBox => _targetBox;
    public Image TargetImage => _targetImage;
    public TMP_Text DistanceLabel => _distanceLabel;
    public RectTransform LeadBox => _leadBox;
    public Image LeadImage => _leadImage;
    public RectTransform PredictBox => _predictBox;
    public Image PredictImage => _predictImage;

    /// <summary>
    /// Aplica o estilo: sprites (se definidos), fonte e tamanho do texto de distância.
    /// </summary>
    public void ApplyStyle(AimStyle style)
    {
        if (style == null)
            return;

        SetSprite(_targetImage, style.TargetSprite);
        SetSprite(_leadImage, style.LeadSprite);
        SetSprite(_predictImage, style.PredictSprite);

        if (_distanceLabel != null)
        {
            _distanceLabel.fontSize = style.LabelFontSize;

            if (style.LabelFont != null)
                _distanceLabel.font = style.LabelFont;
        }
    }

    private static void SetSprite(Image image, Sprite sprite)
    {
        if (image != null && sprite != null)
            image.sprite = sprite;
    }
}
