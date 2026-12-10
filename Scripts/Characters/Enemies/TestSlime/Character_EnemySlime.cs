using Godot;
using System;
using System.Collections.Generic;

public partial class Character_EnemySlime : BaseCharacter
{
	[Export] public PackedScene RegularAttackScene; /// La Escena (.tscn) del ataque del enemigo (hitbox de contacto).
	[Export] public Node3D Target; /// El objetivo que el Slime persigue.

	public override void _Ready()
	{
		base._Ready();

		// Inicializa el ataque en el centro del enemigo
		BaseAttack attack = RegularAttackScene.Instantiate<BaseAttack>();
		attack.Setup(this, new List<BaseCharacter>(), Vector3.Zero, Position, stats.Damage);
		AddChild(attack);
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);
	}

	protected override Vector3 GetMovementDirection()
	{
		if (!IsInstanceValid(Target))
		{
			Target = null;
			return Vector3.Zero;
		}
		Vector3 toTarget = Target.GlobalPosition - GlobalPosition;
		toTarget.Y = 0;
		return toTarget.Normalized();
	}

	protected override void Movement(Vector3 direction, float horizontalSpeed, float verticalSpeed, double delta)
	{
		base.Movement(direction, horizontalSpeed, verticalSpeed, delta);
	}

	public override void TakeDamage(float incomingDamage, Vector3 incomingAttackDirection, float defensePiercePercent)
	{
		base.TakeDamage(incomingDamage, incomingAttackDirection, defensePiercePercent);
	}

	protected override void CharacterDies()
	{
		base.CharacterDies();
	}

	protected override void SetupTimers()
	{
		base.SetupTimers();
	}

	protected override void OnCollided(Node collider)
	{
		base.OnCollided(collider);
	}

	protected override void CheckExportedValues()
	{
		base.CheckExportedValues();

		if (RegularAttackScene == null)
			GD.PushWarning($"{Name}: No tiene RegularAttackScene asignado.");

		if (Target == null)
			GD.PushWarning($"{Name}: No tiene Target asignado.");
	}

	protected override void CheckStatsValues()
	{
		if (stats.MaxHealth < 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de MaxHealth es menor a 0.");
			stats.MaxHealth = 10;
		}
		if (stats.Damage <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de Damage es menor o igual a 0.");
			stats.Damage = 0.1f;
		}
		if (stats.Defense < 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de Defense es menor a 0.");
			stats.Defense = 0;
		}

		if (stats.MovementSpeedAcceleration <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de MovementSpeedAcceleration es igual o menor a 0.");
			stats.MovementSpeedAcceleration = 0.1f;
		}
		if (stats.MovementSpeedDecceleration <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de MovementSpeedDecceleration es igual o menor a 0.");
			stats.MovementSpeedAcceleration = 0.1f;
		}
		if (stats.RegularAttackCooldown <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de RegularAttackCooldown es menor o igual a 0.");
			stats.RegularAttackCooldown = 0.1f;
		}
		if (stats.SkillAttackCooldown <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de SkillAttackCooldown es menor o igual a 0.");
			stats.SkillAttackCooldown = 0.1f;
		}
		if (stats.MovementSkillCooldown <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de movementSkillCooldown es menor o igual a 0.");
			stats.MovementSkillCooldown = 0.1f;
		}
		if (stats.UltimateAttackCooldown <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de UltimateAttackCooldown es menor o igual a 0.");
			stats.UltimateAttackCooldown = 0.1f;
		}
		if (stats.InvulnerabilityTime <= 0)
		{
			GD.PushWarning($"{Name} Stats: El valor de InvulnerabilityTime es menor o igual a 0.");
			stats.InvulnerabilityTime = 0.1f;
		}
	}
}