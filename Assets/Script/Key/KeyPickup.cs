using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class KeyPickup : MonoBehaviour
{
    [SerializeField] private KeyData keyData;

    //Event
    public static event Action<KeyData> OnKeyCollected;

    private void OnTriggerEnter(Collider other)
    {
        if (keyData == null)
        {
            Debug.LogWarning($"{name}: KeyData não atribuído!", this);
            return;
        }

        if (other.CompareTag("Player") || other.GetComponentInParent<PlayerInput>() != null)
        {
            Debug.Log("Chave coletada");
            OnKeyCollected?.Invoke(keyData);
            Destroy(gameObject);
        }
    }
}
