// Attach to any world object the player can interact with (press E).
// Implement this interface on MonoBehaviours like doors, pickups, notes, keypads, etc.
namespace SurvivalHorrorDemo
{
    public interface IInteractable
    {
        // Text shown in the interaction prompt HUD.
        string GetPrompt();

        // Called when the player presses E on this object.
        void Interact(UnityEngine.GameObject interactor);
    }
}
