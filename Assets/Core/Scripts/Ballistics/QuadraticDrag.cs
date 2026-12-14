using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class QuadraticDrag : MonoBehaviour
{
    private Rigidbody _rigidbody;
    private CannonController _cannon;
    private float _dragPerMass;
    private bool _resolved;

    public void SetPhysicalParams(float mass, float radius, float airDensity, float dragCoefficient,
        Vector3 velocity, CannonController cannon)
    {
        _rigidbody = GetComponent<Rigidbody>();
        _rigidbody.mass = mass;
        _rigidbody.useGravity = false;
        _rigidbody.linearDamping = 0f;
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rigidbody.linearVelocity = velocity;
        transform.localScale = Vector3.one * (2f * radius);
        _dragPerMass = DragPerMass(mass, radius, airDensity, dragCoefficient);
        _cannon = cannon;
        Destroy(gameObject, 7f);
    }

    public static float DragPerMass(float mass, float radius, float airDensity, float dragCoefficient)
    {
        return .5f * airDensity * dragCoefficient * Mathf.PI * radius * radius / mass;
    }

    public static Vector3 AdvanceVelocity(Vector3 velocity, float dragPerMass, float delta)
    {
        return velocity + (Physics.gravity - dragPerMass * velocity.magnitude * velocity) * delta;
    }

    private void FixedUpdate()
    {
        if (_cannon == null || _resolved) return;

        _cannon.RecordPosition(this, _rigidbody.position);
        _rigidbody.linearVelocity = AdvanceVelocity(_rigidbody.linearVelocity, _dragPerMass, Time.fixedDeltaTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_cannon == null || _resolved) return;

        _resolved = true;
        _cannon.ResolveShot(this, collision, _rigidbody.position);
        Destroy(gameObject);
    }
}
