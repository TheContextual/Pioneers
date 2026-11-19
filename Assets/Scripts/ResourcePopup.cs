using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ResourcePopup : MonoBehaviour
{
    [SerializeField] private float ttl;

    IEnumerator DestroyAfterTime(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        Destroy(gameObject);
    }

    void Start()
    {
        StartCoroutine(DestroyAfterTime(ttl));
    }
}
