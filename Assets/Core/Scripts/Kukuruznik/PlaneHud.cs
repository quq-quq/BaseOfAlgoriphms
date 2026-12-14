using UnityEngine;

[RequireComponent(typeof(PlaneController), typeof(PlaneEngine), typeof(Rigidbody))]
public class PlaneHud : MonoBehaviour
{
    private PlaneController _plane;
    private PlaneEngine _engine;
    private Rigidbody _rigidbody;
    private Vector3 _lastVelocity;
    private float _gForce = 1f;

    private void Awake()
    {
        _plane = GetComponent<PlaneController>();
        _engine = GetComponent<PlaneEngine>();
        _rigidbody = GetComponent<Rigidbody>();
        _lastVelocity = _rigidbody.linearVelocity;
    }

    private void FixedUpdate()
    {
        Vector3 velocity = _rigidbody.linearVelocity;
        Vector3 acceleration = (velocity - _lastVelocity) / Time.fixedDeltaTime;
        float load = Vector3.Dot(acceleration - Physics.gravity, transform.up) / Physics.gravity.magnitude;
        _gForce = Mathf.Lerp(_gForce, load, 1f - Mathf.Exp(-8f * Time.fixedDeltaTime));
        _lastVelocity = velocity;
    }

    private void OnGUI()
    {
        Vector3 attitude = transform.eulerAngles;
        Vector3 velocity = _rigidbody.linearVelocity;
        float speed = velocity.magnitude;
        string state = _plane.Grounded ? "На полосе" : _plane.Stalled ? "СВАЛИВАНИЕ" : "В полёте";
        string data = $"{state}    Газ  {_engine.Throttle:P0}    Тяга  {_engine.Thrust / 1000f:F2} кН\n"
            + $"Скорость  {speed:F1} м/с  ·  {speed * 3.6f:F0} км/ч\n"
            + $"Высота  {_plane.Altitude:F1} м    Вертикальная  {velocity.y:+0.0;-0.0;0.0} м/с\n"
            + $"Угол атаки  {_plane.AngleOfAttack:+0.0;-0.0;0.0}°    Перегрузка  {_gForce:F1} g\n"
            + $"Крен  {-Mathf.DeltaAngle(0f, attitude.z):F0}°   Тангаж  {-Mathf.DeltaAngle(0f, attitude.x):F0}°   Курс  {attitude.y:F0}°";

        SimulationHud.Draw("Кукурузник · полёт", data,
            "Shift/Ctrl  тяга   S/W  тангаж   A/D  крен\nQ/E  рыскание   Пробел  тормоз   R  сброс");
    }
}
