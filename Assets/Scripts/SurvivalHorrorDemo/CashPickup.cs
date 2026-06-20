using UnityEngine;

// A stash of cash. Interact (E) to add its value to the player's wallet, then it's gone.
// Used for the "test stash" that funds every store purchase. Placeholder cube.
// INSPECTOR: put on a cube; set amount.
namespace SurvivalHorrorDemo
{
    public class CashPickup : MonoBehaviour, IInteractable
    {
        public int amount = 2000;

        public string GetPrompt() => $"Take cash ({amount})";

        public void Interact(GameObject interactor)
        {
            var w = interactor.GetComponentInParent<PlayerWallet>()
                 ?? FindFirstObjectByType<PlayerWallet>();
            if (w != null) w.AddMoney(amount);
            else SimpleTextUI.Instance?.ShowMessage("No wallet found.", 2f);

            SimpleTextUI.Instance?.ShowMessage($"You grab a stash of {amount} rubles.", 2.5f);
            Destroy(gameObject);
        }
    }
}
