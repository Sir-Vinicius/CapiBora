using System.Collections;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created



    [Header("References")]
    public NavMeshAgent agent;
    public Transform[] patrolPoints;
    public EnemyStateMachine stateMachine;
    [SerializeField] private SecurityCameraVision[] securityCameras;

    public int currentPoint;

    [SerializeField] private Animator animator; 

    private int inputXHash = Animator.StringToHash("inputX");
    private int inputYHash = Animator.StringToHash("inputY");

    private int speedHash = Animator.StringToHash("Speed");



    [Header("Vision")]
    public float visionAngle = 110;
    public int visionRange = 7;
    public float lostDuration = 2f;
    public float targetHeight = 1f;
    public LayerMask visionMask;
    public Transform target;
    private Transform currentTarget;
    public UIManager uiManager;

    [Header("Audio")]
    [SerializeField] private MMF_Player footstepSound;

    //Pedro: Adicionado para a habilidade do Tatu
    [Header("Stun")]
    private bool isStunned = false;
    private Coroutine stunCoroutine;

    public bool IsStunned => isStunned;

    void OnEnable()
    {
        if (securityCameras == null || securityCameras.Length == 0)
        {
            Debug.LogWarning("Nenhuma SecurityCameraVision foi referenciada no Enemy.");
            return;
        }

        foreach (SecurityCameraVision cameraVision in securityCameras)
        {
            if (cameraVision != null)
            {
                cameraVision.OnPlayerDetected += HandlePlayerDetected;
            }
        }
    }

    void OnDisable()
    {
        if (securityCameras == null) return;

        foreach (SecurityCameraVision cameraVision in securityCameras)
        {
            if (cameraVision != null)
            {
                cameraVision.OnPlayerDetected -= HandlePlayerDetected;
            }
        }
    }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        stateMachine = GetComponent<EnemyStateMachine>();

        stateMachine.ChangeState(EnemyStateMachine.EnemyState.Patrol);

        animator = GetComponentInChildren<Animator>();

        //agent.SetDestination(patrolPoints[currentPoint].position);
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        Vector3 direction = agent.desiredVelocity;
        Vector3 directionAnimation = new Vector3(direction.x, 0, direction.z).normalized;

        animator.SetFloat(inputXHash, directionAnimation.x);
        animator.SetFloat(inputYHash, directionAnimation.z);
        animator.SetFloat(speedHash, agent.velocity.magnitude);

        // Áudio dos passos
        if (agent.velocity.magnitude > 0.1f && !footstepSound.IsPlaying) footstepSound.PlayFeedbacks();
    }



    public void Patrol()
    {
        if (patrolPoints.Length == 0)
            return;

        if (!agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            currentPoint = (currentPoint + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[currentPoint].position);
        }
    }

    public void Chase(Transform target)
    {
        agent.SetDestination(target.position);
    }

    void HandlePlayerDetected(Transform detectedPlayer)
    {
        currentTarget = detectedPlayer;

        stateMachine.ChangeState(EnemyStateMachine.EnemyState.Chase);
    }

    public bool CanSeePlayer()
    {
        if (target == null)
            return false;

        Vector3 origin = transform.position;

        Vector3 targetPosition = target.transform.position;

        Vector3 direction = targetPosition - origin;
        float angle = Vector3.Angle(direction, transform.forward);

        Debug.DrawRay(origin, direction.normalized * visionRange, Color.red);

        float currentDis = Vector3.Distance(target.transform.position, transform.position);

        RaycastHit hit;

        Debug.DrawRay(
    origin,
    transform.forward * visionRange,
    Color.green,
    0.1f);
        if (angle <= visionAngle && currentDis <= visionRange)
        {
            if (Physics.Linecast(origin, targetPosition, out hit))
                if (hit.transform.CompareTag("Player"))
                {
                    return true;
                }
                else
                {
                    return false;
                }
            else
            {
                return false;
            }
        }
        else
        {
            return false;
        }


    }

   

    public void FindTargets()
    {
        /*
         targets = GameObject.FindGameObjectsWithTag("Player");

         foreach (GameObject target in targets)
         {
             Debug.Log("Verificando: " + target.name);

             bool canSee = CanSeePlayer(target.transform);

             Debug.Log("Pode enxergar? " + canSee);

             if (CanSeePlayer(target.transform))
             {
                 currentTarget = target.transform;
                 stateMachine.ChangeState(EnemyStateMachine.EnemyState.Chase);

                 Debug.Log("Player detected: " + target.name);
                 return;
             }
         }

         currentTarget = null;
        */
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        float halfAngle = visionAngle * 0.5f;

        Vector3 centerDirection = transform.forward * visionRange;

        Vector3 leftDirection =
            Quaternion.AngleAxis(-halfAngle, Vector3.up) *
            transform.forward *
            visionRange;

        Vector3 rightDirection =
            Quaternion.AngleAxis(halfAngle, Vector3.up) *
            transform.forward *
            visionRange;

        Gizmos.color = Color.green;

        Gizmos.DrawRay(origin, centerDirection);
        Gizmos.DrawRay(origin, leftDirection);
        Gizmos.DrawRay(origin, rightDirection);

        Gizmos.DrawLine(
            origin + leftDirection,
            origin + rightDirection
        );
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            uiManager.ShowDefeatScreen();
        }
    }

    public void Stun(float duration)
    {
        if (duration <= 0) return;

        if (stunCoroutine != null)
        {
            StopCoroutine(stunCoroutine);
        }

        stunCoroutine = StartCoroutine(StunRoutine(duration));
    }
    
    IEnumerator StunRoutine(float duration)
    {
        isStunned = true;
        currentTarget = null;

        if (stateMachine != null)
        {
            stateMachine.ChangeState(EnemyStateMachine.EnemyState.Idle);
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.isStopped = true;
        }

        if (animator != null)
        {
            animator.SetFloat(inputXHash, 0f);
            animator.SetFloat(inputYHash, 0f);
        }

        yield return new WaitForSeconds(duration);

        isStunned = false;
        stunCoroutine = null;
        
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }

        if (stateMachine != null)
        {
            stateMachine.ChangeState(EnemyStateMachine.EnemyState.Patrol);
        }
    }
}
