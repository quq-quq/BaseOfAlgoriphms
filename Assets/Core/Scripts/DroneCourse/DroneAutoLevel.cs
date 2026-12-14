using UnityEngine;

public class DroneAutoLevel : MonoBehaviour
{
    public Vector3 GetTorque(Quaternion rotation, Vector3 angularVelocity, Vector3 desiredUp, float yawRate)
    {
        Quaternion inverse = Quaternion.Inverse(rotation);
        Quaternion correction = Quaternion.FromToRotation(rotation * Vector3.up, desiredUp);
        correction.ToAngleAxis(out float angle, out Vector3 axis);
        Vector3 error = inverse * (axis * (Mathf.DeltaAngle(0f, angle) * Mathf.Deg2Rad));
        Vector3 localSpeed = inverse * angularVelocity;

        Vector3 torque = error * 26f - localSpeed * 4.5f;
        torque.y = (yawRate - localSpeed.y) * 2.8f;
        return torque;
    }
}
