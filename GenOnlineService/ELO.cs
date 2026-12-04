/*
**    GeneralsOnline Game Services - Backend Services for Command & Conquer Generals Online: Zero Hour
**    Copyright (C) 2025  GeneralsOnline Development Team
**
**    This program is free software: you can redistribute it and/or modify
**    it under the terms of the GNU Affero General Public License as
**    published by the Free Software Foundation, either version 3 of the
**    License, or (at your option) any later version.
**
**    This program is distributed in the hope that it will be useful,
**    but WITHOUT ANY WARRANTY; without even the implied warranty of
**    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
**    GNU Affero General Public License for more details.
**
**    You should have received a copy of the GNU Affero General Public License
**    along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/
using GenOnlineService;

public static class EloConfig
{
    public static int BaseRating { get; } = 1000;
    public static int KFactor { get; } = 30;

    public static int EloExpansionValue_Standard = 50;
	public static int EloExpansionValue_HighELO = 150;
	public static int SecondsBetweenEloExpansionsInMatchmaking = 10;

    public static int HighEloThreshold = 2000;
}

public class EloData
{
    public int Rating { get; set; } = 1000;
    public int NumMatches { get; set; } = 0;
    public int MonthlyRating { get; set; } = 1000;

    public EloData(int rating, int numMatches)
    {
        Rating = rating;
        NumMatches = numMatches;
    }

    public EloData(int rating, int monthlyRating, int numMatches)
    {
        Rating = rating;
        MonthlyRating = monthlyRating;
        NumMatches = numMatches;
    }
}

public static class Elo
{
    public static double ExpectedScore(int ra, int rb)
    {
        // E_A = 1 / (1 + 10^((R_B - R_A)/400))
        return 1.0 / (1.0 + Math.Pow(10.0, (rb - ra) / 400.0));
    }

    // Both players share the larger K, and each side is scored by its own win flag
    public static void ApplyResult(EloData playerDataA, EloData playerDataB, bool aWon, bool bWon)
    {
        int k = Math.Max(MatchK(playerDataA.NumMatches), MatchK(playerDataB.NumMatches));
        double ea = ExpectedScore(playerDataA.Rating, playerDataB.Rating);
        int changeA = (int)Math.Round(k * ((aWon ? 1.0 : 0.0) - ea), MidpointRounding.AwayFromZero);
        int changeB = (int)Math.Round(k * ((bWon ? 1.0 : 0.0) - (1.0 - ea)), MidpointRounding.AwayFromZero);
        playerDataA.Rating += changeA;
        playerDataB.Rating += changeB;
    }

    public static bool IsOneVsOne(IReadOnlyList<MatchdataMemberModel> players)
        => players.Count == 2 && (players[0].team == -1 || players[0].team != players[1].team);

    private static int MatchK(int games) => games < 20 ? (int)(EloConfig.KFactor * 1.34) : EloConfig.KFactor;
}
