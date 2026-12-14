using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CannonController : MonoBehaviour
{
    [SerializeField] private Transform _origin;
    [SerializeField] private QuadraticDrag _shotTemplate;
    [SerializeField] private TrajectoryRenderer _trajectory;
    [SerializeField] private LineRenderer _flightPath;
    [SerializeField] private TargetSpawner _spawner;
    [SerializeField, Min(.1f)] private float _launchSpeed = 25f;
    [SerializeField] private Vector2 _massRange = new Vector2(.65f, 1.15f);
    [SerializeField] private Vector2 _radiusRange = new Vector2(.08f, .135f);
    [SerializeField, Min(0f)] private float _airDensity = 1.225f;
    [SerializeField, Min(0f)] private float _dragCoefficient = .47f;

    private readonly List<QuadraticDrag> _shots = new List<QuadraticDrag>();
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private Vector3 _expectedLanding;
    private Vector3 _previewOrigin;
    private Quaternion _previewRotation;
    private QuadraticDrag _lastShot;
    private float _nextMass;
    private float _nextRadius;
    private float _yaw;
    private int _attempts;
    private int _hits;
    private string _status = "Полигон готов.";

    private void Start()
    {
        _startPosition = transform.position;
        _startRotation = transform.rotation;
        PrepareShot();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.rKey.wasPressedThisFrame) ResetRange();

        Vector2 movement = new Vector2(
            Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed),
            Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed));
        float turn = Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);

        if (movement != Vector2.zero || turn != 0f)
        {
            Move(Vector2.ClampMagnitude(movement, 1f), turn, Time.deltaTime);
        }

        if (keyboard.spaceKey.wasPressedThisFrame) Launch();
    }

    private void LateUpdate()
    {
        RefreshPrediction();
    }

    private void RefreshPrediction()
    {
        if (_origin.position != _previewOrigin || _origin.rotation != _previewRotation) DrawPrediction();
    }

    private float Axis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }

    private void Move(Vector2 movement, float turn, float delta)
    {
        Vector3 position = transform.position + new Vector3(movement.x, 0f, movement.y) * (4.5f * delta);
        position.x = Mathf.Clamp(position.x, _startPosition.x - 12f, _startPosition.x + 12f);
        position.z = Mathf.Clamp(position.z, _startPosition.z - 5f, _startPosition.z + 8f);
        transform.position = position;
        _yaw = Mathf.Clamp(_yaw + turn * 48f * delta, -65f, 65f);
        transform.rotation = _startRotation * Quaternion.Euler(0f, _yaw, 0f);
    }

    private void DrawPrediction()
    {
        _previewOrigin = _origin.position;
        _previewRotation = _origin.rotation;
        _trajectory.Draw(_previewOrigin, _origin.forward * _launchSpeed,
            _nextMass, _nextRadius, _airDensity, _dragCoefficient);
    }

    private void PrepareShot()
    {
        _nextMass = Random.Range(_massRange.x, _massRange.y);
        _nextRadius = Random.Range(_radiusRange.x, _radiusRange.y);
        DrawPrediction();
    }

    private void Launch()
    {
        RefreshPrediction();
        QuadraticDrag shot = Instantiate(_shotTemplate, _origin.position, Quaternion.identity);
        shot.gameObject.SetActive(true);
        shot.SetPhysicalParams(_nextMass, _nextRadius, _airDensity, _dragCoefficient,
            _origin.forward * _launchSpeed, this);

        _shots.RemoveAll(item => item == null);
        foreach (QuadraticDrag other in _shots)
        {
            Physics.IgnoreCollision(shot.GetComponent<Collider>(), other.GetComponent<Collider>());
        }

        _shots.Add(shot);
        _lastShot = shot;
        _attempts++;
        _expectedLanding = _trajectory.EndPoint;
        _flightPath.positionCount = 0;
        RecordPosition(shot, _origin.position);
        _status = "Шар в полёте.";
        PrepareShot();
    }

    public void RecordPosition(QuadraticDrag shot, Vector3 position)
    {
        if (shot != _lastShot) return;

        int index = _flightPath.positionCount;
        _flightPath.positionCount = index + 1;
        _flightPath.SetPosition(index, position);
    }

    public void ResolveShot(QuadraticDrag shot, Collision collision, Vector3 position)
    {
        bool hit = _spawner.TryHit(collision.rigidbody);
        if (hit) _hits++;
        if (shot != _lastShot) return;

        RecordPosition(shot, position);
        _status = hit ? "Попадание в мишень." : $"Приземление · расхождение {Vector3.Distance(position, _expectedLanding):F2} м";
    }

    private void ResetRange()
    {
        foreach (QuadraticDrag shot in _shots)
        {
            if (shot != null) Destroy(shot.gameObject);
        }

        _shots.Clear();
        _lastShot = null;
        _attempts = 0;
        _hits = 0;
        _yaw = 0f;
        transform.SetPositionAndRotation(_startPosition, _startRotation);
        _flightPath.positionCount = 0;
        _spawner.ResetTargets();
        _status = "Полигон готов.";
        PrepareShot();
    }

    private void OnGUI()
    {
        string data = $"Попадания  {_hits}    Выстрелы  {_attempts}\n{_status}\n"
            + $"Следующий шар  {_nextMass:F2} кг / {_nextRadius:F3} м";
        SimulationHud.Draw("Баллистика · летающие мишени", data,
            "Голубая линия — прогноз, оранжевая — полёт.\nWASD  движение   Q/E  поворот\nПробел  пуск   R  сброс");
    }
}
