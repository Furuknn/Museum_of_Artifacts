using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class WeaponBase : MonoBehaviour, IWeapon
{
    public abstract void MainAttack();
    public abstract void SecondaryAttack();
    public abstract void UltimateAttack();

    /// <summary>True while the ability runs, before its cooldown has started. The HUD must not show it as ready then.</summary>
    public virtual bool IsSecondaryInUse => false;
    public virtual bool IsUltimateInUse => false;
}
