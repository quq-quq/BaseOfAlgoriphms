using UnityEngine;

public class KartEngine : MonoBehaviour
{
    [SerializeField] private AnimationCurve _torqueCurve = new AnimationCurve(
        new Keyframe(1200f, 13f), new Keyframe(3200f, 23f), new Keyframe(5100f, 29f),
        new Keyframe(6700f, 24f), new Keyframe(7900f, 12f));
    [SerializeField, Min(.001f)] private float _flywheelInertia = .035f;
    [SerializeField, Min(.1f)] private float _gearRatio = 9.2f;
    [SerializeField, Min(100f)] private float _idleRpm = 1200f;
    [SerializeField, Min(1000f)] private float _maxRpm = 7900f;

    private const float RpmToRadians = 2f * Mathf.PI / 60f;
    private float _omega;
    private float _throttle;

    public float Rpm => _omega / RpmToRadians;
    public float Torque { get; private set; }
    public float GearRatio => _gearRatio;

    private void Awake()
    {
        ResetEngine();
    }

    public float Step(float throttle, float wheelAngularSpeed, float loadTorque, float delta)
    {
        _throttle = Mathf.MoveTowards(_throttle, throttle, 3.2f * delta);
        float maxOmega = Mathf.Max(_idleRpm, _maxRpm) * RpmToRadians;
        float wheelOmega = Mathf.Abs(wheelAngularSpeed) * _gearRatio;
        float coupledOmega = Mathf.Clamp(wheelOmega, _idleRpm * RpmToRadians, maxOmega);
        _omega = Mathf.Max(_omega, coupledOmega);

        float limiter = 1f - Mathf.InverseLerp(_maxRpm * .94f, _maxRpm, Rpm);
        Torque = Mathf.Max(0f, _torqueCurve.Evaluate(Rpm)) * limiter * _throttle;
        float friction = .65f + .0034f * _omega;
        float clutch = Mathf.Lerp(.64f, .92f, Mathf.InverseLerp(0f, 350f, wheelOmega));
        float acceleration = (Torque - friction - loadTorque * clutch) / _flywheelInertia;
        _omega = Mathf.Clamp(_omega + acceleration * delta, coupledOmega, maxOmega);
        return Torque * _gearRatio;
    }

    public void ResetEngine()
    {
        _omega = _idleRpm * RpmToRadians;
        _throttle = 0f;
        Torque = 0f;
    }
}
