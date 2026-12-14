using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TrajectoryRenderer : MonoBehaviour
{
    [SerializeField, Min(2)] private int _steps = 240;

    private LineRenderer _line;

    public Vector3 EndPoint { get; private set; }

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
    }

    public void Draw(Vector3 position, Vector3 velocity, float mass, float radius, float airDensity,
        float dragCoefficient)
    {
        float step = Time.fixedDeltaTime;
        float dragPerMass = QuadraticDrag.DragPerMass(mass, radius, airDensity, dragCoefficient);
        _line.positionCount = _steps + 1;
        _line.SetPosition(0, position);

        int count = 1;
        for (int i = 0; i < _steps; i++)
        {
            velocity = QuadraticDrag.AdvanceVelocity(velocity, dragPerMass, step);
            Vector3 movement = velocity * step;
            if (Physics.SphereCast(position, radius, movement.normalized, out RaycastHit hit,
                movement.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                position += movement.normalized * hit.distance;
                _line.SetPosition(count++, position);
                break;
            }

            position += movement;
            _line.SetPosition(count++, position);
        }

        _line.positionCount = count;
        EndPoint = position;
    }
}
