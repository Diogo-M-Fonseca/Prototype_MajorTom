using UnityEngine;

public class TargetTracker
{
    private Transform _current;
    private Rigidbody _body;
    private Vector3 _lastPosition;
    private Vector3 _velocity;
    private readonly TargetAim _aim = new();

    public TargetInfo Sample(Transform target, float dt)
    {
        if (target == null)
        {
            _current = null;
            _body = null;
            _aim.Get(null);
            return default;
        }

        Vector3 position = target.position;

        if (target != _current)
        {
            _current = target;
            _velocity = Vector3.zero;
            _body = target.GetComponentInParent<Rigidbody>();
        }
        else if (_body != null)
        {
            _velocity = _body.linearVelocity;
        }
        else if (dt > 0)
        {
            _velocity = (position - _lastPosition) / dt;
        }

        _lastPosition = position;
        return new TargetInfo(true, position, _velocity, _aim.Get(target));
    }

}