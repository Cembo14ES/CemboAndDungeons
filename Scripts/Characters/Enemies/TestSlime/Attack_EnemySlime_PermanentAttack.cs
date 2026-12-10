using Godot;
using System;

public partial class Attack_EnemySlime_PermanentAttack : BaseAttack
{
    [Export] public Effect_Poison poisonEffect; /// Dano de veneno que se aplica cuando dana al jugador.
    
    protected override void HurtTarget(BaseCharacter target, float damage, Vector3 attackDirection, float armorPenetration)
    {
        target.TakeDamage(damage, attackDirection, armorPenetration);

        target.AddEffect(poisonEffect);
    }
}