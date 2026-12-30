using System;

/// <summary>Raised by everything the player can damage. The crosshair shows it as a hit.</summary>
public static class CombatEvents
{
    public static event Action EnemyHit;

    public static void RaiseEnemyHit() => EnemyHit?.Invoke();
}
