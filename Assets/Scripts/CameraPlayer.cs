using System;
using UnityEngine;

public class CameraPlayer : MonoBehaviour
{
    [SerializeField] private LayerMask layersDetect;
    public event Action<GameObject> seeEvent;
    public event Action unSeeEvent;

    void Update()
    {
        checkObject();
    }

    void checkObject()
    {
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 10f, layersDetect))
        {
            seeEvent?.Invoke(hit.collider.gameObject);
        }
        else
        {
            unSeeEvent?.Invoke();
        }
    }
}