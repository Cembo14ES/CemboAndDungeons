using Godot;
using System.Collections.Generic;

public partial class Character_Ranger : BasePlayerCharacter
{
	[ExportGroup("Main Attack")]
	[Export] public PackedScene main_Scene; /// La escena del ataque principal

	[Export] public float main_MaxChargeTime = 1; /// El tiempo de carga del ataque principal.
	[Export] public float main_MaxChargeDamageMultiplier = 2; /// El bonificador de dano de la carga del ataque.
	[Export] public float main_MaximunChargeForNoCharge = 15; /// Si el porcentaje de carga es menor a este valor, se realizara un ataque con carga minima.
	[Export] public float main_MinimunChargeForMaxCharge = 10; /// Si el porcentaje de carga es mayor a este porcentaje, se realizara un ataque con carga maxima.

	private BaseCharacter main_currentTarget;
	[Export] public Area3D main_VerticalDetectionArea3D; /// Un area que detecta al enemigo que se esta apuntando para dirigir la flecha verticalmente.
	[Export] public CollisionShape3D main_VerticalDetectionShape3D; /// Shape3D para main_VerticalDetectionArea3D.

	public Timer main_ChargeTimer = new Timer(); /// Timer para la carga del ataque principal.
	private float main_ChargeDamageAmount; /// La carga actual de el ataque principal.

	[ExportGroup("Skill Attack")]
	[Export] public PackedScene skill_Scene; /// La escena del la habilidad de ataque.
	[Export] public Area3D skill_RangeArea3D; /// El area 3D de deteccion de enemigos para la habilidad de ataque.
	[Export] public CollisionShape3D skill_RangeAreaShape3D; /// La forma de el area 3D de deteccion de enemigos para la habilidad de ataque.
	[Export] public float skill_AreaRadious = 8; ///El tamano de skill_RangeArea3D.
	[Export] public float skill_DelayBettewnArrows = 0.3f; /// Tiempo de espera entre cada ataque individual de la habilidad de ataque.
	[Export] public float skill_JumpForce; /// Fuerza del salto de la habilidad de ataque.
	private List<BaseCharacter> skill_AttackTargets = new List<BaseCharacter>(); /// Una lista que contiene todos los objetivos para la habilidad de ataque.
	private Timer skill_DelayBettewnArrowsTimer = new Timer(); /// Timer para el tiempo de espera entre cada ataque individual

	[ExportGroup("Movement Skill")]
	[Export] public PackedScene movement_Scene; /// La Escena (.tscn) de la habilidad de movimiento.
	[Export] public Area3D movement_GrappleEndArea3D; /// Cuando el gancho entra en este area 3D, el ataque se termina.
	[Export] public CollisionShape3D movement_GrappleEndAreaShape3D; /// Shape3D para movement_GrappleEndArea3D.
	private Attack_Ranger_MovementSkill movement_CurrentInstance; /// Instancia de la habilidad de movimiento.
	[Export] private float movement_dragSpeed = 20; /// Velocidad de arrastre del gancho.

	[ExportGroup("Ultimate")]
	[Export] public StatusEffect ultimate_Buff; /// Buff que se aplica cuando se activa la ulti.

	public CurrentAttackState currentAttackState = 0; /// Estado de ataque actual del personaje.
	public new enum CurrentAttackState { None = 0, NormalAttack = 1, SkillAttack = 2, movementSkill = 3, UltimateAttack = 4, ChargingNormalAttack = 5, MovementSkillClinged = 6, SkillAttackJumping = 7 }

	public override void _Ready()
	{
		base._Ready();

		Input.MouseMode = Input.MouseModeEnum.Hidden;

		SphereShape3D shape = (SphereShape3D)skill_RangeAreaShape3D.Shape;
		shape.Radius = skill_AreaRadious;

		SetupTimer(main_ChargeTimer, main_MaxChargeTime, true, false, () => main_ChargeDamageAmount = main_MaxChargeDamageMultiplier);

		SetupTimer(skill_DelayBettewnArrowsTimer, skill_DelayBettewnArrows, false, false, SkillAttackTimeout);
	}

	public override void _PhysicsProcess(double delta)
	{
		SetPointerArrow();

		Movement(GetMovementDirection(), stats.MovementSpeed, gravityStrength, delta);

		if (currentAttackState == CurrentAttackState.None && main_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_RegularAttack))
		{
			currentAttackState = CurrentAttackState.ChargingNormalAttack;
			main_ChargeTimer.Start();
		}

		if (currentAttackState == CurrentAttackState.ChargingNormalAttack && Input.IsActionJustReleased(InputActions.character_RegularAttack))
		{
			ReleaseRegularAttack();
		}

