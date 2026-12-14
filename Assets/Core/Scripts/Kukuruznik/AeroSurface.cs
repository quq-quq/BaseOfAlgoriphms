using UnityEngine;

public class AeroSurface : MonoBehaviour
{
    [SerializeField, Min(.01f)] private float _area = 6f;
    [SerializeField, Min(0f)] private float _liftSlope = 5.2f;
    [SerializeField, Range(-12f, 12f)] private float _zeroLiftAngle;
    [SerializeField, Range(5f, 40f)] private float _stallAngle = 16f;
    [SerializeField, Min(0f)] private float _baseDrag = .021f;

    public float AngleOfAttack { get; private set; }
    public bool IsStalled { get; private set; }

    public void ApplyForce(Rigidbody body, float airDensity, float deflection)
    {
        Vector3 surfacePosition = body.position + body.rotation * transform.localPosition;
        Quaternion surfaceRotation = body.rotation * transform.localRotation;
        Vector3 surfaceRight = surfaceRotation * Vector3.right;
        Vector3 flow = body.GetPointVelocity(surfacePosition);
        Vector3 sectionFlow = Vector3.ProjectOnPlane(flow, surfaceRight);
        float speed = sectionFlow.magnitude;

        AngleOfAttack = 0f;
        IsStalled = false;
        if (speed < .1f) return;

        AngleOfAttack = Mathf.Atan2(-Vector3.Dot(sectionFlow, surfaceRotation * Vector3.up),
            Vector3.Dot(sectionFlow, surfaceRotation * Vector3.forward)) * Mathf.Rad2Deg + deflection;

        float angle = Mathf.Clamp(AngleOfAttack - _zeroLiftAngle, -90f, 90f);
        float absoluteAngle = Mathf.Abs(angle);
        IsStalled = absoluteAngle >= _stallAngle;
        float separation = Mathf.InverseLerp(_stallAngle, _stallAngle + 17f, absoluteAngle);
        float residualLift = .28f * (1f - Mathf.InverseLerp(_stallAngle, 90f, absoluteAngle));
        float liftCoefficient = Mathf.Clamp(angle, -_stallAngle, _stallAngle) * Mathf.Deg2Rad * _liftSlope
            * Mathf.Lerp(1f, residualLift, separation);
        float sin = Mathf.Sin(angle * Mathf.Deg2Rad);
        float dragCoefficient = _baseDrag + .065f * liftCoefficient * liftCoefficient
            + .86f * sin * sin + .26f * separation;

        float pressure = .5f * airDensity * speed * speed;
        Vector3 liftDirection = Vector3.Cross(sectionFlow, surfaceRight).normalized;
        Vector3 lift = liftDirection * (pressure * _area * liftCoefficient);
        Vector3 drag = -flow.normalized * (pressure * _area * dragCoefficient);
        body.AddForceAtPosition(lift + drag, surfacePosition);
    }
}
