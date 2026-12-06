using Godot;
using System;

public partial class Attack_Melee_Skill : BaseAttack
{
	// Called when the node enters the scene tree for the first time.
    [Signal] public delegate void Signal_ReturnToNormalityEventHandler();
    [Export] public float turns { get; set; } = 4f;            // vueltas completas (1 = 360°)

    private float spinSpeed;   // radianes por segundo

    /// <summary>
    /// Spawnea el ataque centrado en el jugador y calcula la velocidad de giro.
    /// </summary>
	/// 
    public override void _Ready()
    {
        base._Ready();
        // Aleja la hitbox del centro; el nodo raíz queda sobre el jugador
        if (attackHitboxArea3D != null)
        {
            attackHitboxArea3D.Position = new Vector3(0, 0, distanceFromPlayer);
        }
    }

    public override void EndAttack()
    {
        EmitSignal(SignalName.Signal_ReturnToNormality);
        base.EndAttack();
    }

    protected override void PlaceAttack(Vector3 attackDirection, Vector3 attackPosition)
    {
        GlobalPosition = attackPosition;
        Rotation = new Vector3(0, -attackDirection.Y + Mathf.Pi, 0);  // empieza mirando hacia donde mira el jugador

        // Una vuelta completa durante el tiempo de vida del ataque
        float duration = Mathf.Max(stats.AttackAliveTime, 0.05f);
        spinSpeed = -(Mathf.Tau * turns / duration);
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);   // aquí se aplica el daño

        GlobalPosition = ownerCharacter.GlobalPosition;

        RotateY(spinSpeed * (float)delta);
    }
}
