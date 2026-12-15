using TMPro;
using UnityEngine;

[CreateAssetMenu(fileName = "AimStyle", menuName = "Game/Aim/Aim Style")]
public class AimStyle : ScriptableObject
{
    [Header("Mira (crosshair)")]
    [Tooltip("Sprite da mira. Vazio = o que o Image da mira já tem.")]
    [SerializeField] private Sprite _crosshairSprite;

    [Tooltip("Tamanho da mira em pixels.")]
    [SerializeField] private Vector2 _crosshairSize = new Vector2(32f, 32f);

    [Tooltip("Cor da mira.")]
    [SerializeField] private Color _crosshairColor = new Color(1f, 1f, 1f, 0.85f);

    [Header("Caixa do alvo")]
    [Tooltip("Sprite do retículo à volta do alvo bloqueado. Vazio = o que a UI já tem.")]
    [SerializeField] private Sprite _targetSprite;

    [Tooltip("Tamanho da caixa do alvo em pixels.")]
    [SerializeField, Min(1f)] private float _targetSize = 70f;

    [Header("Caixa de lead")]
    [Tooltip("Sprite do quadrado que mostra para onde apontar. Vazio = o que a UI já tem.")]
    [SerializeField] private Sprite _leadSprite;

    [Tooltip("Tamanho da caixa de lead em pixels.")]
    [SerializeField, Min(1f)] private float _leadSize = 44f;

    [Header("Posição prevista")]
    [Tooltip("Sprite do anel da posição prevista. Vazio = o que a UI já tem.")]
    [SerializeField] private Sprite _predictSprite;

    [Tooltip("Tamanho do anel da posição prevista em pixels.")]
    [SerializeField, Min(1f)] private float _predictSize = 26f;

    [Header("Linha")]
    [Tooltip("Espessura da linha entre a caixa do alvo e a de lead, em pixels.")]
    [SerializeField, Min(0.5f)] private float _lineThickness = 2f;

    [Tooltip("Opacidade da linha (0 a 1).")]
    [SerializeField, Range(0f, 1f)] private float _lineAlpha = 0.45f;

    [Header("Texto da distância")]
    [Tooltip("Tamanho da letra do texto de distância.")]
    [SerializeField, Min(1f)] private float _labelFontSize = 18f;

    [Tooltip("Fonte do texto de distância. Vazio = a fonte padrão do TextMeshPro.")]
    [SerializeField] private TMP_FontAsset _labelFont;

    [Header("Cores do lock")]
    [Tooltip("Cor com alvo bloqueado mas ainda por apontar.")]
    [SerializeField] private Color _idleColor = new Color(1f, 0.85f, 0.2f, 1f);

    [Tooltip("Cor quando a mira está em cima do ponto de lead.")]
    [SerializeField] private Color _aimedColor = new Color(0.2f, 1f, 0.3f, 1f);

    [Tooltip("Cor quando o alvo está fora de alcance ou sem solução de tiro.")]
    [SerializeField] private Color _unreachableColor = new Color(1f, 0.25f, 0.25f, 0.8f);

    public Sprite CrosshairSprite => _crosshairSprite;
    public Vector2 CrosshairSize => _crosshairSize;
    public Color CrosshairColor => _crosshairColor;
    public Sprite TargetSprite => _targetSprite;
    public float TargetSize => _targetSize;
    public Sprite LeadSprite => _leadSprite;
    public float LeadSize => _leadSize;
    public Sprite PredictSprite => _predictSprite;
    public float PredictSize => _predictSize;
    public float LineThickness => _lineThickness;
    public float LineAlpha => _lineAlpha;
    public float LabelFontSize => _labelFontSize;
    public TMP_FontAsset LabelFont => _labelFont;
    public Color IdleColor => _idleColor;
    public Color AimedColor => _aimedColor;
    public Color UnreachableColor => _unreachableColor;

    /// <summary>
    /// Estilo com os valores por defeito, usado quando nenhum asset foi atribuído.
    /// </summary>
    public static AimStyle CreateDefault()
    {
        AimStyle style = CreateInstance<AimStyle>();
        style.hideFlags = HideFlags.DontSave;
        return style;
    }
}
