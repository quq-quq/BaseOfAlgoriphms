using System.Collections.Generic;
using UnityEngine;

public class TargetSpawner : MonoBehaviour
{
    [SerializeField] private Rigidbody _targetTemplate;
    [SerializeField] private Vector2 _distance = new Vector2(14f, 28f);
    [SerializeField] private Vector2 _height = new Vector2(3.2f, 6f);
    [SerializeField] private Vector2 _mass = new Vector2(.8f, 3f);
    [SerializeField] private Vector2 _radius = new Vector2(.45f, .85f);
    [SerializeField] private Vector2 _speed = new Vector2(1.8f, 3.2f);
    [SerializeField, Min(1)] private int _limit = 4;
    [SerializeField, Min(.1f)] private float _spawnInterval = 1.6f;
    [SerializeField, Min(1f)] private float _lifetime = 14f;

    private readonly List<Rigidbody> _targets = new List<Rigidbody>();
    private float _nextSpawn;

    private void Start()
    {
        Spawn(0f);
        _nextSpawn = Time.time + _spawnInterval;
    }

    private void FixedUpdate()
    {
        _targets.RemoveAll(target => target == null);
        if (_targets.Count >= _limit || Time.time < _nextSpawn) return;

        Spawn(10f);
        _nextSpawn = Time.time + _spawnInterval;
    }

    private void Spawn(float edge)
    {
        float direction = Random.value < .5f ? -1f : 1f;
        Vector3 offset = new Vector3(-direction * edge, Random.Range(_height.x, _height.y),
            Random.Range(_distance.x, _distance.y));
        Rigidbody target = Instantiate(_targetTemplate, transform.position + offset, Quaternion.identity);
        target.gameObject.SetActive(true);
        target.name = "Flying Target";
        target.mass = Random.Range(_mass.x, _mass.y);
        target.transform.localScale = Vector3.one * (2f * Random.Range(_radius.x, _radius.y));
        target.useGravity = false;
        target.linearDamping = 0f;
        target.linearVelocity = Vector3.right * (direction * Random.Range(_speed.x, _speed.y));

        foreach (Rigidbody other in _targets)
        {
            if (other != null) Physics.IgnoreCollision(target.GetComponent<Collider>(), other.GetComponent<Collider>());
        }

        _targets.Add(target);
        Destroy(target.gameObject, _lifetime);
    }

    public bool TryHit(Rigidbody target)
    {
        if (target == null || !_targets.Remove(target)) return false;

        target.gameObject.SetActive(false);
        Destroy(target.gameObject);
        return true;
    }

    public void ResetTargets()
    {
        foreach (Rigidbody target in _targets)
        {
            if (target == null) continue;
            target.gameObject.SetActive(false);
            Destroy(target.gameObject);
        }

        _targets.Clear();
        Spawn(0f);
        _nextSpawn = Time.time + _spawnInterval;
    }
}
