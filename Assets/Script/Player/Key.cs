using System;
using UnityEngine;

public class Key : MonoBehaviour
{
    //Event
    public static event Action OnKeyCollected;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Key"))
        {
            Debug.Log("Chave coletada");
            OnKeyCollected?.Invoke();
            Destroy(other.gameObject);
        }
    }
}
