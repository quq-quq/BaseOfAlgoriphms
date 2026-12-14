using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(KartEngine))]
public class Kart : MonoBehaviour
{
    [SerializeField] private InputActionAsset _controls;
    [SerializeField] private Transform[] _wheelMounts;
    [SerializeField] private Transform[] _wheelVisuals;
    [SerializeField, Min(.01f)] private float _wheelRadius = .27f;
    [SerializeField, Min(.05f)] private float _contactDistance = .20f;
    [SerializeField, Range(.15f, .85f)] private float _frontWeightShare = .44f;
    [SerializeField, Range(5f, 45f)] private float _maxSteerAngle = 31f;
    [SerializeField, Min(0f)] private float _grip = 1.15f;
    [SerializeField, Min(0f)] private float _frontStiffness = 128f;
    [SerializeField, Min(0f)] private float _rearStiffness = 158f;

    private Rigidbody _rigidbody;
    private KartEngine _engine;
    private InputActionMap _kartMap;
    private InputAction _moveInput;
    private InputAction _handbrakeInput;
    private InputAction _resetInput;
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private float _throttle;
    private float _brake;
    private float _steer;
    private float _steerAngle;
    private float _driveLoad;
    private float _rearLongitudinalForce;
    private float _frontLateralForce;
    private bool _handbrake;
    private readonly float[] _wheelTurns = new float[4];
    private readonly float[] _lateralSpeed = new float[4];

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _engine = GetComponent<KartEngine>();
        _startPosition = _rigidbody.position;
        _startRotation = _rigidbody.rotation;

        Vector3 center = _rigidbody.centerOfMass;
        center.y = -.21f;
        center.z = Mathf.Lerp(_wheelMounts[2].localPosition.z, _wheelMounts[0].localPosition.z, _frontWeightShare);
        _rigidbody.centerOfMass = center;

