using Godot;

/// <summary>
/// Este Recurso contiene las estadisticas de un Ataque.
/// </summary>
[GlobalClass]
public partial class AttackStats : Resource
{
    /// <summary> Daño base que realiza el ataque. Viene de la estadistica del jugador. </summary>
    public float AttackDamage { get; set; }

    /// <summary> Multiplicador de daño para el ataque. </summary>
    [Export] public float AttackMultiplier { get; set; }

    /// <summary> El daño final del ataque. Es la multiplicacion de AttackDamage y AttackMultiplier </summary>
    public float FinalDamage => AttackDamage * AttackMultiplier;

    /// <summary> Tiempo de duracion de el ataque (en segundos). Cuando termina este timer, se llama al metodo Die(). Si el valor es igual o menor a 0, el ataque durara para siempre. </summary>
    [Export] public float AttackAliveTime { get; set; }

    /// <summary> Si el valor es 0, el ataque sera estatico. Sino, el ataque se tratara como un proyectil, y se movera. </summary>
    [Export] public float ProjectileSpeed { get; set; }

    /// <summary> El tipo de personaje que el ataque puede impactar. </summary>
    [Export] public EnumAttackTarget AttackTarget { get; set; }

    public enum EnumAttackTarget { Player = 0, Enemy = 1, All = 2 }

}
