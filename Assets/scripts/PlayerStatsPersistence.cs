using UnityEngine;

public static class PlayerStatsPersistence
{
    private const string MatchesKey = "DarkOpsMax.Matches";
    private const string WinsKey = "DarkOpsMax.Wins";
    private const string CareerEliminationsKey = "DarkOpsMax.CareerEliminations";
    private const string BestEliminationsKey = "DarkOpsMax.BestEliminations";
    private const string BestSurvivalSecondsKey = "DarkOpsMax.BestSurvivalSeconds";
    private const string LastMatchSummaryKey = "DarkOpsMax.LastMatchSummary";

    public static int Matches => PlayerPrefs.GetInt(MatchesKey, 0);
    public static int Wins => PlayerPrefs.GetInt(WinsKey, 0);
    public static int CareerEliminations => PlayerPrefs.GetInt(CareerEliminationsKey, 0);
    public static int BestEliminations => PlayerPrefs.GetInt(BestEliminationsKey, 0);
    public static float BestSurvivalSeconds => PlayerPrefs.GetFloat(BestSurvivalSecondsKey, 0f);
    public static string LastMatchSummary => PlayerPrefs.GetString(LastMatchSummaryKey, "NO RECENT MATCH DATA");

    public static void RecordMatch(Player player, bool victory, float survivalSeconds)
    {
        if (player == null)
        {
            return;
        }

        PlayerPrefs.SetInt(MatchesKey, Matches + 1);
        PlayerPrefs.SetInt(WinsKey, Wins + (victory ? 1 : 0));
        PlayerPrefs.SetInt(CareerEliminationsKey, CareerEliminations + player.Eliminations);
        PlayerPrefs.SetInt(BestEliminationsKey, Mathf.Max(BestEliminations, player.Eliminations));
        PlayerPrefs.SetFloat(BestSurvivalSecondsKey, Mathf.Max(BestSurvivalSeconds, survivalSeconds));
        PlayerPrefs.SetString(
            LastMatchSummaryKey,
            string.Format(
                "{0}  /  {1} ELIMS  /  {2:0} DAMAGE  /  {3:0}:{4:00}",
                victory ? "VICTORY" : "DEFEAT",
                player.Eliminations,
                player.DamageDealt,
                Mathf.FloorToInt(survivalSeconds / 60f),
                Mathf.FloorToInt(survivalSeconds % 60f)));
        PlayerPrefs.Save();
    }
}
