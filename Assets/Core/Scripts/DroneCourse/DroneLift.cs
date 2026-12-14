using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class DroneLift : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _climbAcceleration = 7f;
    [SerializeField] private bool _driveBody = true;

    private Rigidbody _rigidbody;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (!_driveBody) return;

        float climb = ReadClimb(Keyboard.current);
        float acceleration = Mathf.Max(0f, -Physics.gravity.y + climb * _climbAcceleration);
        _rigidbody.AddRelativeForce(Vector3.up * acceleration, ForceMode.Acceleration);
    }

    public float HoldAltitude(float climb, Vector3 bodyUp, ref float altitude)
    {
        altitude = Mathf.Clamp(altitude + climb * _climbAcceleration * .4f * Time.fixedDeltaTime, 1.15f, 24f);
        float acceleration = -Physics.gravity.y + 7f * (altitude - _rigidbody.position.y)
            - 5f * _rigidbody.linearVelocity.y;
        float verticalFraction = Mathf.Max(.4f, Vector3.Dot(bodyUp, Vector3.up));
        return _rigidbody.mass * Mathf.Clamp(acceleration / verticalFraction, 0f, 26f);
    }

    public static float ReadClimb(Keyboard keyboard)
    {
        if (keyboard == null) return 0f;

        float climb = 0f;
        if (keyboard.spaceKey.isPressed) climb += 1f;
        if (keyboard.leftCtrlKey.isPressed) climb -= 1f;
        return climb;
    }
}
