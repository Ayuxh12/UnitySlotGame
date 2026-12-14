using System.Collections.Generic;
using System.Security.Cryptography;

public struct SpinOutcome
{
    public SymbolInfo[] symbols;
    public int winAmount;
    public int awardedFreeSpins;
    public bool isJackpot;

    public bool IsWin => winAmount > 0 || awardedFreeSpins > 0;
}

public class SlotMath
{
    private readonly List<SymbolInfo> symbolPool;
    private readonly int totalWeight;

    public SlotMath(List<SymbolInfo> symbols)
    {
        symbolPool = symbols;
        totalWeight = 0;
        for (int i = 0; i < symbolPool.Count; i++)
            totalWeight += symbolPool[i].weight;
    }

    // Uses cryptographic RNG so outcomes aren't predictable from frame timing
    public SymbolInfo PickRandomSymbol()
    {
        int roll = RandomNumberGenerator.GetInt32(totalWeight);
        int cumulative = 0;

        for (int i = 0; i < symbolPool.Count; i++)
        {
            cumulative += symbolPool[i].weight;
            if (roll < cumulative)
                return symbolPool[i];
        }

        return symbolPool[symbolPool.Count - 1];
    }

    public SpinOutcome GenerateSpin(int reelCount, int betAmount, int payoutMultiplier = 1)
    {
        SymbolInfo[] picked = new SymbolInfo[reelCount];
        for (int i = 0; i < reelCount; i++)
            picked[i] = PickRandomSymbol();

        return Evaluate(picked, betAmount, payoutMultiplier);
    }

    // Evaluates whether all reels landed on the same symbol and calculates payouts/bonuses
    public SpinOutcome Evaluate(SymbolInfo[] landed, int betAmount, int payoutMultiplier = 1)
    {
        SpinOutcome result = new SpinOutcome { symbols = landed };

        if (landed == null || landed.Length == 0)
            return result;

        SymbolInfo first = landed[0];
        for (int i = 1; i < landed.Length; i++)
        {
            if (landed[i].id != first.id)
                return result;
        }

        result.winAmount = betAmount * first.payoutMultiplier * payoutMultiplier;
        result.isJackpot = first.payoutMultiplier >= 50;

        if (first.triggersFreeSpins)
            result.awardedFreeSpins = 3;

        return result;
    }
}
