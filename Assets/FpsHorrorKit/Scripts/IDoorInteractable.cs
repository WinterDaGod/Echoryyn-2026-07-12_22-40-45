using UnityEngine;

/// <summary>
/// Implemented by DragToOpenSystem so EnemyDoorOpener can trigger doors
/// programmatically (no mouse input) and query their state.
/// Deliberately outside any namespace so both FpsHorrorKit and your
/// top-level scripts (EnemyController, EnemyDoorOpener) can see it without
/// extra usings.
/// </summary>
public interface IDoorInteractable
{
    /// <summary>True once the door has swung open far enough for an NPC to pass.</summary>
    bool IsOpen { get; }

    /// <summary>True while the door is currently animating open (NPC-triggered).</summary>
    bool IsMoving { get; }

    /// <summary>Ask the door to open itself, no mouse input required.</summary>
    void Open(GameObject interactor);
}