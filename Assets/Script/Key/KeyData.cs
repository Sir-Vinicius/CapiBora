using UnityEngine;

[CreateAssetMenu(fileName = "NewKeyData", menuName = "CapiBora/Key Data")]
public class KeyData : ScriptableObject
{
    [SerializeField] private string keyName;
    [SerializeField] private Sprite icon;

    public string KeyName => string.IsNullOrWhiteSpace(keyName) ? name : keyName;
    public Sprite Icon => icon;
}
