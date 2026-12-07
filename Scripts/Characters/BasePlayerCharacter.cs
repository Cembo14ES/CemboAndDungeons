using System.Collections.Generic;
using Godot;

/// <summary>
/// Clase base para todo personaje jugable. Anade unos metodos y variables que todos los personajes jugables usan.
/// </summary>
public partial class BasePlayerCharacter : BaseCharacter
{
	[ExportGroup("Misc")]
	[Export] public Camera3D camera;
	[Export] public Node3D Pointer;
	[Export] public Sprite3D pointerArrowSprite;
	protected enum CurrentAttackState { None = 0, NormalAttack = 1, SkillAttack = 2, movementSkill = 3, UltimateAttack = 4 } //Enum para manejo de estados del personaje. Los hijos pueden anadir mas estados.

	public bool main_CooldownEmpty { get; protected set; } = true; // Booleano que determina si el personaje puede atacar.
	public bool skill_CooldownEmpty { get; protected set; } = true; // Booleano que determina si el personaje puede usar la habilidad de ataque.
	public bool movement_CooldownEmpty { get; protected set; } = true; // Booleano que determina si el personaje puede usar la habilidad de movimiento.
	public bool ultimate_CooldownEmpty { get; protected set; } = true; // Booleano que determina si el personaje puede usar la ulti.

	public Timer main_CooldownTimer = new Timer(); //Timer para el cooldown del ataque.
	public Timer skill_CooldownTimer = new Timer(); //Timer para el cooldown de la habilidad de ataque.
	public Timer movement_CooldownTimer = new Timer(); //Timer para el cooldown de la habilidad de movimiento.
	public Timer ultimate_CooldownTimer = new Timer(); //Timer para el cooldown de la ulti.

	/// <summary>
	/// Obtiene la direccion de movimiento mediante el Input del jugador.
	/// </summary>
	protected override Vector3 GetMovementDirection()
	{
		Vector2 input = Input.GetVector(InputActions.character_Right, InputActions.character_Left, InputActions.character_Down, InputActions.character_Up);
		return (Transform.Basis * new Vector3(input.X, 0, input.Y)).Normalized();
	}

	protected override void SetupTimers()
	{
		base.SetupTimers();

		SetupTimer(main_CooldownTimer, stats.RegularAttackCooldown, true, false, () => main_CooldownEmpty = true);

		SetupTimer(skill_CooldownTimer, stats.SkillAttackCooldown, true, false, () => skill_CooldownEmpty = true);

		SetupTimer(movement_CooldownTimer, stats.MovementSkillCooldown, true, false, () => movement_CooldownEmpty = true);

		SetupTimer(ultimate_CooldownTimer, stats.UltimateAttackCooldown, true, false, () => ultimate_CooldownEmpty = true);
	}

	/// <summary>
	/// Anade mas campos a comprobar.
	/// </summary>
	protected override void CheckExportedValues()
	{
		base.CheckExportedValues();

		if (camera == null)
			GD.PushWarning($"{Name}: No tiene Camera3D asignado.");
		if (pointerArrowSprite == null)
			GD.PushWarning($"{Name}: No tiene PointerArrow asignado.");
	}

	/// <summary>
	/// Calcula la direcion que el mouse esta apuntando.
	/// </summary>
	protected Vector3 CalculateMouseAimDirection()
	{
		Vector2 mousePos = GetViewport().GetMousePosition();
		Plane plane = new Plane(Vector3.Up, GlobalPosition.Y);

		Vector3? intersection = plane.IntersectsRay(camera.ProjectRayOrigin(mousePos), camera.ProjectRayNormal(mousePos));

		if (!intersection.HasValue)
			return Vector3.Zero;

		Vector3 direction = (intersection.Value - GlobalPosition).Normalized();

		return direction;
	}
}