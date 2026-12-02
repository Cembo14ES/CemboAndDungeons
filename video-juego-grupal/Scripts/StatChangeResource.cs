using Godot;

[GlobalClass]
public partial class StatChangeResource : Resource
{
	[Export] public float effectTime; ///El tiempo que dura el cambio de estadistica. Si es 0 o menor, el cambio sera permanente, y solo se puede eliminar manualmente (o cuando se termine la run).
    [Export] public StatsEnum statToChange; // Las estadisticas que se ven afectadas por este cambio de estadistica.
    [Export] public float statToChangeValue; // Los valores de las estadisticas cambiadas.
    [Export] public OperationType operationToCalculate = OperationType.Multiplication;  // El tipo de operacion que se realizara.
    public enum OperationType {Multiplication, Addition}
    public enum StatsEnum
    {
        Character_MaxHealth,
        Character_Damage,
        Character_Defense,
        Character_MovementSpeed,
        Character_MovementSpeedAcceleration,
        Character_RegularAttackCooldown,
        Character_SkillAttackCooldown,
        Character_MovementSkillCooldown,
        Character_UltimateAttackCooldown,
        Character_PushResistance,
        Character_InvulnerabilityTime,
        Attack_AttackMultiplier,
        Attack_ProjectileSpeed
    };

    
}
