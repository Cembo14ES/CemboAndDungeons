using Godot;

[GlobalClass]
public partial class CharacterStats : Resource
{
	// Called when the node enters the scene tree for the first time.
	[Export] public float MaxHealth { get; set; } //Maxima vida del personaje
	[Export] public float Damage { get; set; } //Daño de ataque
	[Export] public float Defense { get; set; } //Reduccion de daño
	[Export] public float MovementSpeed { get; set; } //Velocidad de movimiento
	[Export] public float MovementSpeedAcceleration { get; set; } //Aceleracion del movimiento de personaje. Valores pequenos (0.05f - 0.3f)
	[Export] public float MovementSpeedDecceleration { get; set; } //Deceleracion del movimiento de personaje (velocidad a la que frena). Valores pequenos (0.05f - 0.3f)
    [Export] public float RegularAttackCooldown { get; set; } //El cooldown de uso del ataque.
	[Export] public float SkillAttackCooldown { get; set; } //El cooldown de uso de la habilidad de ataque.
	[Export] public float MovementSkillCooldown { get; set; } //El cooldown de uso de la habilidad de movimiento.
	[Export] public float UltimateAttackCooldown { get; set; } //El cooldown de uso de la ulti.
	[Export] public float KnockbackResistance { get; set; } //Aguante del empuje de los ataques.
	[Export] public float InvulnerabilityTime { get; set; } //Tiempo de invulnerabilidad
}
