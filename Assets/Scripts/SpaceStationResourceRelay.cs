using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpaceStationResourceRelay : MonoBehaviour
{
    [Header("Ligações")]
    [Tooltip("Planeta de destino. Vazio = o ResourcePlanet deste próprio objeto; se não houver, o mais próximo que não esteja cheio.")]
    [SerializeField] private ResourcePlanet _planet;

    [Tooltip("Ponto do satélite para onde os recursos voam primeiro. Vazio = o centro deste objeto.")]
    [SerializeField] private Transform _collectPoint;

    [Header("Recolha")]
    [Tooltip("Eixo local que atravessa o aro.")]
    [SerializeField] private RingAxis _axis = RingAxis.Forward;

    [Tooltip("Raio do buraco do aro. O jogador só conta se atravessar o plano do aro a esta distância do centro ou menos.")]
    [SerializeField, Min(0.1f)] private float _holeRadius = 60f;

    [Tooltip("Segundos até a estação voltar a recolher.")]
    [SerializeField, Min(0f)] private float _cooldown = 2f;

    [Tooltip("Máximo de recursos enviados por passagem.")]
    [SerializeField, Min(0)] private int _maxPerPass;

    [Tooltip("Sem nenhum planeta na cena a estação consome os recursos ela própria e conta-os como entregues.")]
    [SerializeField] private bool _consumeIfNoPlanet = true;

    [Header("Voo")]
    [Tooltip("Velocidade do voo da cadeia do jogador até ao satélite.")]
    [SerializeField, Min(1f)] private float _toSatelliteSpeed = 90f;

    [Tooltip("Velocidade do voo do satélite até ao planeta.")]
    [SerializeField, Min(1f)] private float _toPlanetSpeed = 60f;

    [Tooltip("Aceleração do voo até ao planeta.")]
    [SerializeField, Min(1f)] private float _toPlanetAcceleration = 120f;

    [Tooltip("Segundos entre cada recurso largado.")]
    [SerializeField, Min(0f)] private float _launchInterval = 0.08f;

    [Header("Feedback")]
    [Tooltip("Som quando o satélite recolhe os recursos.")]
    [SerializeField] private AudioClip _collectClip;

    private Transform CollectPoint => _collectPoint != null ? _collectPoint : transform;

    /// <summary>
    /// Planeta que recebeu e quantos recursos foram enviados nesta passagem.<
    /// /summary>
    public event Action<ResourcePlanet, int> OnResourcesSent;

    /// <summary>
    /// Eixo local do aro.
    /// </summary>
    public enum RingAxis { Right, Up, Forward }

    private ResourceCollector _player;
    private Vector3 _lastPosition;
    private bool _hasLast;
    private float _nextTime;

    private Vector3 AxisDirection
    {
        get
        {
            switch (_axis)
            {
                case RingAxis.Right: return CollectPoint.right;
                case RingAxis.Up: return CollectPoint.up;
                default: return CollectPoint.forward;
            }
        }
    }

    private void Update()
    {
        if (_player == null)
        {
            _player = FindFirstObjectByType<ResourceCollector>();
            _hasLast = false;

            if (_player == null)
                return;
        }

        Vector3 current = _player.transform.position;

        if (_hasLast && Time.time >= _nextTime && CrossedHole(_lastPosition, current))
        {
            _nextTime = Time.time + _cooldown;
            HandlePassed(_player.gameObject);
        }

        _lastPosition = current;
        _hasLast = true;
    }

    private bool CrossedHole(Vector3 from, Vector3 to)
    {
        Vector3 center = CollectPoint.position;
        Vector3 axis = AxisDirection;

        float d0 = Vector3.Dot(from - center, axis);
        float d1 = Vector3.Dot(to - center, axis);

        if (d0 * d1 > 0f || Mathf.Approximately(d0, d1))
            return false;

        float t = d0 / (d0 - d1);
        Vector3 hit = Vector3.Lerp(from, to, t);

        return (hit - center).sqrMagnitude <= _holeRadius * _holeRadius;
    }

    private void HandlePassed(GameObject player)
    {
        ResourceCollector collector = Find<ResourceCollector>(player);

        if (collector == null || collector.Count <= 0)
            return;

        ResourceDelivery delivery = Find<ResourceDelivery>(player);
        ResourcePlanet planet = ResolvePlanet();

        if (planet == null)
        {
            if (_consumeIfNoPlanet)
                ConsumeAtStation(collector, delivery);

            return;
        }

        if (planet.Remaining <= 0)
        {
            if (delivery != null)
                delivery.NotifyRejected(planet);

            return;
        }

        int wanted = _maxPerPass > 0 ? Mathf.Min(_maxPerPass, collector.Count) : collector.Count;
        int reserved = planet.Reserve(wanted);

        List<ResourcePickup> batch = new List<ResourcePickup>();
        collector.DetachCarried(reserved, batch);

        for (int i = batch.Count; i < reserved; i++)
            planet.CancelReservation();

        if (batch.Count == 0)
            return;

        for (int i = 0; i < batch.Count; i++)
            StartCoroutine(Relay(batch[i], planet, i * _launchInterval));

        if (_collectClip != null)
            AudioSource.PlayClipAtPoint(_collectClip, CollectPoint.position);

        if (delivery != null)
            delivery.NotifyDelivered(planet, batch.Count);

        OnResourcesSent?.Invoke(planet, batch.Count);
    }

    private void ConsumeAtStation(ResourceCollector collector, ResourceDelivery delivery)
    {
        int wanted = _maxPerPass > 0 ? Mathf.Min(_maxPerPass, collector.Count) : collector.Count;

        List<ResourcePickup> batch = new List<ResourcePickup>();
        collector.DetachCarried(wanted, batch);

        if (batch.Count == 0)
            return;

        for (int i = 0; i < batch.Count; i++)
            StartCoroutine(FlyAndConsume(batch[i], i * _launchInterval));

        if (_collectClip != null)
            AudioSource.PlayClipAtPoint(_collectClip, CollectPoint.position);

        if (delivery != null)
            delivery.NotifyDelivered(null, batch.Count);

        OnResourcesSent?.Invoke(null, batch.Count);
    }

    private IEnumerator FlyAndConsume(ResourcePickup pickup, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        while (pickup != null && pickup.isActiveAndEnabled)
        {
            Vector3 target = CollectPoint.position;
            Vector3 position = pickup.transform.position;

            if ((target - position).sqrMagnitude < 1f)
                break;

            pickup.transform.position = Vector3.MoveTowards(position, target, _toSatelliteSpeed * Time.deltaTime);
            yield return null;
        }

        if (pickup != null)
            pickup.Consume();
    }

    private IEnumerator Relay(ResourcePickup pickup, ResourcePlanet planet, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        while (pickup != null && pickup.isActiveAndEnabled)
        {
            Vector3 target = CollectPoint.position;
            Vector3 position = pickup.transform.position;

            if ((target - position).sqrMagnitude < 1f)
                break;

            pickup.transform.position = Vector3.MoveTowards(position, target, _toSatelliteSpeed * Time.deltaTime);
            yield return null;
        }

        if (pickup == null || !pickup.isActiveAndEnabled || planet == null)
        {
            if (planet != null)
                planet.CancelReservation();

            yield break;
        }

        pickup.Velocity = Vector3.zero;
        pickup.DeliverTo(planet, _toPlanetSpeed, _toPlanetAcceleration, 0f);
    }

    private ResourcePlanet ResolvePlanet()
    {
        if (_planet != null)
            return _planet;

        ResourcePlanet own = GetComponent<ResourcePlanet>();

        if (own != null)
            return own;

        ResourcePlanet best = null;
        float bestSqr = float.MaxValue;

        foreach (ResourcePlanet candidate in ResourcePlanet.All)
        {
            if (candidate == null || candidate.IsFull)
                continue;

            float sqr = (candidate.transform.position - transform.position).sqrMagnitude;

            if (sqr < bestSqr)
            {
                best = candidate;
                bestSqr = sqr;
            }
        }

        return best;
    }

    private static T Find<T>(GameObject player) where T : Component
    {
        T found = player.GetComponentInParent<T>();

        if (found == null)
            found = player.transform.root.GetComponentInChildren<T>(true);

        return found;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 axis = AxisDirection;
        Vector3 side = Vector3.Cross(axis, Vector3.up);

        if (side.sqrMagnitude < 0.001f)
            side = Vector3.Cross(axis, Vector3.right);

        side.Normalize();
        Vector3 up = Vector3.Cross(axis, side);
        Vector3 prev = CollectPoint.position + side * _holeRadius;

        for (int i = 1; i <= 48; i++)
        {
            float a = i * Mathf.PI * 2f / 48f;
            Vector3 next = CollectPoint.position + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * _holeRadius;
            Gizmos.DrawLine(prev, next);
            prev = next;
        }

        if (_planet == null)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawLine(CollectPoint.position, _planet.transform.position);
    }
}
