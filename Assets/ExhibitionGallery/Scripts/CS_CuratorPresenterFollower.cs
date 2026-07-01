using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CharacterController))]
public class CS_CuratorPresenterFollower : MonoBehaviour
{
    private static readonly float[] CandidateAngleOffsets = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };

    [Header("References")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private CharacterController characterController;

    [Header("Follow")]
    [SerializeField] private float followDistance = 2f;
    [SerializeField] private float moveSpeed = 2.8f;
    [SerializeField] private float distanceTolerance = 0.2f;
    [SerializeField] private float pathCornerTolerance = 0.15f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float repathInterval = 0.25f;
    [SerializeField] private float repathDistanceThreshold = 0.35f;
    [SerializeField] private float navMeshSampleRadius = 1.5f;
    [SerializeField] private float teleportRecoveryDistance = 8f;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs;

    private readonly NavMeshPath navMeshPath = new NavMeshPath();
    private readonly NavMeshPath pathEvaluationBuffer = new NavMeshPath();
    private Vector3 currentDestination;
    private Vector3 lastDesiredTarget;
    private float verticalVelocity;
    private float nextRepathTime;
    private int currentCornerIndex;
    private bool hasPath;

    private void Awake()
    {
        TryAssignReferences();
        teleportRecoveryDistance = Mathf.Max(followDistance + 0.5f, teleportRecoveryDistance);
    }

    private void OnValidate()
    {
        followDistance = Mathf.Max(0.5f, followDistance);
        moveSpeed = Mathf.Max(0f, moveSpeed);
        distanceTolerance = Mathf.Max(0.05f, distanceTolerance);
        pathCornerTolerance = Mathf.Max(0.05f, pathCornerTolerance);
        rotationSpeed = Mathf.Max(0f, rotationSpeed);
        repathInterval = Mathf.Max(0.05f, repathInterval);
        repathDistanceThreshold = Mathf.Max(0.05f, repathDistanceThreshold);
        navMeshSampleRadius = Mathf.Max(0.1f, navMeshSampleRadius);
        teleportRecoveryDistance = Mathf.Max(followDistance + 0.5f, teleportRecoveryDistance);
    }

    private void Update()
    {
        TryAssignReferences();
        UpdateFollow();
    }

    private void UpdateFollow()
    {
        if (playerTarget == null)
        {
            ClearPath();
            return;
        }

        Vector3 targetPosition = GetDesiredFollowPosition();
        bool isOutsideFollowBand = IsOutsideFollowBand();

        if (TryRecoverToPlayerVicinity(targetPosition))
        {
            RotateTowards(playerTarget.position - transform.position);
            return;
        }

        bool canUseNavMesh = HasUsableNavMesh();
        bool shouldRefreshPath =
            canUseNavMesh &&
            isOutsideFollowBand &&
            Time.time >= nextRepathTime &&
            NeedsRepath(targetPosition);

        if (shouldRefreshPath)
        {
            RefreshPath(targetPosition);
            nextRepathTime = Time.time + repathInterval;
        }

        Vector3 moveDirection = Vector3.zero;
        if (isOutsideFollowBand && TryGetCurrentMoveDirection(out Vector3 nextDirection))
        {
            moveDirection = nextDirection;
        }
        else if (isOutsideFollowBand)
        {
            moveDirection = GetDirectMoveDirection(targetPosition);
        }

        Move(moveDirection);
        RotateTowards(playerTarget.position - transform.position);
    }

    private Vector3 GetDesiredFollowPosition()
    {
        Vector3 toPlayer = playerTarget.position - transform.position;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude <= 0.0001f)
        {
            toPlayer = -playerTarget.forward;
            toPlayer.y = 0f;
        }

        Vector3 directionToPlayer = toPlayer.normalized;
        Vector3 desired = playerTarget.position - (directionToPlayer * followDistance);
        desired.y = playerTarget.position.y;
        return desired;
    }

    private bool TryRecoverToPlayerVicinity(Vector3 targetPosition)
    {
        if (GetPlanarDistance(transform.position, playerTarget.position) <= teleportRecoveryDistance)
        {
            return false;
        }

        Vector3 recoveredPosition = targetPosition;
        recoveredPosition.y = playerTarget.position.y;

        if (characterController != null && characterController.enabled)
        {
            characterController.enabled = false;
            transform.position = recoveredPosition;
            characterController.enabled = true;
        }
        else
        {
            transform.position = recoveredPosition;
        }

        verticalVelocity = 0f;
        ClearPath();
        LogDebug("Curator recovered to the player vicinity.");
        return true;
    }

    private void RefreshPath(Vector3 desiredTarget)
    {
        lastDesiredTarget = desiredTarget;
        ClearPath();

        if (!TryGetNavMeshStartPosition(out Vector3 navMeshStart))
        {
            LogDebug("NavMesh start sample failed. Waiting for a valid walkable position.");
            return;
        }

        if (!TryResolveDestination(desiredTarget, navMeshStart, out currentDestination))
        {
            LogDebug("NavMesh destination sample failed. Waiting for a reachable follow point.");
            return;
        }

        if (!NavMesh.CalculatePath(navMeshStart, currentDestination, NavMesh.AllAreas, navMeshPath))
        {
            LogDebug("NavMesh path calculation failed.");
            ClearPath();
            return;
        }

        if (navMeshPath.status == NavMeshPathStatus.PathInvalid || navMeshPath.corners.Length == 0)
        {
            LogDebug("NavMesh returned an invalid path.");
            ClearPath();
            return;
        }

        hasPath = true;
        currentCornerIndex = navMeshPath.corners.Length > 1 ? 1 : 0;
    }

    private bool TryGetCurrentMoveDirection(out Vector3 moveDirection)
    {
        moveDirection = Vector3.zero;
        if (!hasPath)
        {
            return false;
        }

        while (currentCornerIndex < navMeshPath.corners.Length)
        {
            Vector3 moveTarget = navMeshPath.corners[currentCornerIndex];
            moveTarget.y = transform.position.y;

            if (GetPlanarDistance(transform.position, moveTarget) <= pathCornerTolerance)
            {
                currentCornerIndex++;
                continue;
            }

            Vector3 planarOffset = moveTarget - transform.position;
            planarOffset.y = 0f;
            if (planarOffset.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            moveDirection = planarOffset.normalized;
            return true;
        }

        hasPath = false;
        return false;
    }

    private void Move(Vector3 moveDirection)
    {
        if (characterController == null || !characterController.enabled)
        {
            transform.position += moveDirection * (moveSpeed * Time.deltaTime);
            return;
        }

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += Physics.gravity.y * Time.deltaTime;

        Vector3 moveDelta = (moveDirection * moveSpeed) + (Vector3.up * verticalVelocity);
        characterController.Move(moveDelta * Time.deltaTime);
    }

    private Vector3 GetDirectMoveDirection(Vector3 targetPosition)
    {
        Vector3 planarOffset = targetPosition - transform.position;
        planarOffset.y = 0f;

        if (planarOffset.sqrMagnitude <= 0.0001f)
        {
            return Vector3.zero;
        }

        return planarOffset.normalized;
    }

    private void RotateTowards(Vector3 lookDirection)
    {
        lookDirection.y = 0f;
        if (lookDirection.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private void TryAssignReferences()
    {
        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }

        if (playerTarget == null)
        {
            CS_PlayerController playerController = FindAnyObjectByType<CS_PlayerController>();
            if (playerController != null)
            {
                playerTarget = playerController.transform;
            }
        }
    }

    private bool IsOutsideFollowBand()
    {
        float distanceToPlayer = GetPlanarDistance(transform.position, playerTarget.position);
        return Mathf.Abs(distanceToPlayer - followDistance) > distanceTolerance;
    }

    private bool NeedsRepath(Vector3 desiredTarget)
    {
        if (!hasPath)
        {
            return true;
        }

        float desiredShift = GetPlanarDistance(lastDesiredTarget, desiredTarget);
        return desiredShift > repathDistanceThreshold;
    }

    private bool TryGetNavMeshStartPosition(out Vector3 navMeshStart)
    {
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit navMeshHit, navMeshSampleRadius, NavMesh.AllAreas))
        {
            navMeshStart = navMeshHit.position;
            return true;
        }

        navMeshStart = transform.position;
        return false;
    }

    private bool HasUsableNavMesh()
    {
        if (!TryGetNavMeshStartPosition(out _))
        {
            return false;
        }

        return NavMesh.SamplePosition(playerTarget.position, out _, navMeshSampleRadius, NavMesh.AllAreas);
    }

    private bool TryResolveDestination(Vector3 desiredTarget, Vector3 navMeshStart, out Vector3 resolvedDestination)
    {
        resolvedDestination = desiredTarget;

        Vector3 baseDirection = desiredTarget - playerTarget.position;
        baseDirection.y = 0f;

        if (baseDirection.sqrMagnitude <= 0.0001f)
        {
            baseDirection = -playerTarget.forward;
            baseDirection.y = 0f;
        }

        if (baseDirection.sqrMagnitude <= 0.0001f)
        {
            baseDirection = Vector3.back;
        }

        baseDirection.Normalize();

        bool foundCandidate = false;
        float bestScore = float.MaxValue;

        for (int i = 0; i < CandidateAngleOffsets.Length; i++)
        {
            Vector3 candidateDirection = Quaternion.Euler(0f, CandidateAngleOffsets[i], 0f) * baseDirection;
            Vector3 candidatePosition = playerTarget.position + (candidateDirection * followDistance);

            if (!NavMesh.SamplePosition(candidatePosition, out NavMeshHit navMeshHit, navMeshSampleRadius, NavMesh.AllAreas))
            {
                continue;
            }

            if (!NavMesh.CalculatePath(navMeshStart, navMeshHit.position, NavMesh.AllAreas, pathEvaluationBuffer))
            {
                continue;
            }

            if (pathEvaluationBuffer.status == NavMeshPathStatus.PathInvalid || pathEvaluationBuffer.corners.Length == 0)
            {
                continue;
            }

            float score = GetPathScore(candidatePosition, navMeshHit.position, pathEvaluationBuffer);
            if (score >= bestScore)
            {
                continue;
            }

            bestScore = score;
            resolvedDestination = navMeshHit.position;
            foundCandidate = true;
        }

        return foundCandidate;
    }

    private float GetPathScore(Vector3 requestedPosition, Vector3 sampledPosition, NavMeshPath path)
    {
        float completionPenalty = path.status == NavMeshPathStatus.PathComplete ? 0f : 50f;
        float distanceError = Mathf.Abs(GetPlanarDistance(playerTarget.position, sampledPosition) - followDistance);
        float sampleOffset = GetPlanarDistance(requestedPosition, sampledPosition);
        return completionPenalty + GetPathLength(path) + (distanceError * 4f) + sampleOffset;
    }

    private float GetPathLength(NavMeshPath path)
    {
        float totalLength = 0f;
        Vector3[] corners = path.corners;
        for (int i = 1; i < corners.Length; i++)
        {
            totalLength += Vector3.Distance(corners[i - 1], corners[i]);
        }

        return totalLength;
    }

    private float GetPlanarDistance(Vector3 from, Vector3 to)
    {
        Vector3 planarDelta = to - from;
        planarDelta.y = 0f;
        return planarDelta.magnitude;
    }

    private void ClearPath()
    {
        hasPath = false;
        currentCornerIndex = 0;
        currentDestination = transform.position;
    }

    private void LogDebug(string message)
    {
        if (!enableDebugLogs)
        {
            return;
        }

        Debug.Log($"[CS_CuratorPresenterFollower] {message}");
    }
}
