using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Add this to the same GameObject as EnemyController (it needs the same
/// NavMeshAgent your enemy already has). This is the piece that actually
/// detects a closed door ahead and triggers it -- your EnemyDoorOpener
/// script (on the door) only knows how to open itself when told to; this is
/// what tells it to.
///
/// No changes to EnemyController.cs needed. Only touches agent.isStopped
/// while actively handling a door, and releases it immediately after, so it
/// won't fight Attack() or WaitAtPatrolPoint().
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyDoorSensor : MonoBehaviour
{
    [Header("Detection")]
    [Tooltip("Layer your door colliders are on (assign a dedicated 'Door' layer to your door objects).")]
    [SerializeField] private LayerMask doorLayer;

    [Tooltip("How far ahead of the agent to look for a door.")]
    [SerializeField] private float detectionRange = 2.2f;

    [Tooltip("Radius of the detection sweep -- roughly the width of the NPC.")]
    [SerializeField] private float detectionRadius = 0.5f;

    [Tooltip("Optional -- cast origin (e.g. chest height). Defaults to this transform.")]
    [SerializeField] private Transform sensorOrigin;

    [Header("Timing")]
    [Tooltip("Max time to wait for a door before giving up and resuming anyway.")]
    [SerializeField] private float doorOpenTimeout = 4f;

    [Tooltip("Small pause after the door opens before the agent starts moving again.")]
    [SerializeField] private float resumeDelay = 0.1f;

    private NavMeshAgent agent;
    private Coroutine doorRoutine;

    public bool IsHandlingDoor => doorRoutine != null;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (sensorOrigin == null) sensorOrigin = transform;
    }

    private void Update()
    {
        if (IsHandlingDoor) return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        // Don't interfere while something else (Attack, WaitAtPatrolPoint, etc.)
        // has already deliberately stopped the agent.
        if (agent.isStopped) return;
        if (agent.pathPending) return;
        if (!agent.hasPath) return;

        TryDetectDoor();
    }

    private void TryDetectDoor()
    {
        Vector3 castDir = agent.desiredVelocity.sqrMagnitude > 0.01f
            ? agent.desiredVelocity.normalized
            : transform.forward;

        if (Physics.SphereCast(sensorOrigin.position, detectionRadius, castDir,
                out RaycastHit hit, detectionRange, doorLayer, QueryTriggerInteraction.Collide))
        {
            Debug.Log($"[EnemyDoorSensor] SphereCast hit '{hit.collider.name}' on layer {LayerMask.LayerToName(hit.collider.gameObject.layer)}", this);

            IDoorInteractable door = hit.collider.GetComponentInParent<IDoorInteractable>();
            if (door == null)
            {
                Debug.LogWarning($"[EnemyDoorSensor] '{hit.collider.name}' has no IDoorInteractable in its parent chain. Is EnemyDoorOpener on that GameObject or a parent of it?", this);
                return;
            }

            Debug.Log($"[EnemyDoorSensor] Found door. IsOpen={door.IsOpen}", this);

            if (!door.IsOpen)
            {
                doorRoutine = StartCoroutine(HandleDoor(door));
            }
        }
    }

    private IEnumerator HandleDoor(IDoorInteractable door)
    {
        Debug.Log("[EnemyDoorSensor] Stopping agent and calling door.Open()", this);
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        door.Open(gameObject);

        float elapsed = 0f;
        const float pollInterval = 0.1f;

        while (!door.IsOpen && elapsed < doorOpenTimeout)
        {
            elapsed += pollInterval;
            yield return new WaitForSeconds(pollInterval);
        }

        if (!door.IsOpen)
        {
            Debug.LogWarning($"[EnemyDoorSensor] Timed out after {doorOpenTimeout}s waiting for door.IsOpen to become true. door.IsMoving={door.IsMoving}", this);
        }
        else
        {
            Debug.Log("[EnemyDoorSensor] door.IsOpen == true, proceeding.", this);
        }

        while (door.IsMoving && elapsed < doorOpenTimeout)
        {
            elapsed += pollInterval;
            yield return new WaitForSeconds(pollInterval);
        }

        if (resumeDelay > 0f)
            yield return new WaitForSeconds(resumeDelay);

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }

        Debug.Log("[EnemyDoorSensor] Resuming agent.", this);
        doorRoutine = null;
    }

    private void OnDrawGizmosSelected()
    {
        Transform origin = sensorOrigin != null ? sensorOrigin : transform;
        Gizmos.color = IsHandlingDoor ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(origin.position + origin.forward * detectionRange, detectionRadius);
        Gizmos.DrawLine(origin.position, origin.position + origin.forward * detectionRange);
    }
}