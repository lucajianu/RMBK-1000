using UnityEngine;

// Player money/credits. Earned from kills (EnemyBase.killReward) and spent at the supply
// terminal. INSPECTOR: attach to the Player.
namespace SurvivalHorrorDemo
{
    public class PlayerWallet : MonoBehaviour
    {
        public int money = 0;

        public void AddMoney(int amount)
        {
            if (amount <= 0) return;
            money += amount;
            SimpleTextUI.Instance?.ShowMessage($"+{amount} rubles   (total: {money})", 1.5f);
        }

        // Returns false (and spends nothing) if there isn't enough.
        public bool TrySpend(int amount)
        {
            if (money < amount) return false;
            money -= amount;
            return true;
        }
    }
}
