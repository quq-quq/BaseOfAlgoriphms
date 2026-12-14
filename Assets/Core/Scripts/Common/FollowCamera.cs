using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _offset = new Vector3(0f, 4f, -8f);
    [SerializeField] private Vector3 _lookOffset = new Vector3(0f, 1f, 4f);
    [SerializeField, Min(.1f)] private float _followSpeed = 7f;

    private Quaternion _heading;

    private void Start()
    {
        _heading = Quaternion.Euler(0f, _target.eulerAngles.y, 0f);
        transform.position = _target.position + _heading * _offset;
        transform.LookAt(_target.position + _heading * _lookOffset);
    }

    private void LateUpdate()
    {
        float blend = 1f - Mathf.Exp(-_followSpeed * Time.deltaTime);
        Vector3 flatForward = Vector3.ProjectOnPlane(_target.forward, Vector3.up);
        if (flatForward.sqrMagnitude > .025f)
        {
            _heading = Quaternion.Slerp(_heading, Quaternion.LookRotation(flatForward), blend);
        }

        Vector3 position = _target.position + _heading * _offset;
        position.y = Mathf.Max(position.y, .6f);
        transform.position = Vector3.Lerp(transform.position, position, blend);
        transform.LookAt(_target.position + _heading * _lookOffset);
    }
}