		if (currentAttackState == CurrentAttackState.None && skill_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_SkillAttack))
		{
			SkillAttack();
		}

		if (currentAttackState == CurrentAttackState.SkillAttackJumping)
		{
			if (Velocity.Y <= 0)
			{
				currentAttackState = CurrentAttackState.SkillAttack;

				SkillAttackTimeout();
				skill_DelayBettewnArrowsTimer.Start();
			}
		}

		if (currentAttackState == CurrentAttackState.None && movement_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_MovementSkill))
		{
			MovementSkill(this, CalculateMouseAimDirection(), Position);
		}
		if (currentAttackState == CurrentAttackState.None && ultimate_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_UltimateAttack))
		{
			UltimateAttack();
		}

		if (Input.IsActionPressed("spacebar_test") && IsOnFloor())
		{
			Velocity = new Vector3(Velocity.X, skill_JumpForce, Velocity.Z);
		}


	}

	protected override Vector3 GetMovementDirection()
	{
		return base.GetMovementDirection();
	}

	protected override void Movement(Vector3 direction, float speed, float a, double delta)
	{
		if (currentAttackState == CurrentAttackState.SkillAttack || currentAttackState == CurrentAttackState.movementSkill)
			base.Movement(Vector3.Zero, speed, 0, delta);
		else if (currentAttackState == CurrentAttackState.SkillAttackJumping)
			base.Movement(Vector3.Zero, speed, gravityStrength * 2f, delta);
		else if (currentAttackState == CurrentAttackState.MovementSkillClinged)
		{
			base.Movement(Position.DirectionTo(movement_CurrentInstance.Position), movement_dragSpeed, 0, delta);

			foreach (Area3D overlapingArea in movement_GrappleEndArea3D.GetOverlappingAreas())
			{
				if (overlapingArea.GetParent() == movement_CurrentInstance && movement_CurrentInstance.GetIsClinged() == true)
				{
					movement_CurrentInstance.EndAttack();
					movement_CurrentInstance = null;
					currentAttackState = CurrentAttackState.None;
				}
			}
		}
		else
			base.Movement(direction, speed, gravityStrength, delta);
	}

	public override void TakeDamage(float incomingDamage, Vector3 incomingAttackDirection)
	{
		base.TakeDamage(incomingDamage, incomingAttackDirection);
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

		if (main_Scene == null)
			GD.PushWarning($"{Name}: No tiene main_Scene asignado.");
		if (skill_Scene == null)
			GD.PushWarning($"{Name}: No tiene skill_Scene asignado.");
		if (skill_RangeArea3D == null)
			GD.PushWarning($"{Name}: No tiene skill_RangeArea asignado.");
		if (skill_RangeAreaShape3D == null)
			GD.PushWarning($"{Name}: No tiene skill_RangeAreaShape asignado.");
		if (movement_Scene == null)
			GD.PushWarning($"{Name}: No tiene movement_Scene asignado.");
		if (movement_GrappleEndArea3D == null)
			GD.PushWarning($"{Name}: No tiene movement_GrappleEndArea asignado.");
		if (movement_GrappleEndAreaShape3D == null)
			GD.PushWarning($"{Name}: No tiene movement_GrappleEndAreaShape3D asignado.");
		if (ultimate_Buff == null)
			GD.PushWarning($"{Name}: No tiene ultimateBuff asignado.");
	}

	protected void ReleaseRegularAttack()
	{
		currentAttackState = CurrentAttackState.NormalAttack; // Actualiza el estado del personaje.

		if (main_ChargeTimer.TimeLeft > main_MaxChargeTime - (main_MaxChargeTime / main_MaximunChargeForNoCharge)) // Si el ataque se carga menos de un 10%, realiza daño base.
		{
			GD.Print($"{Name} [Main Attack]: Carga del ataque es menor del {main_MaximunChargeForNoCharge}%, por lo que el daño sera el minimo.");
			main_ChargeDamageAmount = stats.Damage;
		}
		else if (main_ChargeTimer.TimeLeft < main_MaxChargeTime / main_MinimunChargeForMaxCharge) // Si el ataque se carga mas de un 90%, realiza daño maximo.
		{
			GD.Print($"{Name} [Main Attack]: Carga del ataque es mayor del {100 - main_MinimunChargeForMaxCharge}%, por lo que el daño sera el maximo.");
			main_ChargeDamageAmount = stats.Damage * main_MaxChargeDamageMultiplier;
		}
		else // Sino, calcula el daño promedio.
		{
			float chargePercent = (main_MaxChargeTime - (float)main_ChargeTimer.TimeLeft) / main_MaxChargeTime;
			main_ChargeDamageAmount = stats.Damage * (1 + (main_MaxChargeDamageMultiplier - 1) * chargePercent);
			GD.Print($"{Name} [Main Attack]: La carga del ataque es del {chargePercent}%, por lo que le daño base sera {main_ChargeDamageAmount}");
		}

		List<BaseCharacter> targets = new List<BaseCharacter>();

		foreach (Area3D area in main_VerticalDetectionArea3D.GetOverlappingAreas())
		{
			if (area.GetParent() is BaseCharacter target && target != this && target.damageTriggerArea3D == area)
			{
				targets.Add(target);
			}
		}

		BaseCharacter finalTargetEnemy = null;

		foreach (BaseCharacter target in targets)
		{
			if (finalTargetEnemy == null)
			{
				finalTargetEnemy = target;
			}
			else if (GlobalPosition.DistanceTo(target.GlobalPosition) < GlobalPosition.DistanceTo(finalTargetEnemy.GlobalPosition))
			{
				finalTargetEnemy = target;
			}
		}
		Vector3 targetDirection = CalculateMouseAimDirection();
		if (finalTargetEnemy != null)
		{
			targetDirection = finalTargetEnemy.GlobalPosition - GlobalPosition;
			targetDirection = targetDirection.Normalized();


		}


		// Inicializa la escena del ataque.
		Attack_Ranger_Main attack = main_Scene.Instantiate<Attack_Ranger_Main>();
		attack.Setup(this, new List<BaseCharacter>(), targetDirection, Position, main_ChargeDamageAmount);
		AddChild(attack);

		// Actualiza estados de Timer.
		main_CooldownEmpty = false;
		main_CooldownTimer.Start();
		main_ChargeTimer.Stop();

		currentAttackState = CurrentAttackState.None; // Actualiza el estado del personaje.
	}

	private void SetPointerArrow()
	{
		List<BaseCharacter> targets = new List<BaseCharacter>();

		foreach (Area3D area in main_VerticalDetectionArea3D.GetOverlappingAreas())
		{
			if (area.GetParent() is BaseCharacter target && target != this && target.damageTriggerArea3D == area)
			{
				targets.Add(target);
			}
		}

		if (targets.Count != 0)
		{
			BaseCharacter finalTargetEnemy = null;

			foreach (BaseCharacter target in targets)
			{
				if (finalTargetEnemy == null)
				{
					finalTargetEnemy = target;
				}
				else if (GlobalPosition.DistanceTo(target.GlobalPosition) < GlobalPosition.DistanceTo(finalTargetEnemy.GlobalPosition))
				{
					finalTargetEnemy = target;
				}
			}

			main_currentTarget = finalTargetEnemy;
		}
		else
		{
			main_currentTarget = null;
		}

		if (main_currentTarget == null)
		{
			float arrowAngle = Mathf.Atan2(CalculateMouseAimDirection().X, CalculateMouseAimDirection().Z) - Mathf.DegToRad(90);
			Pointer.Rotation = new Vector3(Pointer.Rotation.X, arrowAngle, Pointer.Rotation.Z);
			pointerArrowSprite.Rotation = new Vector3(Mathf.DegToRad(90), Mathf.DegToRad(90), Mathf.DegToRad(90));
		}
		else
		{
			float arrowAngle = Mathf.Atan2(CalculateMouseAimDirection().X, CalculateMouseAimDirection().Z) - Mathf.DegToRad(90);
			Pointer.Rotation = new Vector3(Pointer.Rotation.X, arrowAngle, Pointer.Rotation.Z);

			Vector3 direction = GlobalPosition.DirectionTo(main_currentTarget.GlobalPosition);

			float yeehaw = -Mathf.Atan2(direction.X, -direction.Z) ; // Pasa el angulo horizontal de los ejes X y Z a un solo eje Y, para guiñarlo sobre si mismo.

			pointerArrowSprite.GlobalRotation = new Vector3(direction.Y - Mathf.DegToRad(90), yeehaw, Mathf.DegToRad(90));

			//if (yeehaw >= 0)
			//{
			//	pointerArrowSprite.GlobalRotation = new Vector3(direction.Y, yeehaw, 0);
			//}
			//else
			//{
			//	pointerArrowSprite.GlobalRotation = new Vector3(direction.Y, -yeehaw, 0);
			//}





		}

	}

	private void SkillAttack()
	{
		skill_AttackTargets.Clear();
		GD.Print($"{Name} [Skill Attack]: Buscando objetivos");
		foreach (Area3D area in skill_RangeArea3D.GetOverlappingAreas())
		{
			if (area.GetParent() is BaseAttack) continue;   // Ignora otros ataques.
			if (area.GetParent() is not BaseCharacter target) continue; // Ignora todo lo que no sea personajes.
			if (target == this) continue; // Ignora el personaje que creo este ataque.
			if (!target.canBeDamaged) continue; //Ignora a los personajes que estan en un estado de invulnerabilidad.
			if (skill_AttackTargets.Contains(target)) continue; //Ignora los personajes que el ataque ya haya registrado.

			skill_AttackTargets.Add(target);
			currentAttackState = CurrentAttackState.SkillAttackJumping;
			GD.Print($"{Name} [Skill Attack]: Se ha encontrado objetivo: {target}");
		}

		if (skill_AttackTargets.Count != 0)
		{
			currentAttackState = CurrentAttackState.SkillAttackJumping;
			Velocity = new Vector3(Velocity.X, skill_JumpForce, Velocity.Z);
			GD.Print($"{Name} [Skill Attack]: Se han encontrado {skill_AttackTargets.Count} objetivos.");
		}
		else
		{
			currentAttackState = CurrentAttackState.None;
			GD.Print($"{Name} [Skill Attack]: No se han encotrado objetivos para el ataque.");
		}
	}

	/// <summary>
	/// La habilidad de ataque de Ranger realiza varios ataques en intervalos de delayBettewnArrows.
	/// Este metodo es llamado en cada intervalo, para crear un proyectil.
	/// </summary>
	private void SkillAttackTimeout()
	{
		GD.Print($"{Name} [Skill Attack]: Realizando ataque.");
		if (skill_AttackTargets.Count != 0) //Comprueba si quedan objetivos a los que atacar
		{
			BaseCharacter target = skill_AttackTargets[0];

			foreach (BaseCharacter targetCandidate in skill_AttackTargets)
			{
				if (Position.DistanceTo(targetCandidate.Position) < Position.DistanceTo(target.Position))
				{
					target = targetCandidate;
				}
			}

			if (target.canBeDamaged) //Ignora a los personajes que estan en un estado de invulnerabilidad.
			{
				SkillAttackArrow(this, target, Position);
			}
			skill_AttackTargets.Remove(target);
		}
		else //Termina el estado de la habilidad de ataque.
		{
			GD.Print($"{Name} [Skill Attack]: No hay mas objetivos para el ataque de habilidad. Finalizado.");
			skill_DelayBettewnArrowsTimer.Stop();
			currentAttackState = CurrentAttackState.None;
			skill_CooldownEmpty = false;
			skill_CooldownTimer.Start();
		}
	}

	protected void SkillAttackArrow(BaseCharacter owner, BaseCharacter target, Vector3 position)
	{
		Vector3 targetDirection = target.GlobalPosition - GlobalPosition;
		targetDirection = targetDirection.Normalized();

		List<BaseCharacter> targets = new List<BaseCharacter>();
		targets.Add(target);

		BaseAttack skillAttack = skill_Scene.Instantiate<BaseAttack>();
		skillAttack.Setup(owner, targets, targetDirection, position, stats.Damage);
		AddChild(skillAttack);
	}

	/// <summary>
	/// Realiza una habilidad de movimiento. Los hijos pueden sobreescribirlo.
	/// </summary>
	protected void MovementSkill(BaseCharacter owner, Vector3 directionAngle, Vector3 position)
	{
		currentAttackState = CurrentAttackState.movementSkill;
		Attack_Ranger_MovementSkill movementSkill = movement_Scene.Instantiate<Attack_Ranger_MovementSkill>();

		movement_CurrentInstance = movementSkill;

		movementSkill.Setup(owner, new List<BaseCharacter>(), directionAngle, position, stats.Damage);
		movementSkill.Signal_ResolveClingState += ResolveMovementSkill;
		AddChild(movementSkill);

		movement_CooldownEmpty = false;
		movement_CooldownTimer.Start();
	}

	private void ResolveMovementSkill(bool hasClinged)
	{
		if (hasClinged)
		{
			GD.Print($"{Name} [Movement Skill]: Attack has clinged");
			currentAttackState = CurrentAttackState.MovementSkillClinged;
		}
		else
		{
			GD.Print($"{Name} [Movement Skill]: Attack has not clinged");
			currentAttackState = CurrentAttackState.None;
		}
	}

	/// <summary>
	/// Realiza una ulti. Los hijos pueden sobreescribirlo.
	/// </summary>
	protected void UltimateAttack()
	{
		GD.Print($"{Name}: Ultimate skill has started");
		AddStatChange(ultimate_Buff);
	}
}
