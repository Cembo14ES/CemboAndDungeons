using System;
using Godot;


[GlobalClass]
public partial class StatusEffect : Resource
{
    [Export] public StatsEnum statToChange; /// La estadistica que se vera afectada por el cambio de estadisticas.
    [Export] public OperationType operationToCalculate = OperationType.Multiplication; /// El tipo de operacion aritmetica que se realizara.  
    [Export] public float statToChangeOperationValue; /// El valor de la operacion del cambio de estadisticas. Puede ser positivo (Buff), o negativo (Debuff).
	[Export] public float effectTime; /// El tiempo que dura el cambio de estadistica. Si es 0 o menor, el cambio sera permanente, y solo se puede eliminar manualmente (o cuando se termine la run).

    public enum OperationType { Multiplication, Addition } //TODO: anadir valor "Set".
    public enum StatsEnum
    {
        Character_MaxHealth,
        Character_Damage,
        Character_Defense,
        Character_MovementSpeed,
        Character_MovementSpeedAcceleration,
        Character_MovementSpeedDecceleration,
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
