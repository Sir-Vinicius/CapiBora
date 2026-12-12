using System.Collections.Generic;
using MoreMountains.Feedbacks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class MovePlayer : MonoBehaviour
{
    [Header("Spawn")]
    [SerializeField] private Transform spawnPoint;

    [Header("Sons")]
    [SerializeField] private MMF_Player footstepSound;

    [Header("Referências")]
    public Rigidbody meuRB;
    public Vector2 direcaoInput;

    [SerializeField] private float vel = 5f;
    private Vector3 forward, right;

    private Animator animator;

    private int inputXHash = Animator.StringToHash("inputX");
    private int inputYHash = Animator.StringToHash("inputY");

    private Vector2 lastDirection = Vector2.down;
    private int speedHash = Animator.StringToHash("Speed");
    private Vector2 direcaoCandidata;

    private float tempoMudancaDirecao;
    private float atrasoDirecao = 0.02f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        animator = GetComponent<Animator>();

        meuRB = GetComponent<Rigidbody>();

        if (spawnPoint != null)
        {
            meuRB.position = spawnPoint.position;
            transform.position = spawnPoint.position;
        }
        else Debug.LogWarning("SpawnPoint não atribuído no Inspector do MovePlayer");


        forward = Camera.main.transform.forward;
        forward.y = 0;
        forward = Vector3.Normalize(forward);
        
        right = Camera.main.transform.right;
        right.y = 0;
        right = Vector3.Normalize(right);
    }

    public void Mover(InputAction.CallbackContext context)
    {
        direcaoInput = context.ReadValue<Vector2>();

        if (direcaoInput.sqrMagnitude > 0.01f)
        {
            Vector2 novaDirecao = direcaoInput.normalized;

            if ((novaDirecao - direcaoCandidata).sqrMagnitude > 0.0001f)
            {
                direcaoCandidata = novaDirecao;
                tempoMudancaDirecao = Time.time;
            }
        }


    }

    // Update is called once per frame
    void FixedUpdate()
    {
        Vector3 movimento = new Vector3(direcaoInput.x * right.x + direcaoInput.y * forward.x, 0, direcaoInput.x * right.z + direcaoInput.y * forward.z);
        Vector3 novaPosicao = meuRB.position + movimento * vel * Time.fixedDeltaTime;
        meuRB.MovePosition(novaPosicao);

        if (direcaoInput.sqrMagnitude > 0.01f &&
       Time.time - tempoMudancaDirecao >= atrasoDirecao)
        {
            lastDirection = direcaoCandidata;
        }

        animator.SetFloat(inputXHash, lastDirection.x);
        animator.SetFloat(inputYHash, lastDirection.y);

        animator.SetFloat(speedHash, direcaoInput.sqrMagnitude);

        //som passos
        if (direcaoInput.sqrMagnitude > 0.01f && !footstepSound.IsPlaying) footstepSound.PlayFeedbacks();
    }

    public void ResetPositionHistory()
    {
        //positionHistory.Clear();
        //positionHistory.Add(transform.position);
    }
}
