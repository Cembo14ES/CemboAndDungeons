using Godot;
using System;
using System.Reflection.Metadata.Ecma335;

public partial class Attack_Ranger_MovementSkill : BaseAttack
{
	[Signal] public delegate void Signal_ResolveClingStateEventHandler(bool clinged);
	[Export] public float stats_MaxDistance = 10;
	private bool isClinged = false;
	public bool GetIsClinged() => isClinged;

	public override void _PhysicsProcess(double delta)
	{
		if (Position.DistanceTo(attackSpawnPosition) >= stats_MaxDistance)
		{
			GD.Print($"[Movement Skill]: Attack has reached maximun distnace of {stats_MaxDistance}.");
			EmitSignal(SignalName.Signal_ResolveClingState, isClinged);
			EndAttack();
		}

		if (!isClinged)
		{
			foreach (Node3D body in attackHitboxArea3D.GetOverlappingBodies())
			{
				if (body.GetParent() is not StaticBody3D staticBody) continue; // Ignora todo lo que no sea collisiones.
				if (staticBody.CollisionLayer == 1) //Solo interactua con collisiones tipo "World".
				{
					ClingToTarget();
				}
			}

			float rotation = Mathf.Atan2(attackDirectionAngle.X, -attackDirectionAngle.Z) + Mathf.DegToRad(90);

			Vector2 velocity = -Vector2.FromAngle(rotation);
			Velocity = new Vector3(velocity.X, 0, velocity.Y) * stats.ProjectileSpeed;
			MoveAndSlide();
		}
	}

	protected override void OnAreaEntered(Area3D area)
	{
		if (area.GetParent() is BaseCharacter target && target.damageTriggerArea3D == area && target != ownerCharacter) //Comprueba que el objetivo sea la hitbox de otro personaje.
			if (attackTargets.Contains(target) || attackTargets.Count == 0)
			{ //Comprueba que el personaje se aun objetivo.
				//target.TakeDamage(stats.FinalDamage, attackDirectionAngle);
				ClingToTarget();
			}
	}

    protected override void OnBodyEntered(Node3D body)
    {
		if(body is StaticBody3D staticBody3D && staticBody3D.CollisionMask == 1)
		{
			ClingToTarget();
		}
        
    }


	private void ClingToTarget()
	{
		isClinged = true;
		EmitSignal(SignalName.Signal_ResolveClingState, isClinged);
	}

	public override void EndAttack()
    {
		EmitSignal(SignalName.Signal_ResolveClingState, false);
        QueueFree();
    }
}
