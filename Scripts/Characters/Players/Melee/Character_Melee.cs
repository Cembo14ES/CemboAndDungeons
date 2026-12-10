using Godot;
using System.Collections.Generic;

public partial class Character_Melee : BasePlayerCharacter
{

	[ExportGroup("Main Attack")]
	[Export] public PackedScene main_AttackScene1; /// La Escena (.tscn) del ataque Normal.
	[Export] public float main_ComboResetTime = 1.6f; /// Tiempo que tiene que pasar para reiniciar el combo del ataque principal (en Segundos).
	private Timer main_ComboResetTimer = new Timer(); /// Timer para main_ComboResetTime. Cuando se termina, el combo se reinicia.
	private const int main_ComboLength = 4; /// Nº de golpes del combo; después vuelve al 1º.
	public int main_ComboIndex = 0; /// Estado actual del combo del ataque principal (0 = no esta atacando, 1 = 1º, 2 = 2º, 3 = 3º, 4 = 4º).


	[ExportGroup("Skill Attack")]
	[Export] public PackedScene skill_AttackScene; /// La Escena (.tscn) de la habilidad de ataque.
	[Export] public StatusEffect skill_MovementDebuff; /// El debuff de velocidad que obtiene le personaje al usar la habilidad.


	[ExportGroup("Movement Skill")]
	[Export] private float movement_DashDuration = 0.2f; /// Duracion de el Dash (En segundos).
	[Export] private float movement_DashSpeed = 4f; /// Velocidad del Dash.
	private Timer movement_DashDurationTimer = new Timer(); /// Timer para movement_DashDuration.
	private Vector3 movement_DashDirection = Vector3.Zero; /// La direccion en la que apunta el Dash.


	[ExportGroup("Ultimate")]
	[Export] public StatusEffect ultimate_Buff; ///Buff que se aplica cuando se activa la ulti.

	public CurrentAttackState currentAttackState = 0; /// Estado de ataque actual del personaje.
	public new enum CurrentAttackState { None = 0, NormalAttack = 1, SkillAttack = 2, movementSkill = 3, UltimateAttack = 4 }

	public override void _Ready()
	{
		base._Ready();		
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);

		Vector3 mouseAim = CalculateMouseAimDirection();
		pointerArrowSprite.Rotation = new Vector3(0, Mathf.Atan2(mouseAim.X, mouseAim.Z) - Mathf.DegToRad(90), 0);

