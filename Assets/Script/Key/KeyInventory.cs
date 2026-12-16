using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class KeyInventory : MonoBehaviour
{
    private readonly HashSet<KeyData> collectedKeys = new HashSet<KeyData>();

    void OnEnable()
    {
        KeyPickup.OnKeyCollected += HandleKeyCollected;
    }

    void OnDisable()
    {
        KeyPickup.OnKeyCollected -= HandleKeyCollected;
    }

    void HandleKeyCollected(KeyData keyData)
    {
        if (keyData == null) return;
        
        if (collectedKeys.Add(keyData))
        {
            Debug.Log($"Chave adicionada ao inventário: {keyData.KeyName}");
        }
    }

    public bool HasKey(KeyData requiredKey)
    {
        if (requiredKey == null) return true; //Se a jaula não exige chave, libera
        return collectedKeys.Contains(requiredKey);
    }
}
