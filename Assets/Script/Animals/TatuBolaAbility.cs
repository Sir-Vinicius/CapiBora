using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class TatuBolaAbility : MonoBehaviour
{
    [Header("Configurações de Rolamento")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float maxDistance = 8f;
    [SerializeField] private float maxDuration = 2f;
    [SerializeField] private float enemyStunDuration = 3f;

    [Header("Retorno à Fila")]
    [SerializeField] private float waitDuration = 2f; //Tempo parado após terminar o rolamento
    [SerializeField] private float returnSpeed = 7f;

    private Vector3 rollDirection;
    private float distanceTraveled = 0f;
    private float timer = 0f;
    private string originalTag;
    private Animator meuAnin;

    private enum AbilityPhase { None, Rolling, Waiting, Returning }
    private AbilityPhase currentPhase = AbilityPhase.None;
    private AnimalFollower animalFollower;
    private Coroutine cycleRoutine;

    void Awake()
    {
        originalTag = gameObject.tag;
        animalFollower = GetComponent<AnimalFollower>();
        meuAnin = GetComponent<Animator>();
    }

    public void LaunchAbility(Vector3 direction, Transform playerTransform = null)
    {
        //Impede relançar se já estiver no meio do rolamento, parada ou retorno
        if (currentPhase != AbilityPhase.None) return;

        rollDirection = direction.sqrMagnitude > 0.01f ? direction : Vector3.forward;
        rollDirection.y = 0f;
        rollDirection.Normalize();

        //Resolve a origem do Player se não foi passada diretamente
        if (playerTransform == null)
        {
            MovePlayer movePlayer = FindAnyObjectByType<MovePlayer>();
            if (movePlayer != null)
            {
                playerTransform = movePlayer.transform;
            }
            else
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) playerTransform = playerObj.transform;
            }
        }

        //Posiciona o Tatu no Transform do Player
        if (playerTransform != null)
        {
            Vector3 startPos = playerTransform.position + rollDirection;
            startPos.y = transform.position.y;
            transform.position = startPos;
        }

        distanceTraveled = 0f;
        timer = 0f;
        currentPhase = AbilityPhase.Rolling;

        //Evita que o tatu seja adicionado na fila novamente no lançamento
        gameObject.tag = "Untagged";

        if (animalFollower != null)
        {
            animalFollower.enabled = false;
        }

        if (cycleRoutine != null)
        {
            StopCoroutine(cycleRoutine);
        }
        cycleRoutine = StartCoroutine(AbilityLifecycleRoutine());

        Debug.Log("Habilidade do Tatu foi usada");
        meuAnin.SetTrigger("Habilidade");
    }

    IEnumerator AbilityLifecycleRoutine()
    {
        while (currentPhase == AbilityPhase.Rolling)
        {
            float step = speed * Time.fixedDeltaTime;
            transform.position += rollDirection * step;

            distanceTraveled += step;
            timer += Time.fixedDeltaTime;

            if (distanceTraveled >= maxDistance || timer >= maxDuration)
            {
                currentPhase = AbilityPhase.Waiting;
                break;
            }

            yield return new WaitForFixedUpdate();
        }

        if (currentPhase == AbilityPhase.Waiting)
        {
            if (waitDuration > 0f)
            {
                yield return new WaitForSeconds(waitDuration);
            }
            currentPhase = AbilityPhase.Returning;
        }

        while (currentPhase == AbilityPhase.Returning)
        {
            Vector3 returnPoint = GetReturnTargetPosition();
            transform.position = Vector3.MoveTowards(transform.position, returnPoint, returnSpeed * Time.fixedDeltaTime);

            if (Vector3.Distance(transform.position, returnPoint) <= 0.15f)
            {
                break;
            }

            yield return new WaitForFixedUpdate();
        }

        FinishAbilityAndResumeFollowing();
        cycleRoutine = null;
    }

    Vector3 GetReturnTargetPosition()
    {
        if (animalFollower != null && animalFollower.TryGetDesiredFollowPosition(out Vector3 followPos))
        {
            return followPos;
        }

        if (animalFollower != null && animalFollower.TargetToFollow != null)
        {
            return animalFollower.TargetToFollow.position;
        }

        return transform.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (currentPhase != AbilityPhase.Rolling) return;

        if (other.CompareTag("Obstacle"))
        {
            Debug.Log("Tatu colidiu com um obstáculo e parou");
            currentPhase = AbilityPhase.Waiting;
            return;
        }

        if (other.CompareTag("Enemy"))
        {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy == null)
            {
                enemy = other.GetComponentInParent<Enemy>();
            }

            if (enemy != null)
            {
                enemy.Stun(enemyStunDuration);
            }
        }
    }

    void FinishAbilityAndResumeFollowing()
    {
        currentPhase = AbilityPhase.None;

        if (!string.IsNullOrEmpty(originalTag))
        {
            gameObject.tag = originalTag;
        }

        if (animalFollower != null)
        {
            animalFollower.enabled = true;
            meuAnin.SetTrigger("Voltando");
        }
    }

    public void OnRejoinedQueue()
    {
        if (cycleRoutine != null)
        {
            StopCoroutine(cycleRoutine);
            cycleRoutine = null;
        }

        currentPhase = AbilityPhase.None;
        distanceTraveled = 0f;
        timer = 0f;

        if (!string.IsNullOrEmpty(originalTag))
        {
            gameObject.tag = originalTag;
        }

        if (animalFollower != null)
        {
            animalFollower.enabled = true;
        }
    }
}
