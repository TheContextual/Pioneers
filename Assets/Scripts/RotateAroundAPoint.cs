using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotateAroundAPoint : MonoBehaviour
{
    [SerializeField] private Vector3 center;
    [SerializeField][Range(0, 100)] private float radius;
    [Range(70, 290)] private float angle;  //current angle from center to orbital (NOT PHYSICAL ROTATION OF THE TRANSFORM OF LIGHT OBJECT)
    [SerializeField][Range(5, 19)] private float timeOfDay;

    private Vector3 endPosition;

    private float angleRotation;

    private void OnValidate()
    {
        angle = 15.7f * timeOfDay - 8.5f;
        endPosition = new Vector3(center.x - radius * Mathf.Sin(angle * ((2 * Mathf.PI) / 360f)), center.y - radius * Mathf.Cos(angle * ((2 * Mathf.PI) / 360f)), center.z);
        transform.position = endPosition;
        //this updates the position of whatever object this script is attached to :O

        //euler angles takes rotation as degrees
        angleRotation = mod((-angle), 360);
        transform.localEulerAngles = new Vector3(transform.localEulerAngles.x, transform.localEulerAngles.y, angleRotation);
    }

    //this is necessary as '%' keeps negative numbers instead of absoluting them i.e. -1 & 2 == -1 whereas mod(-1, 2) == 1
    float mod(float x, float m)
    {
        return (x % m + m) % m;
    }
}
