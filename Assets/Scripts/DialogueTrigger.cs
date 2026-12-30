using System.Collections;
using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    [Tooltip("Conversa a mostrar.")]
    [SerializeField] private DialogueData _dialogue;

    [Tooltip("Quando aparece.")]
    [SerializeField] private DialogueMoment _when;

    [Tooltip("Caixa de diálogo da cena. Vazio = procura sozinho.")]
    [SerializeField] private DialogueUI _ui;

    [Header("Só para Enter Zone")]
    [Tooltip("Distância a este objeto a partir da qual dispara.")]
    [SerializeField, Min(1f)] private float _radius = 50f;

    [Header("Só para Objective Started / Completed")]
    [Tooltip("Objetivo a vigiar.")]
    [SerializeField] private Objective _objective;

    [Header("Só para Delivery")]
    [Tooltip("Entrega do player. Vazio = procura sozinho.")]
    [SerializeField] private ResourceDelivery _delivery;

    private Transform _player;
    private bool _done;

    /// <summary>
    /// Encontra o que falta e liga-se aos eventos
    /// .</summary>
    private void OnEnable()
    {
        if (_ui == null)
            _ui = FindFirstObjectByType<DialogueUI>();

        if (_ui == null || _dialogue == null)
        {
            Debug.LogError($"{name}: falta o DialogueUI ou o diálogo.", this);
            return;
        }

        if (_when == DialogueMoment.ObjectiveStarted || _when == DialogueMoment.ObjectiveCompleted)
        {
            if (_objective == null)
                Debug.LogError($"{name}: falta o objetivo.", this);
            else
                _objective.OnChanged += HandleObjectiveChanged;
        }

        if (_when == DialogueMoment.Delivery)
        {
            if (_delivery == null)
                _delivery = FindFirstObjectByType<ResourceDelivery>();

            if (_delivery == null)
                Debug.LogError($"{name}: falta o ResourceDelivery.", this);
            else
                _delivery.OnDelivered += HandleDelivered;
        }
    }

    /// <summary>
    /// Desliga-se dos eventos.
    /// </summary>
    private void OnDisable()
    {
        if (_objective != null)
            _objective.OnChanged -= HandleObjectiveChanged;

        if (_delivery != null)
            _delivery.OnDelivered -= HandleDelivered;
    }

    /// <summary>
    /// Trata o início do nível, um frame depois para o LevelManager já ter arrancado.
    /// </summary>
    private IEnumerator Start()
    {
        yield return null;

        if (_when == DialogueMoment.LevelStart)
            Fire();
    }

    /// <summary>
    /// Verifica a distância ao player.
    /// </summary>
    private void Update()
    {
        if (_done || _when != DialogueMoment.EnterZone)
            return;

        if (_player == null)
        {
            PlayerHealth health = FindFirstObjectByType<PlayerHealth>();

            if (health == null)
                return;

            _player = health.transform;
        }

        if ((_player.position - transform.position).sqrMagnitude <= _radius * _radius)
            Fire();
    }

    /// <summary>
    /// Reage ao objetivo.
    /// </summary>
    private void HandleObjectiveChanged()
    {
        bool started = _when == DialogueMoment.ObjectiveStarted && _objective.IsActive;
        bool completed = _when == DialogueMoment.ObjectiveCompleted && _objective.IsComplete;

        if (started || completed)
            Fire();
    }

    /// <summary>
    /// Reage a uma entrega.
    /// </summary>
    private void HandleDelivered(ResourcePlanet planet, int count)
    {
        Fire();
    }

    /// <summary>
    /// Mostra o diálogo, uma única vez.
    /// </summary>
    private void Fire()
    {
        if (_done || _ui == null || _dialogue == null)
            return;

        _done = true;
        _ui.Play(_dialogue);
    }

    /// <summary>
    /// Desenha a zona no editor.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (_when != DialogueMoment.EnterZone)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _radius);
    }
}