using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class ResourcePopup : MonoBehaviour
{
    [SerializeField] private float ttl;
    [SerializeField] private float timeBeforeMove;
    // our animation curve
    [Space(10)]
    [SerializeField] AnimationCurve curve;
    public Vector2 destination;

    private RectTransform rtransform;
    private float startTime;
    private Vector3 initialPosition;

    private bool startMoving = false;

    IEnumerator DestroyAfterTime(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        Destroy(gameObject);
    }

    IEnumerator EnableMoveAfterTime(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        startMoving = true;
        startTime = Time.time;
    }

    float Lerp(float a, float b, float t)
    {
        return a * (1 - t) + b * t;
    }

    Vector2 Lerp(Vector2 a, Vector2 b, float t)
    {
        return new Vector2(Lerp(a.x, b.x, t), Lerp(a.y, b.y, t));
    }

    void Start()
    {
        rtransform = GetComponent<RectTransform>();
        initialPosition = rtransform.localPosition;
        StartCoroutine(DestroyAfterTime(ttl));
        StartCoroutine(EnableMoveAfterTime(timeBeforeMove));
    }

    void Update()
    {
        if (!startMoving)
        {
            
        }
        else
        {
            float currentTime = Time.time;

            float t_unscaled = currentTime - startTime;
            float t = t_unscaled / (ttl - timeBeforeMove);

            Vector2 currentPosition = Lerp(initialPosition, destination, curve.Evaluate(t));
            rtransform.localPosition = new Vector3(currentPosition.x, currentPosition.y);
        }
    }
}