		if (currentAttackState == CurrentAttackState.None && main_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_RegularAttack))
		{
			RegularAttack(this, mouseAim, Position);
		}
		if (currentAttackState == CurrentAttackState.None && skill_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_SkillAttack))
		{
			SkillAttack(this, mouseAim, Position);
		}	
		if (currentAttackState == CurrentAttackState.None && movement_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_MovementSkill))
		{
			StartDash();
		}
		if (currentAttackState == CurrentAttackState.None && ultimate_CooldownEmpty && Input.IsActionJustPressed(InputActions.character_UltimateAttack))
		{
			UltimateAttack();
		}
	}

	protected override Vector3 GetMovementDirection()
	{
		if (currentAttackState == CurrentAttackState.movementSkill)
			return movement_DashDirection * movement_DashSpeed;   // Dirección de movimiento fija, ignora el input.

		if (currentAttackState == CurrentAttackState.NormalAttack)
			return Vector3.Zero; // No se puede mover mientras se está atacando.

		return base.GetMovementDirection();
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

		SetupTimer(main_ComboResetTimer, main_ComboResetTime, true, false, () => main_ComboIndex = 0);

		SetupTimer(movement_DashDurationTimer, movement_DashDuration, true, false, onDashTimeout);
	}

	protected override void OnCollided(Node collider)
	{
		base.OnCollided(collider);
	}

	protected override void CheckExportedValues()
	{
		base.CheckExportedValues();

		if (main_AttackScene1 == null)
			GD.PushWarning($"{Name}: No tiene Regular Attack asignado.");
		if (skill_AttackScene == null)
			GD.PushWarning($"{Name}: No tiene Skill Attack asignado.");
		if (skill_MovementDebuff == null)
			GD.PushWarning($"{Name}: No tiene skill_MovementDebuff asignado.");
		if (ultimate_Buff == null)
			GD.PushWarning($"{Name}: No tiene ultimate_Buff asignado.");			
	}

	/// <summary>
	/// Ataque normal en combo: el 3er y 4º golpe hacen más daño.
	/// </summary>
	protected void RegularAttack(BaseCharacter owner, Vector3 direction, Vector3 position)
	{
		GD.Print($"{Name}: Realizando ataque principal. Combo ${main_ComboIndex}");

		Attack_Melee_Basic attack = main_AttackScene1.Instantiate<Attack_Melee_Basic>();
		attack.Setup(owner, new List<BaseCharacter>(), direction, position, stats.Damage);

		if (main_ComboIndex == 2)   // 3er y 4º golpe (índices 2 y 3)
		{
			attack.stats.AttackMultiplier *= 1.2f; //Esto pasaria al multiplicador de dano del ataque 3
		}
		else if (main_ComboIndex == 3)
		{
			attack.stats.AttackMultiplier *= 1.5f; //Esto pasaria al multiplicador de dano del ataque 4
		}
		else
		{
			attack.stats.AttackMultiplier *= 1f;
		}
		attack.Signal_ReturnToNormalityBasic += () => currentAttackState = CurrentAttackState.None; // restaura la velocidad del jugador cuando termina el ataque
		AddChild(attack);

		main_CooldownEmpty = false;
		main_CooldownTimer.Start();

		main_ComboIndex = (main_ComboIndex + 1) % main_ComboLength;
		main_ComboResetTimer.Start();
		currentAttackState = CurrentAttackState.NormalAttack;
	}

	protected void SkillAttack(BaseCharacter owner, Vector3 direction, Vector3 position)
	{
		GD.Print($"{Name}: Realizando habilidad de ataque.");
		AddStatusEffect(skill_MovementDebuff);

		Attack_Melee_Skill skill = skill_AttackScene.Instantiate<Attack_Melee_Skill>();
		skill.Setup(owner, new List<BaseCharacter>(), direction, position, stats.Damage);
		skill.Signal_ReturnToNormality += onSkillAttackTimeout; // restaura la velocidad del jugador cuando termina el ataque
		AddChild(skill);

		skill_CooldownEmpty = false;
		currentAttackState = CurrentAttackState.SkillAttack;
	}

	protected void UltimateAttack()
	{
		GD.Print($"{Name}: Ultimate skill has started");

		currentAttackState = CurrentAttackState.UltimateAttack;

		AddStatusEffect(ultimate_Buff);

		ultimate_CooldownEmpty = false;
		ultimate_CooldownTimer.Start();

		currentAttackState = CurrentAttackState.None;
	}

	private void StartDash()
	{
		GD.Print($"{Name}: Realizando Dash");
		// Dirección: la tecla que se está pulsando; si estás quieto, la última dirección en la que te moviste.
		Vector3 dir = base.GetMovementDirection();
		if (dir == Vector3.Zero)
			dir = lastMovingDirection.Normalized();

		if (dir == Vector3.Zero)
			return; // Nunca se ha movido: no hay dirección, no hace dash.

		currentAttackState = CurrentAttackState.movementSkill;

		SetInvulnerable(true);
		movement_DashDirection = dir.Normalized();

		movement_CooldownEmpty = false;
		movement_DashDurationTimer.Start();
	}

	private void onDashTimeout()
	{
		GD.Print($"{Name}: Dash Finalizado.");
		currentAttackState = CurrentAttackState.None;
		SetInvulnerable(false);
		movement_CooldownTimer.Start();
	}
	private void onSkillAttackTimeout()
	{
		GD.Print($"{Name}: Habilidad de ataque Finalizado.");
		RemoveStatusEffect(skill_MovementDebuff);
		currentAttackState = CurrentAttackState.None;
		skill_CooldownTimer.Start();
	}

	protected void SetInvulnerable(bool value) => canBeDamaged = value;
}