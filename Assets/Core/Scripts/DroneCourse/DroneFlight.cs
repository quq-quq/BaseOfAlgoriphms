using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(DroneLift), typeof(DroneManualAttitude))]
[RequireComponent(typeof(DroneAutoLevel))]
public class DroneFlight : MonoBehaviour
{
    [SerializeField] private Transform[] _motors;
    [SerializeField] private Transform[] _gates;
    [SerializeField] private Vector2 _gateOpening = new Vector2(4.4f, 3.6f);
    [SerializeField] private Material _gateWaiting;
    [SerializeField] private Material _gateNext;
    [SerializeField] private Material _gatePassed;

    private Rigidbody _rigidbody;
    private DroneLift _lift;
    private DroneManualAttitude _manualAttitude;
    private DroneAutoLevel _autoLevel;
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private Vector3 _lastPosition;
    private float _altitude;
    private float _climb;
    private int _nextGate;
    private bool _gateTouched;
    private bool _crossedOpening;
    private float _courseStartedAt;
    private float _courseElapsed;
    private bool _mixMotors = true;
    private readonly float[] _motorForces = new float[4];

    private void Start()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _lift = GetComponent<DroneLift>();
        _manualAttitude = GetComponent<DroneManualAttitude>();
        _autoLevel = GetComponent<DroneAutoLevel>();
        _startPosition = _rigidbody.position;
        _startRotation = _rigidbody.rotation;
        ResetFlight();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        _manualAttitude.ReadInput(keyboard);
        _climb = DroneLift.ReadClimb(keyboard);
        if (keyboard.mKey.wasPressedThisFrame) _mixMotors = !_mixMotors;
        if (keyboard.rKey.wasPressedThisFrame) ResetFlight();
    }

    private void FixedUpdate()
    {
        Quaternion rotation = _rigidbody.rotation;
        Vector3 up = rotation * Vector3.up;
        float thrust = _lift.HoldAltitude(_climb, up, ref _altitude);
        Vector3 desiredUp = _manualAttitude.GetDesiredUp(rotation);
        Vector3 torque = _autoLevel.GetTorque(rotation, _rigidbody.angularVelocity, desiredUp, _manualAttitude.YawRate);

        if (_mixMotors)
        {
            ApplyMotorForces(thrust, torque, rotation, up);
        }
        else
        {
            _rigidbody.AddRelativeForce(Vector3.up * thrust);
            _rigidbody.AddRelativeTorque(torque);
        }

        CheckGate();
    }

    private void ApplyMotorForces(float thrust, Vector3 torque, Quaternion bodyRotation, Vector3 up)
    {
        const float yawCoefficient = .12f;

        for (int i = 0; i < _motors.Length; i++)
        {
            Transform motor = _motors[i];
            Vector3 offset = motor.localPosition - _rigidbody.centerOfMass;
            float rotation = Mathf.Sign(offset.x * offset.z);
            float pitch = -torque.x / (4f * offset.z);
            float roll = torque.z / (4f * offset.x);
            float yaw = rotation * torque.y / (4f * yawCoefficient);
            float force = Mathf.Clamp(thrust * .25f + pitch + roll + yaw, 0f, _rigidbody.mass * 8f);

            _motorForces[i] = force;
            _rigidbody.AddForceAtPosition(up * force, _rigidbody.position + bodyRotation * motor.localPosition);
            _rigidbody.AddRelativeTorque(Vector3.up * (rotation * force * yawCoefficient));
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        MarkGateContact(collision.collider);
    }

    private void OnCollisionStay(Collision collision)
    {
        MarkGateContact(collision.collider);
    }

    private void MarkGateContact(Collider collider)
    {
        if (_nextGate < _gates.Length && collider.transform.IsChildOf(_gates[_nextGate]))
        {
            _gateTouched = true;
        }
    }

    private void CheckGate()
    {
        Vector3 position = _rigidbody.position;
        if (_nextGate < _gates.Length)
        {
            Transform gate = _gates[_nextGate];
            Vector3 from = gate.InverseTransformPoint(_lastPosition);
            Vector3 to = gate.InverseTransformPoint(position);
            const float clearDepth = 1.25f;

            if (to.z < -clearDepth)
            {
                _crossedOpening = false;
                _gateTouched = false;
            }
            else if (from.z < 0f && to.z >= 0f)
            {
                Vector3 crossing = Vector3.Lerp(from, to, -from.z / (to.z - from.z));
                _crossedOpening = Mathf.Abs(crossing.x) < _gateOpening.x * .5f
                    && Mathf.Abs(crossing.y) < _gateOpening.y * .5f;
            }

            // Credit the crossing only after the rear of the drone is clear of the frame.
            if (to.z >= clearDepth && _crossedOpening && !_gateTouched)
            {
                if (_nextGate == 0) _courseStartedAt = Time.fixedTime;
                PaintGate(_nextGate, _gatePassed);
                _nextGate++;
                _crossedOpening = false;
                if (_nextGate < _gates.Length) PaintGate(_nextGate, _gateNext);
            }

            if (_nextGate > 0) _courseElapsed = Time.fixedTime - _courseStartedAt;
        }

        _lastPosition = position;
    }

    private void PaintGate(int index, Material material)
    {
        foreach (Renderer frame in _gates[index].GetComponentsInChildren<Renderer>())
        {
            frame.sharedMaterial = material;
        }
    }

    private void ResetFlight()
    {
        _rigidbody.position = _startPosition;
        _rigidbody.rotation = _startRotation;
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _altitude = _startPosition.y;
        _lastPosition = _startPosition;
        _nextGate = 0;
        _gateTouched = false;
        _crossedOpening = false;
        _courseStartedAt = 0f;
        _courseElapsed = 0f;

        for (int i = 0; i < _gates.Length; i++) PaintGate(i, i == 0 ? _gateNext : _gateWaiting);
    }

    private void OnGUI()
    {
        string mode = _mixMotors ? "Четыре мотора" : "Общая тяга";
        string progress = _nextGate == _gates.Length ? "Маршрут пройден" : $"Следующая рамка  {_nextGate + 1}";
        if (_gateTouched) progress = "Касание. Вернитесь перед рамкой.";
        string data = $"{mode}    Рамки  {_nextGate}/{_gates.Length}    {_courseElapsed:F1} с\n{progress}\n"
            + $"Высота  {transform.position.y:F1} м    Скорость  {_rigidbody.linearVelocity.magnitude:F1} м/с";

        if (_mixMotors)
        {
            data += $"\nТяга  {_motorForces[0]:F1} / {_motorForces[1]:F1} / {_motorForces[2]:F1} / {_motorForces[3]:F1} Н";
        }

        SimulationHud.Draw("Дрон · коридор", data,
            "WASD  наклон   Q/E  разворот   Пробел/Ctrl  высота\nM  переключить тягу   R  сброс");
    }
}
