using UnityEngine;
using UnityEngine.InputSystem;

public class DroneManualAttitude : MonoBehaviour
{
    [SerializeField, Range(5f, 40f)] private float _tilt = 22f;
    [SerializeField, Min(0f)] private float _yawSpeed = 1.6f;

    private float _pitch;
    private float _roll;
    private float _yaw;

    public float YawRate => _yaw * _yawSpeed;

    public void ReadInput(Keyboard keyboard)
    {
        _pitch = Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
        _roll = Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed);
        _yaw = Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);
    }

    public Vector3 GetDesiredUp(Quaternion rotation)
    {
        Quaternion heading = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
        Vector2 direction = Vector2.ClampMagnitude(new Vector2(_pitch, _roll), 1f);
        return heading * (Quaternion.Euler(direction.x * _tilt, 0f, -direction.y * _tilt) * Vector3.up);
    }

    private float Axis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
