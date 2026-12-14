using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(PlaneEngine))]
public class PlaneController : MonoBehaviour
{
    [SerializeField] private InputActionAsset _controls;
    [SerializeField] private AeroSurface _leftWing;
    [SerializeField] private AeroSurface _rightWing;
    [SerializeField] private AeroSurface _tail;
    [SerializeField] private AeroSurface _fin;
    [SerializeField] private Vector3 _centerOfMass = new Vector3(0f, -.1f, .09f);
    [SerializeField] private Vector3 _inertiaTensor = new Vector3(580f, 910f, 520f);
    [SerializeField, Min(.01f)] private float _airDensity = 1.225f;

    private Rigidbody _rigidbody;
    private PlaneEngine _engine;
    private InputActionMap _planeMap;
    private InputAction _pitchInput;
    private InputAction _rollInput;
    private InputAction _yawInput;
    private InputAction _throttleInput;
    private InputAction _brakeInput;
    private InputAction _resetInput;
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private float _pitch;
    private float _roll;
    private float _yaw;
    private float _throttle;
    private bool _brake;

    public bool Grounded { get; private set; }
    public bool Stalled => _leftWing.IsStalled || _rightWing.IsStalled;
    public float AngleOfAttack => (_leftWing.AngleOfAttack + _rightWing.AngleOfAttack) * .5f;
    public float Altitude => Mathf.Max(0f, transform.position.y - _startPosition.y);

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _engine = GetComponent<PlaneEngine>();
        _rigidbody.centerOfMass = _centerOfMass;
        _rigidbody.inertiaTensorRotation = Quaternion.identity;
        _rigidbody.inertiaTensor = _inertiaTensor;
        _startPosition = _rigidbody.position;
        _startRotation = _rigidbody.rotation;

        _planeMap = _controls.FindActionMap("Plane", true);
        _pitchInput = _planeMap.FindAction("Pitch", true);
        _rollInput = _planeMap.FindAction("Roll", true);
        _yawInput = _planeMap.FindAction("Yaw", true);
        _throttleInput = _planeMap.FindAction("Throttle", true);
        _brakeInput = _planeMap.FindAction("Brake", true);
        _resetInput = _planeMap.FindAction("Reset", true);
    }

    private void OnEnable()
    {
        _planeMap.Enable();
    }

    private void OnDisable()
    {
        _planeMap.Disable();
    }

    private void Update()
    {
        _pitch = _pitchInput.ReadValue<float>();
        _roll = _rollInput.ReadValue<float>();
        _yaw = _yawInput.ReadValue<float>();
        _brake = _brakeInput.IsPressed();
        _throttle = Mathf.Clamp01(_throttle + _throttleInput.ReadValue<float>() * .55f * Time.deltaTime);

        if (_resetInput.WasPressedThisFrame()) ResetFlight();
    }

    private void FixedUpdate()
    {
        Vector3 velocity = _rigidbody.linearVelocity;
        _engine.ApplyThrust(_rigidbody, _throttle);
        _rigidbody.AddForce(-velocity * velocity.magnitude * .62f);

        _leftWing.ApplyForce(_rigidbody, _airDensity, _roll * 7f);
        _rightWing.ApplyForce(_rigidbody, _airDensity, -_roll * 7f);
        _tail.ApplyForce(_rigidbody, _airDensity, -_pitch * 22f);
        _fin.ApplyForce(_rigidbody, _airDensity, _yaw * 10f);

        Grounded = Physics.Raycast(_rigidbody.position, Vector3.down, .91f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        if (Grounded)
        {
            Vector3 lateral = Vector3.Project(velocity, _rigidbody.rotation * Vector3.right);
            _rigidbody.AddForce(-lateral * 3f, ForceMode.Acceleration);
            if (_brake) _rigidbody.AddForce(-Vector3.ProjectOnPlane(velocity, Vector3.up) * 4f, ForceMode.Acceleration);
        }
    }

    private void ResetFlight()
    {
        _rigidbody.position = _startPosition;
        _rigidbody.rotation = _startRotation;
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _throttle = 0f;
        _engine.ResetThrottle();
    }
}