        _kartMap = _controls.FindActionMap("Kart", true);
        _moveInput = _kartMap.FindAction("Move", true);
        _handbrakeInput = _kartMap.FindAction("Handbrake", true);
        _resetInput = _kartMap.FindAction("Reset", true);
    }

    private void OnEnable()
    {
        _kartMap.Enable();
    }

    private void OnDisable()
    {
        _kartMap.Disable();
    }

    private void Update()
    {
        Vector2 movement = _moveInput.ReadValue<Vector2>();
        _throttle = Mathf.Max(0f, movement.y);
        _brake = Mathf.Max(0f, -movement.y);
        _steer = movement.x;
        _handbrake = _handbrakeInput.IsPressed();

        if (_resetInput.WasPressedThisFrame()) ResetKart();
    }

    private void FixedUpdate()
    {
        Vector3 velocity = _rigidbody.linearVelocity;
        Quaternion rotation = _rigidbody.rotation;
        Vector3 forward = rotation * Vector3.forward;
        float speed = Mathf.Abs(Vector3.Dot(velocity, forward));
        float maxSteer = Mathf.Lerp(_maxSteerAngle, _maxSteerAngle * .39f, Mathf.InverseLerp(3f, 25f, speed));
        _steerAngle = Mathf.MoveTowards(_steerAngle, _steer * maxSteer, 150f * Time.fixedDeltaTime);
        Vector3 rearAxle = _rigidbody.position + rotation * ((_wheelMounts[2].localPosition + _wheelMounts[3].localPosition) * .5f);
        float rearAxleSpeed = Mathf.Abs(Vector3.Dot(_rigidbody.GetPointVelocity(rearAxle), forward));
        float driveTorque = _engine.Step(_throttle, rearAxleSpeed / _wheelRadius, _driveLoad, Time.fixedDeltaTime);
        float wheelDriveForce = driveTorque * .5f / _wheelRadius;
        _driveLoad = 0f;
        _rearLongitudinalForce = 0f;
        _frontLateralForce = 0f;

        float weight = _rigidbody.mass * Physics.gravity.magnitude;
        float frontLoad = weight * _frontWeightShare * .5f;
        float rearLoad = weight * (1f - _frontWeightShare) * .5f;
        for (int i = 0; i < _wheelMounts.Length; i++)
        {
            bool rear = i >= 2;
            ApplyWheelForces(i, rear, rear ? rearLoad : frontLoad, rear ? wheelDriveForce : 0f, rotation);
        }

        _rigidbody.AddForce(-velocity * (3.4f + .32f * velocity.magnitude));
    }

    private void ApplyWheelForces(int index, bool rear, float staticLoad, float driveForce, Quaternion rotation)
    {
        Transform mount = _wheelMounts[index];
        Transform visual = _wheelVisuals[index];
        float steerAngle = rear ? 0f : _steerAngle;
        Quaternion steering = Quaternion.Euler(0f, steerAngle, 0f);
        Vector3 up = rotation * Vector3.up;
        Vector3 mountPosition = _rigidbody.position + rotation * mount.localPosition;
        Vector3 forward = rotation * (steering * Vector3.forward);
        float contactDistance = 0f;
        _lateralSpeed[index] = 0f;

        if (Physics.Raycast(mountPosition, -up, out RaycastHit hit, _contactDistance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            contactDistance = hit.distance;
            Vector3 velocity = _rigidbody.GetPointVelocity(hit.point);

            forward = Vector3.ProjectOnPlane(forward, hit.normal).normalized;
            Vector3 right = Vector3.Cross(hit.normal, forward);
            float longitudinalSpeed = Vector3.Dot(velocity, forward);
            float lateralSpeed = Vector3.Dot(velocity, right);
            _lateralSpeed[index] = lateralSpeed;
            bool locked = rear && _handbrake;

            float stiffness = rear ? _rearStiffness : _frontStiffness;
            float lateralForce = locked ? 0f : -stiffness * lateralSpeed;
            float thrust = locked ? 0f : driveForce;
            float longitudinalForce = thrust - longitudinalSpeed * (2f + _brake * 210f + (locked ? 285f : 0f));
            Vector2 demand = new Vector2(lateralForce, longitudinalForce);
            Vector2 force = Vector2.ClampMagnitude(demand, staticLoad * _grip);
            _rigidbody.AddForceAtPosition(force.x * right + force.y * forward, hit.point);

            if (rear)
            {
                _rearLongitudinalForce += force.y;
                float transmitted = demand.sqrMagnitude > .001f ? force.magnitude / demand.magnitude : 0f;
                _driveLoad += transmitted * thrust * _wheelRadius / _engine.GearRatio;
            }
            else
            {
                _frontLateralForce += force.x;
            }

            if (!locked) _wheelTurns[index] = Mathf.Repeat(_wheelTurns[index]
                + longitudinalSpeed / _wheelRadius * Mathf.Rad2Deg * Time.fixedDeltaTime, 360f);
        }

        visual.localPosition = mount.localPosition + Vector3.up * (_wheelRadius - contactDistance);
        visual.localRotation = steering * Quaternion.Euler(_wheelTurns[index], 0f, 0f);
    }

    private void ResetKart()
    {
        _rigidbody.position = _startPosition;
        _rigidbody.rotation = _startRotation;
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _steerAngle = 0f;
        _driveLoad = 0f;
        _engine.ResetEngine();
    }

    private void OnGUI()
    {
        float speed = _rigidbody.linearVelocity.magnitude;
        string brake = _handbrake ? "РУЧНИК" : _brake > 0f ? "Торможение" : "Ход";
        string data = $"{speed:F1} м/с  ·  {speed * 3.6f:F0} км/ч    {_engine.Rpm:F0} об/мин\n"
            + $"Момент  {_engine.Torque:F1} Н·м    {brake}\n"
            + $"Fx зад  {_rearLongitudinalForce:+0;-0;0} Н    Fy перед  {_frontLateralForce:+0;-0;0} Н\n"
            + $"V бок., м/с · перед  {_lateralSpeed[0]:F1} / {_lateralSpeed[1]:F1}\n"
            + $"зад  {_lateralSpeed[2]:F1} / {_lateralSpeed[3]:F1}    Руль  {_steerAngle:+0;-0;0}°";

        SimulationHud.Draw("Картинг · испытательная трасса", data,
            "W  газ   S  тормоз   A/D  руль   Пробел  ручник\nГеймпад  левый стик и нижняя кнопка   R  сброс");
    }
}
