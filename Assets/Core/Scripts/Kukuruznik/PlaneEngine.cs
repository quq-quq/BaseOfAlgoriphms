using UnityEngine;

public class PlaneEngine : MonoBehaviour
{
    [SerializeField] private Transform _propeller;
    [SerializeField, Range(2000f, 5000f)] private float _maxThrust = 3650f;
    [SerializeField, Min(1f)] private float _zeroThrustSpeed = 105f;

    public float Throttle { get; private set; }
    public float Thrust { get; private set; }

    public void ApplyThrust(Rigidbody body, float targetThrottle)
    {
        Throttle = Mathf.MoveTowards(Throttle, targetThrottle, 1.7f * Time.fixedDeltaTime);
        float speed = Mathf.Max(0f, Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward));
        Thrust = Throttle * _maxThrust * Mathf.Clamp01(1f - speed / _zeroThrustSpeed);
        body.AddRelativeForce(Vector3.forward * Thrust);
    }

    public void ResetThrottle()
    {
        Throttle = 0f;
        Thrust = 0f;
    }

    private void Update()
    {
        _propeller.Rotate(Vector3.forward, Mathf.Lerp(60f, 3100f, Throttle) * Time.deltaTime, Space.Self);
    }
}
