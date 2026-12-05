using UnityEngine;

public sealed class KillStreakRewards : MonoBehaviour
{
    private GameplayManager manager;
    private int currentStreak;

    public void Initialize(GameplayManager gameplayManager)
    {
        manager = gameplayManager;
    }

    public void RecordElimination(Player player)
    {
        if (player == null)
        {
            currentStreak = 0;
            return;
        }

        currentStreak++;
        if (currentStreak == 3)
        {
            player.GrantArmor(20f);
            manager?.ShowControlTip("3-KILL STREAK  /  +20 ARMOR");
            manager?.PlayCombatAudio(GameplayAudioCue.Pickup);
        }
        else if (currentStreak == 5)
        {
            player.GrantHealth(25f);
            manager?.ShowControlTip("5-KILL STREAK  /  +25 HEALTH");
            manager?.PlayCombatAudio(GameplayAudioCue.Elimination);
        }
        else if (currentStreak == 8)
        {
            player.GrantArmor(40f);
            manager?.ShowControlTip("8-KILL STREAK  /  ARMOR RESTOCK");
            manager?.PlayCombatAudio(GameplayAudioCue.Elimination);
        }
    }
}
