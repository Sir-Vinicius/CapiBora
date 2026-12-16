using MoreMountains.Feedbacks;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class CageController : MonoBehaviour
{
    [Header("Configurações da Jaula")]
    [SerializeField] private bool startsOpen = false;
    [SerializeField] private float openInteractionTime = 1.5f;
    [SerializeField] private KeyData requiredKey; //Verificação se o jogador possui a chave certa para abrir a jaula

    [Header("Referências")]
    [SerializeField] private FollowerManager followerManager;

    [SerializeField] private MMF_Player unlockSound;
    

    [Header("UI")]
    [SerializeField] private CageUI cageUI;

    [Header("Configurações do Portão")]
    [SerializeField] private Transform gate;
    [SerializeField] private GateDirection openingDirection;
    [SerializeField] private float openDistance = 6f;
    [SerializeField] private float openingDuration = 1f;

    private Vector3 closedPosition;
    private Vector3 openPosition;
    private bool isMoving;

    private PlayerInput playerInput;
    private InputAction interactAction;
    private MovePlayer playerMovement;
    private KeyInventory keyInventory;

    private bool interactHeld;
    private float interactionTimer;

    public bool IsOpen { get; private set; }

    public enum GateDirection
    {
        Left,
        Right
    }

    private void Awake()
    {
        IsOpen = startsOpen;

        cageUI.UpdateLockIcon(IsOpen);

        closedPosition = gate.localPosition;

        float direction = openingDirection == GateDirection.Left ? -1f : 1f;

        openPosition = closedPosition + Vector3.right * direction * openDistance;

        if (IsOpen)
            gate.localPosition = openPosition;

    }

    private void Update()
    {
        // Só conta o tempo enquanto a jaula estiver trancada
        // e o jogador estiver segurando E.
        if (IsOpen || !interactHeld || playerInput == null)
            return;

        interactionTimer += Time.deltaTime;
        cageUI.SetProgress(interactionTimer / openInteractionTime);

        bool hasRequiredKey = keyInventory != null && keyInventory.HasKey(requiredKey);

        if (interactionTimer >= openInteractionTime)
        {
            if (hasRequiredKey)
            {
                OpenCage();
                interactHeld = false;
            }
            else
            {
                string keyLabel = requiredKey != null ? requiredKey.KeyName : "específica";
                Debug.Log($"Você precisa da chave ({keyLabel}) para abrir esta jaula");
                interactionTimer = 0f;
                cageUI.SetProgress(0f);
                interactHeld = false;
            }
        }
    }

    public void OpenCage()
    {
        Debug.Log("OpenCage foi chamado!");
        if (IsOpen || isMoving) return;

        IsOpen = true;
        cageUI.UpdateLockIcon(true);
        interactionTimer = 0f;
        cageUI.SetProgress(0f);

        StartCoroutine(MoveGate(openPosition));

        Debug.Log($"{name}: Jaula aberta!");
        unlockSound.PlayFeedbacks();
    }

    public void LockCage()
    {
        if (!IsOpen || isMoving) return;

        IsOpen = false;

        StartCoroutine(MoveGate(closedPosition));

        Debug.Log($"{name}: Jaula trancada!");
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Algo entrou na área de interação: " + other.name);

        PlayerInput detectedInput =
            other.GetComponentInParent<PlayerInput>();

        if (detectedInput == null)
        {
            Debug.LogWarning("O objeto detectado não possui PlayerInput!");
            return;
        }

        cageUI.Show(transform, IsOpen);

        Debug.Log("Jogador detectado pela jaula!");

        if (playerInput != null && playerInput != detectedInput)
            return;

        playerInput = detectedInput;
        playerMovement = playerInput.GetComponent<MovePlayer>();
        keyInventory = playerInput.GetComponent<KeyInventory>();
        if (keyInventory == null) keyInventory = playerInput.GetComponentInParent<KeyInventory>();
        if (keyInventory == null) keyInventory = FindAnyObjectByType<KeyInventory>();

        interactAction =
            playerInput.actions.FindAction("Interact", false);

        if (interactAction == null)
        {
            Debug.LogWarning("Action Interact não encontrada!");
            return;
        }

        interactAction.started += OnInteractStarted;
        interactAction.canceled += OnInteractCanceled;

        Debug.Log("Action Interact conectada à jaula!");
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerInput detectedInput =
            other.GetComponentInParent<PlayerInput>();

        if (detectedInput == null || detectedInput != playerInput)
            return;

        UnsubscribeFromInput();
        cageUI.Hide();
    }

    private void OnInteractStarted(InputAction.CallbackContext context)
    {
        Debug.Log("Interação E iniciada!");
        if (!IsOpen)
        {
            cageUI.SetProgress(0f);
            interactionTimer = 0f;
            interactHeld = true;
            return;
        }
    }

    private void OnInteractCanceled(InputAction.CallbackContext context)
    {
        cageUI.SetProgress(0f);
        interactHeld = false;
        interactionTimer = 0f;
    }

    private void UnsubscribeFromInput()
    {
        if (interactAction != null)
        {
            interactAction.started -= OnInteractStarted;
            interactAction.canceled -= OnInteractCanceled;
        }

        interactAction = null;
        playerInput = null;
        playerMovement = null;

        interactHeld = false;
        interactionTimer = 0f;
    }

    private void OnDestroy()
    {
        UnsubscribeFromInput();
    }

    private IEnumerator MoveGate(Vector3 targetPosition)
    {
        isMoving = true;

        Vector3 startPosition = gate.localPosition;
        float elapsedTime = 0f;

        while (elapsedTime < openingDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = elapsedTime / openingDuration;
            progress = Mathf.SmoothStep(0f, 1f, progress);

            gate.localPosition = Vector3.Lerp(
                startPosition,
                targetPosition,
                progress
            );

            yield return null;
        }

        gate.localPosition = targetPosition;
        isMoving = false;

        if (IsOpen)
            cageUI.HideLockIcon();
        else
            cageUI.UpdateLockIcon(false);
    }
}
