using Godot;
using System;

public partial class Attack_Ranger_Main : BaseAttack
{
	public override void _PhysicsProcess(double delta)
	{
        Velocity = attackDirectionAngle * stats.ProjectileSpeed;
        MoveAndSlide();
	}

    protected override void OnAreaEntered(Area3D area)
    {
        if (area.GetParent() is BaseCharacter target && target.damageTriggerArea3D == area && target != ownerCharacter) //Comprueba que el objetivo sea la hitbox de otro personaje.
            if (attackTargets.Contains(target) || attackTargets.Count == 0){ //Comprueba que el personaje se aun objetivo.
                target.TakeDamage(stats.FinalDamage, attackDirectionAngle); 
                EndAttack(); 
            }
    }
}
