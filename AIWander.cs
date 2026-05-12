using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NavMeshAgent를 이용해 AI가 지정된 반경 내를 자율 배회하는 컴포넌트.
/// 휴식(Idle)과 배회(Walk) 상태를 주기적으로 반복한다.
/// </summary>
public class AIWander : MonoBehaviour
{
    // --- Inspector 설정 값 ---
    [Header("Wander Settings")]
    [SerializeField] private float _wanderRadius = 10f;
    [SerializeField] private float _arrivalThreshold = 1.5f;

    [Header("Rest Timing (seconds)")]
    [SerializeField] private float _restDurationMin = 1f;
    [SerializeField] private float _restDurationMax = 3f;

    [Header("Wander Timing (seconds)")]
    [SerializeField] private float _wanderDurationMin = 4f;
    [SerializeField] private float _wanderDurationMax = 9f;

    // --- 내부 상태 ---
    private enum AIState { Resting, Wandering }

    private AIState _currentState;
    private NavMeshAgent _agent;
    private Animator _animator;
    private Vector3 _targetWanderPoint;

    // --- 애니메이션 상수 ---
    private const string ANIM_IDLE = "Idle";
    private const string ANIM_WALK = "Walk";
    private const float ANIM_TRANSITION = 0.15f;

    // =========================================================
    // Unity Lifecycle
    // =========================================================

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();

        if (_agent == null)
            Debug.LogError($"[{nameof(AIWander)}] NavMeshAgent component is missing on '{gameObject.name}'.");

        if (_animator == null)
            Debug.LogError($"[{nameof(AIWander)}] Animator component is missing on '{gameObject.name}'.");
    }

    private void Start()
    {
        _targetWanderPoint = GetRandomNavMeshPoint();
        // 첫 상태를 명시적으로 None으로 두어 SetState에서 항상 초기화되도록 처리
        _currentState = (AIState)(-1);

        StartCoroutine(CycleRestRoutine());
    }

    private void Update()
    {
        if (_currentState == AIState.Wandering)
            CheckArrival();
    }

    // =========================================================
    // State Machine
    // =========================================================

    /// <summary>
    /// 상태 전환 처리. 동일 상태로의 재진입을 막아 불필요한 애니메이션 중복 호출을 방지한다.
    /// </summary>
    private void SetState(AIState newState)
    {
        if (_currentState == newState) return;

        _currentState = newState;

        switch (_currentState)
        {
            case AIState.Resting:
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
                _targetWanderPoint = transform.position;
                _animator.CrossFade(ANIM_IDLE, ANIM_TRANSITION, -1);
                break;

            case AIState.Wandering:
                _agent.isStopped = false;
                _targetWanderPoint = GetRandomNavMeshPoint();
                _agent.SetDestination(_targetWanderPoint);
                _animator.CrossFade(ANIM_WALK, ANIM_TRANSITION, -1);
                break;
        }
    }

    // =========================================================
    // Wander Logic
    // =========================================================

    /// <summary>
    /// 목적지 도착 여부를 판정하고, 도착 시 새 목적지를 설정한다.
    /// </summary>
    private void CheckArrival()
    {
        if (Vector3.Distance(transform.position, _targetWanderPoint) < _arrivalThreshold)
        {
            _targetWanderPoint = GetRandomNavMeshPoint();
            _agent.SetDestination(_targetWanderPoint);
        }
    }

    /// <summary>
    /// NavMesh 위에서 유효한 랜덤 지점을 반환한다.
    /// SamplePosition 실패 시 현재 위치를 반환해 예외 이동을 방지한다.
    /// </summary>
    private Vector3 GetRandomNavMeshPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * _wanderRadius + transform.position;

        if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, _wanderRadius, NavMesh.AllAreas))
        {
            return new Vector3(hit.position.x, transform.position.y, hit.position.z);
        }

        Debug.LogWarning($"[{nameof(AIWander)}] NavMesh.SamplePosition failed. Returning current position.");
        return transform.position;
    }

    // =========================================================
    // Coroutine
    // =========================================================

    /// <summary>
    /// 휴식 -> 배회를 무한 반복하는 상태 전환 루틴.
    /// </summary>
    private IEnumerator CycleRestRoutine()
    {
        while (true)
        {
            SetState(AIState.Resting);
            yield return new WaitForSeconds(Random.Range(_restDurationMin, _restDurationMax));

            SetState(AIState.Wandering);
            yield return new WaitForSeconds(Random.Range(_wanderDurationMin, _wanderDurationMax));
        }
    }
}
