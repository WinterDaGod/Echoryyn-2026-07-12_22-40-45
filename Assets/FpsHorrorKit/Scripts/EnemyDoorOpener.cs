using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Lives on the DOOR object, alongside DragToOpenSystem. Handles opening the
// door for AI, auto-closing after a delay, and toggling the NavMeshObstacle
// so the NavMesh isn't permanently blocked while the door is open.
public class EnemyDoorOpener : MonoBehaviour, IDoorInteractable
{
    [Header("Door")]
    [SerializeField] private Transform door;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float openSpeed = 180f;
    [SerializeField] private float closeDelay = 2f;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private NavMeshObstacle obstacle;
    private bool isOpen;
    private bool isBusy;

    // IDoorInteractable -- lets EnemyDoorSensor (on the enemy) query/trigger this door.
    public bool IsOpen => isOpen;
    public bool IsMoving => isBusy;

    private void Awake()
    {
        if (door == null)
            door = transform;
        closedRotation = door.localRotation;
        openRotation = Quaternion.Euler(
            door.localEulerAngles.x,
            door.localEulerAngles.y + openAngle,
            door.localEulerAngles.z);
        obstacle = GetComponent<NavMeshObstacle>();

        if (Quaternion.Angle(closedRotation, openRotation) < 0.5f)
        {
            Debug.LogWarning($"[EnemyDoorOpener] '{name}' openRotation is nearly identical to closedRotation (openAngle={openAngle}). The door will report IsOpen=true instantly without visibly moving. Check the Open Angle field in the Inspector.", this);
        }
    }

    public void OpenForEnemy()
    {
        if (isBusy || isOpen)
        {
            Debug.Log($"[EnemyDoorOpener] OpenForEnemy() ignored on '{name}' -- isBusy={isBusy}, isOpen={isOpen}", this);
            return;
        }
        Debug.Log($"[EnemyDoorOpener] OpenForEnemy() starting on '{name}'", this);
        StartCoroutine(OpenRoutine());
    }

    // IDoorInteractable.Open -- same thing, named to match the interface so
    // EnemyDoorSensor can call it without knowing this is specifically a
    // door with a delayed auto-close.
    public void Open(GameObject interactor)
    {
        Debug.Log($"[EnemyDoorOpener] Open() called by '{interactor.name}' on door '{name}'", this);
        OpenForEnemy();
    }

    IEnumerator OpenRoutine()
    {
        isBusy = true;
        if (obstacle != null)
        {
            obstacle.enabled = false;
        }
        else
        {
            Debug.LogWarning($"[EnemyDoorOpener] No NavMeshObstacle found on '{name}' -- that's OK for opening, but the NavMesh won't reflect the open door.", this);
        }

        Debug.Log($"[EnemyDoorOpener] Rotating '{door.name}' from {door.localRotation.eulerAngles} toward {openRotation.eulerAngles}", this);

        while (Quaternion.Angle(door.localRotation, openRotation) > 0.5f)
        {
            door.localRotation = Quaternion.RotateTowards(
                door.localRotation,
                openRotation,
                openSpeed * Time.deltaTime);
            yield return null;
        }
        isOpen = true;
        isBusy = false;
        Debug.Log($"[EnemyDoorOpener] '{name}' finished opening. isOpen=true", this);

        yield return new WaitForSeconds(closeDelay);

        isBusy = true;
        while (Quaternion.Angle(door.localRotation, closedRotation) > 0.5f)
        {
            door.localRotation = Quaternion.RotateTowards(
                door.localRotation,
                closedRotation,
                openSpeed * Time.deltaTime);
            yield return null;
        }
        if (obstacle != null)
            obstacle.enabled = true;
        isOpen = false;
        isBusy = false;
    }
}