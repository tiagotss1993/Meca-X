using System;
using UnityEngine;

/// <summary>
/// Porte de BossRNG.gd. Seed determinística que muda com a progressão (morte, chefes derrotados...),
/// para os padrões de ataque dos chefes serem repetíveis. Use X8BossRng.Rng.Next*/Range nos chefes.
/// </summary>
public static class X8BossRng
{
    public static System.Random Rng { get; private set; } = new System.Random(0);
    public static int Seed { get; private set; }

    public static event Action Updated;
    public static event Action<string, string> DecidedBossOrder;   // (boss, ordem "0123")

    public static void Initialize() => SetSeed(0);

    public static void SetSeed(int newSeed)
    {
        Seed = newSeed;
        Rng = new System.Random(Seed);
        Updated?.Invoke();
    }

    public static void ResetSeed() => SetSeed(Seed);
    public static void Increase(int amount) => SetSeed(Seed + amount);

    public static void StageVileDefeated() => Increase(17);          // também minibosses
    public static void AllGatewayBossesDefeated() => Increase(1000);
    public static void PlayerDied() => Increase(1);
    public static void PassedThroughStageSelect() => Increase(20);

    public static void DecidedAttackOrder(string boss, int[] order)
    {
        DecidedBossOrder?.Invoke(boss, string.Concat(order));
    }

    public static void BossDefeated(string bossName)
    {
        int inc = 0;
        switch (bossName)
        {
            case "Sunflower": inc = 100; break;
            case "Antonion": inc = 200; break;
            case "Mantis": inc = 300; break;
            case "Manowar": inc = 400; break;
            case "Panda": inc = 500; break;
            case "Trilobyte": inc = 600; break;
            case "Yeti": inc = 700; break;
            case "Rooster": inc = 800; break;
        }
        Increase(inc);
    }

    // Helpers equivalentes ao RandomNumberGenerator do Godot
    public static int RangeInt(int minInclusive, int maxInclusive) => Rng.Next(minInclusive, maxInclusive + 1);
    public static float RangeFloat(float min, float max) => min + (float)Rng.NextDouble() * (max - min);
}
