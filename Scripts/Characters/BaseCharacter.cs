using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Clase base para todos los personajes del juego. Un personaje puede ser un personaje jugable, un enemigo, o cualquier elemento que tenga caracteristicas que se pueda beneficiar de este metodo. 
/// </summary>
public partial class BaseCharacter : CharacterBody3D
{
    /// <summary>
    /// Señal para cuando se realiza un cambio de estadisticas. 
    /// </summary>
    /// <param name="resource">El cambio de estadisticas mismo.</param>
    /// <param name="timer">El Timer de la duracion de el cambio de estadisticas.</param>
    [Signal] public delegate void Signal_StatChangeApliedEventHandler(StatusEffect resource, Timer timer);

    [ExportGroup("Parameters")]

    [Export] protected CharacterStats OriginalStats { get; private set; } /// Las estadisticas base originales del personaje. Son solo lectura, no se pueden sobreescribir.
    protected CharacterStats stats; /// Las estadisticas activas del personaje. De aqui se obtienen los valores, y se pueden modificar para aplicar cambios de estadisticas.
    protected float currentHealth; /// Salud actual del personaje.
    [Export] public float gravityStrength = 10f; /// La fuerza de gravedad del personaje.
    [Export] protected EnumCharacterType characterType; /// El tipo de personaje que es.
    protected enum EnumCharacterType { Player = 0, Enemy = 1 }

    [ExportGroup("Character Nodes")]

    [Export] public PackedScene damageNumber; /// Temp: mas adelante se asignara automaticamente. Es la escena de el numero de dano que sale cuando un enemigo es golpeado.
    [Export] protected AnimatedSprite3D characterAnimatedSprite3D; /// Animacion del personaje.
    [Export] public Area3D damageTriggerArea3D; /// El area 3D que contiene la hurtbox del personaje.
    [Export] public CollisionShape3D damageTriggerShape3D; /// El shape 3D que tiene la hurtbox del personaje.

    public Vector3 lastMovingDirection { get; private set; } = Vector3.Zero; /// Direccion de input en la que se movio el personaje la ultima vez que se movio.
    public bool canBeDamaged = true; /// Determina si el personaje se encuentra en un estado en el que puede ser danado.
    protected Timer invulnerabilityTimer = new Timer(); /// Timer de duracion de la invulnerabilidad del personaje.

    private List<StatusEffect> activeStatusEffects = new List<StatusEffect>(); /// Una lista que contiene todos los cambios de estadisticas activos del personaje actualmente.
    private List<BaseEffect> activeEffects = new List<BaseEffect>(); /// Una lista que contiene todos los efectos activos del personaje.

    /// <summary>
    /// Inicializa y comprueba varios aspectos del personaje.
    /// </summary>
    public override void _Ready()
    {
        //Realiza comprobaciones en los campos de el script y de las estadisticas para comprobar que todo este en orden.
        CheckExportedValues();
        stats = (CharacterStats)OriginalStats.Duplicate();
        CheckStatsValues();

        CollisionLayer = 0; SetCollisionLayerValue(2, true);  //Asigna a el personaje con la colision tipo "Character"
        CollisionMask = 0; SetCollisionMaskValue(1, true); //Asigna que puede interactuar con collisiones tipo "World"

        currentHealth = stats.MaxHealth; //Inicializa la vida del personaje.

        FloorSnapLength = 3;

        SetupTimers();
    }

    public override void _Process(double delta)
    {
        foreach(BaseEffect effect in activeEffects)
        {
            effect.RunEffect();
        }
    }

    
    public override void _PhysicsProcess(double delta)
    { 
        Movement(GetMovementDirection(), stats.MovementSpeed, gravityStrength, delta);

        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            if (GetSlideCollision(i).GetCollider() is Node collider)
                OnCollided(collider);
        }
    }

    /// <summary>
    /// Este metodo se encarga de obtener la direccion en la que se quiere mover el personaje. En los personajes jugables se usaran Inputs, y en los enemigos, Pathfinding.
    /// </summary>
    /// <returns>El vector3 de movimiento.</returns>
    protected virtual Vector3 GetMovementDirection()
    {
        return Vector3.Zero;
    }

    /// <summary>
    /// Se encarga de le movimiento del personaje.
    /// </summary>
    /// <param name="direction">La direccion en la que se movera el personaje.</param>
    /// <param name="horizontalSpeed">La velocidad de movimiento horizontal (en el suelo). </param>
    /// <param name="verticalSpeed">La velocidad de movimiento vertical (fuerza de la gravedad). Si es negativo, el personaje ira hacia arriba. Si es 0, se asignan unas propiedades especiales. </param>
    protected virtual void Movement(Vector3 direction, float horizontalSpeed, float verticalSpeed, double delta)
    {
        float weight; //Esta variable equivale a el peso de aceleracion / decelracion.

        if (direction != Vector3.Zero) // Vector.Zero significa que no hay direccion de movimiento (0, 0, 0).
        {
            lastMovingDirection = direction; // Guarda la direccion de movimiento en una variable.
            weight = stats.MovementSpeedAcceleration;
        }
        else
        {
            weight = stats.MovementSpeedDecceleration;
        }


        if (!IsOnFloor()) // En caso de no encontrarse en un suelo, se aplica gravedad al personaje.
            Velocity += GetGravity() * verticalSpeed * (float)delta;
        if (verticalSpeed == 0)
        {
            Velocity = new Vector3(Velocity.X, 0, Velocity.Z);
            FloorSnapLength = 0;
        }
        else
        {
            FloorSnapLength = 3;
        }
            
        Velocity = Velocity.Lerp(new Vector3(direction.X * horizontalSpeed, Velocity.Y, direction.Z * horizontalSpeed), weight);

        MoveAndSlide();
    }

    /// <summary>
    /// El metodo se encarga de realizar los procesos de resultar herido por un ataque.
    /// </summary>
    /// <param name="incomingDamage">El valor de dano del ataque recivido.</param>
    /// <param name="incomingAttackDirection">La direccion de donde ha venido el ataque.</param>
    /// <param name="defensePiercePercent">El % de la defensa que se ignorara en el calculo de dano. Si es 0, se usara toda la defensa, si es 50, se usara la mitad de la defensa, y si es 100, se ignorara la defensa completamente.</param>
    public virtual void TakeDamage(float incomingDamage, Vector3 incomingAttackDirection, float defensePiercePercent)
    {
        if (!canBeDamaged || currentHealth <= 0) return; //Si esta en un estado de invulnerabilidad se ignora el metodo. 

        float finalDefenseValue = stats.Defense - (stats.Defense * (defensePiercePercent / 100));
        GD.Print("Defense ignore: " + finalDefenseValue);

        float recievedDamage = Mathf.Max(0f, incomingDamage - finalDefenseValue); //El calculo de dano;

        
        currentHealth -= recievedDamage;
        GD.Print($"[{Name} Dañado]: Recibe {recievedDamage} puntos de daño. Vida: {currentHealth}/{stats.MaxHealth}");

        DamageNumber damageUI = damageNumber.Instantiate<DamageNumber>();
        damageUI.Setup(recievedDamage, incomingAttackDirection, damageTriggerShape3D);
        AddChild(damageUI);

        if (currentHealth <= 0)
        {
            CharacterDies();
            return;
        }

        //Aplica el estado de invulnerabilidad al personaje.
        canBeDamaged = false;
        invulnerabilityTimer.Start();
    }

    /// <summary>
    /// Muelto.
    /// </summary>
    protected virtual void CharacterDies()
    {
        QueueFree();
    }

    /// <summary>
    /// Este metodo se usa para inicializar varios timer a la vez. Se llama en Ready().
    /// </summary>
    protected virtual void SetupTimers()
    {
        SetupTimer(invulnerabilityTimer, stats.InvulnerabilityTime, true, false, () => canBeDamaged = true); //Inicializa el Timer de invulnerabilidad.
    }

    /// <summary>
    /// El metodo es llamado cada vez que el personaje choca contra otra colision solida.
    /// </summary>
    /// <param name="collider">El Nodo con el que ha chocado</param>
    protected virtual void OnCollided(Node collider) { }

    /// <summary>
    /// Comprueba los variables Exportados para ver si estan asignados, y pushea un Warning sino.
    /// Los hijos deben expandir el metodo, añadiendo sus propias variables Exportadas.
    /// </summary>
    protected virtual void CheckExportedValues()
    {
        GD.Print($"{Name}: CharacterType: {characterType}");
        if (OriginalStats == null)
            GD.PushWarning($"{Name}: No tiene Stats asignado.");
        if (damageNumber == null)
            GD.PushWarning($"{Name}: No tiene Damage Number asignado.");
        if (damageTriggerArea3D == null)
            GD.PushWarning($"{Name}: No tiene Damage Trigger asignado.");
        if (damageTriggerShape3D == null)
            GD.PushWarning($"{Name}: No tiene Damage Trigger Shape asignado.");
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    /// Los metodos a partir de aqui NO son sobreescribibles, o no deverian necesitar ser sobreescritos frecuentemente. ///
    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Setea los valores de un Timer. Asigna los valores de entrada y lo anade a la escena.
    /// </summary>
    /// <param name="timer">El Timer a ser inicializado.</param>
    /// <param name="waitTime">El tiempo de duracion del timer en segundos.</param>
    /// <param name="oneshot">Si el Timer se ejecuta una sola vez, o si se reinicia cada vez que se acaba.</param>
    /// <param name="autoStart">Determina si el Timer se inicia automaticamente</param>
    /// <param name="onTimeout">La accion que se debe de realizar cuando el Timer termina.</param>
    protected virtual void SetupTimer(Timer timer, double waitTime, bool oneshot, bool autoStart, Action onTimeout)
    {
        timer.WaitTime = waitTime;
        timer.OneShot = oneshot;
        timer.Autostart = autoStart;

        if (!timer.IsConnected(Timer.SignalName.Timeout, Callable.From(onTimeout)))
            timer.Timeout += onTimeout;

        if (!timer.IsInsideTree())
            AddChild(timer);
    }

    public void AddEffect(BaseEffect effect)
    {
        GD.Print($"[{Name}]: Se ha aplicado un efecto.");
        effect.AssignCharacter(this);
        effect.Setup();

        activeEffects.Add(effect);
    }

    public void RemoveEffect(BaseEffect effect)
    {
        GD.Print($"[{Name}]: Se ha eliminado un efecto.");
        activeEffects.Remove(effect);
    }

    /// <summary>
    /// Anade un cambio de estadisticas al personaje.
    /// </summary>
    /// <param name="resource">El resource que incluye las estadisticas cambiadas.</param>
    protected void AddStatusEffect(StatusEffect resource)
    {
        GD.Print($"[{Name}]: Se ha aplicado un cambio de estadisticas. {resource.statToChange} recive una {resource.operationToCalculate.ToString()} de {resource.statToChangeOperationValue}");

        activeStatusEffects.Add(resource);

        if (resource.effectTime > 0)
        {
            Timer statEffectTimer = new Timer();
            SetupTimer(statEffectTimer, resource.effectTime, true, true, () =>
            {
                RemoveStatusEffect(resource);
                statEffectTimer.QueueFree();
            });
            EmitSignal(SignalName.Signal_StatChangeAplied, resource, statEffectTimer);
        }
        else
        {
            EmitSignal(SignalName.Signal_StatChangeAplied, resource);
        }

        ApplyStatusEffects();
    }

    /// <summary>
    /// Elimina un cambio de estadisticas del personaje. Este metodo se llama automaticamente cuando el Timer del cambio de estadisticas llega a 0, pero se puede llamar manualmente si hace falta.
    /// </summary>
    /// <param name="resource">El resouce que se quiere eliminar.</param>
    protected void RemoveStatusEffect(StatusEffect resource)
    {
        GD.Print($"[{Name}]: Se ha eliminado un cambio de estadisticas: {resource.ToString()}");
        activeStatusEffects.Remove(resource);
        ApplyStatusEffects();
    }

    /// <summary>
    /// Aplica todos los cambios de estadisticas en activeStatChanges a las estadisticas del personaje.
    /// </summary>
    protected void ApplyStatusEffects()
    {
        Dictionary<StatusEffect.StatsEnum, float> aditionStatsToChange = new Dictionary<StatusEffect.StatsEnum, float>(); //Contiene los valores de todas las estadisticas a sumar.
        Dictionary<StatusEffect.StatsEnum, float> multiplierStatsToChange = new Dictionary<StatusEffect.StatsEnum, float>(); //Contiene los valores de todas las estadisticas a multiplicar.

        foreach (StatusEffect statChange in activeStatusEffects) //Itera por cada cambio de estadistica, para anadir sus valores a los diccionarios de arriba.
        {
            if (statChange == null) // Si por alguna razon es nulo, se elimina de la lista.
            {
                RemoveStatusEffect(statChange);
                continue;
            }

            StatusEffect.StatsEnum statToChange = statChange.statToChange;
            float statToChangeValue = statChange.statToChangeOperationValue;

            if (statChange.operationToCalculate == StatusEffect.OperationType.Addition) // Si el cambio es una adicion, se anade a el diccionario de las adiciones.
            {
                if (!aditionStatsToChange.ContainsKey(statToChange)) // Comprueba si ya existe un cambio de estadisticas de el mismo campo, para anadirlo directamente, o sumarlo al valor anterior
                    aditionStatsToChange.Add(statToChange, statToChangeValue);
                else
                    aditionStatsToChange[statToChange] = aditionStatsToChange[statToChange] + statToChangeValue;
            }
            else if (statChange.operationToCalculate == StatusEffect.OperationType.Multiplication) // Si el cambio es una multiplicacion, se anade a el diccionario de las multiplicaciones.
            {
                if (!multiplierStatsToChange.ContainsKey(statToChange)) // Comprueba si ya existe un cambio de estadisticas de el mismo campo, para anadirlo directamente, o sumarlo al valor anterior
                    multiplierStatsToChange.Add(statToChange, statToChangeValue);
                else
                    multiplierStatsToChange[statToChange] = multiplierStatsToChange[statToChange] + statToChangeValue;
            }
        }

        //////////////////
        /// MAX HEALTH ///
        ////////////////// 
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MaxHealth))
            stats.MaxHealth = OriginalStats.MaxHealth + aditionStatsToChange[StatusEffect.StatsEnum.Character_MaxHealth];
        else
            stats.MaxHealth = OriginalStats.MaxHealth;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MaxHealth))
            stats.MaxHealth = stats.Damage * multiplierStatsToChange[StatusEffect.StatsEnum.Character_MaxHealth];
        else
            stats.MaxHealth = stats.MaxHealth;

        //////////////
        /// DAMAGE ///
        //////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_Damage))
            stats.Damage = OriginalStats.Damage + aditionStatsToChange[StatusEffect.StatsEnum.Character_Damage];
        else
            stats.Damage = OriginalStats.Damage;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_Damage))
            stats.Damage = stats.Damage * multiplierStatsToChange[StatusEffect.StatsEnum.Character_Damage];
        else
            stats.Damage = stats.Damage;

        ///////////////
        /// DEFENSE ///
        ///////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_Defense))
            stats.Defense = OriginalStats.Defense + aditionStatsToChange[StatusEffect.StatsEnum.Character_Defense];
        else
            stats.Defense = OriginalStats.Defense;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_Defense))
            stats.Defense = stats.Defense * multiplierStatsToChange[StatusEffect.StatsEnum.Character_Defense];
        else
            stats.Defense = stats.Defense;

        //////////////////////
        /// MOVEMENT SPEED ///
        //////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSpeed))
            stats.MovementSpeed = OriginalStats.MovementSpeed + aditionStatsToChange[StatusEffect.StatsEnum.Character_MovementSpeed];
        else
            stats.MovementSpeed = OriginalStats.MovementSpeed;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSpeed))
            stats.MovementSpeed = stats.MovementSpeed * multiplierStatsToChange[StatusEffect.StatsEnum.Character_MovementSpeed];
        else
            stats.MovementSpeed = stats.MovementSpeed;

        ////////////////////
        /// MOVEMENT ACC ///
        ////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSpeedAcceleration))
            stats.MovementSpeedAcceleration = OriginalStats.MovementSpeedAcceleration + aditionStatsToChange[StatusEffect.StatsEnum.Character_MovementSpeedAcceleration];
        else
            stats.MovementSpeedAcceleration = OriginalStats.MovementSpeedAcceleration;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSpeedAcceleration))
            stats.MovementSpeedAcceleration = stats.MovementSpeedAcceleration * multiplierStatsToChange[StatusEffect.StatsEnum.Character_MovementSpeedAcceleration];
        else
            stats.MovementSpeedAcceleration = stats.MovementSpeedAcceleration;

        /////////////////////
        /// MOVEMENT DECC ///
        /////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSpeedDecceleration))
            stats.MovementSpeedDecceleration = OriginalStats.MovementSpeedDecceleration + aditionStatsToChange[StatusEffect.StatsEnum.Character_MovementSpeedDecceleration];
        else
            stats.MovementSpeedDecceleration = OriginalStats.MovementSpeedDecceleration;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSpeedDecceleration))
            stats.MovementSpeedDecceleration = stats.MovementSpeedDecceleration * multiplierStatsToChange[StatusEffect.StatsEnum.Character_MovementSpeedDecceleration];
        else
            stats.MovementSpeedDecceleration = stats.MovementSpeedDecceleration;

        ////////////////////////
        /// REGULAR COOLDOWN ///
        ////////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_RegularAttackCooldown))
            stats.RegularAttackCooldown = OriginalStats.RegularAttackCooldown + aditionStatsToChange[StatusEffect.StatsEnum.Character_RegularAttackCooldown];
        else
            stats.RegularAttackCooldown = OriginalStats.RegularAttackCooldown;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_RegularAttackCooldown))
            stats.RegularAttackCooldown = stats.RegularAttackCooldown * multiplierStatsToChange[StatusEffect.StatsEnum.Character_RegularAttackCooldown];
        else
            stats.RegularAttackCooldown = stats.RegularAttackCooldown;

        //////////////////////
        /// SKILL COOLDOWN ///
        //////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_SkillAttackCooldown))
            stats.SkillAttackCooldown = OriginalStats.SkillAttackCooldown + aditionStatsToChange[StatusEffect.StatsEnum.Character_SkillAttackCooldown];
        else
            stats.SkillAttackCooldown = OriginalStats.SkillAttackCooldown;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_SkillAttackCooldown))
            stats.SkillAttackCooldown = stats.SkillAttackCooldown * multiplierStatsToChange[StatusEffect.StatsEnum.Character_SkillAttackCooldown];
        else
            stats.SkillAttackCooldown = stats.SkillAttackCooldown;

        /////////////////////////
        /// MOVEMENT COOLDOWN ///
        /////////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSkillCooldown))
            stats.MovementSkillCooldown = OriginalStats.MovementSkillCooldown + aditionStatsToChange[StatusEffect.StatsEnum.Character_MovementSkillCooldown];
        else
            stats.MovementSkillCooldown = OriginalStats.MovementSkillCooldown;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_MovementSkillCooldown))
            stats.MovementSkillCooldown = stats.MovementSkillCooldown * multiplierStatsToChange[StatusEffect.StatsEnum.Character_MovementSkillCooldown];
        else
            stats.MovementSkillCooldown = stats.MovementSkillCooldown;

        /////////////////////////
        /// ULTIMATE COOLDOWN ///
        /////////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_UltimateAttackCooldown))
            stats.UltimateAttackCooldown = OriginalStats.UltimateAttackCooldown + aditionStatsToChange[StatusEffect.StatsEnum.Character_UltimateAttackCooldown];
        else
            stats.UltimateAttackCooldown = OriginalStats.UltimateAttackCooldown;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_UltimateAttackCooldown))
            stats.UltimateAttackCooldown = stats.UltimateAttackCooldown * multiplierStatsToChange[StatusEffect.StatsEnum.Character_UltimateAttackCooldown];
        else
            stats.UltimateAttackCooldown = stats.UltimateAttackCooldown;

        /////////////////
        /// KNOCKBACK ///
        /////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_PushResistance))
            stats.KnockbackResistance = OriginalStats.KnockbackResistance + aditionStatsToChange[StatusEffect.StatsEnum.Character_PushResistance];
        else
            stats.KnockbackResistance = OriginalStats.KnockbackResistance;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_PushResistance))
            stats.KnockbackResistance = stats.KnockbackResistance * multiplierStatsToChange[StatusEffect.StatsEnum.Character_PushResistance];
        else
            stats.KnockbackResistance = stats.KnockbackResistance;

        ////////////////////////////
        /// INVULNERABILITY TIME ///
        ////////////////////////////
        if (aditionStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_InvulnerabilityTime))
            stats.InvulnerabilityTime = OriginalStats.InvulnerabilityTime + aditionStatsToChange[StatusEffect.StatsEnum.Character_InvulnerabilityTime];
        else
            stats.InvulnerabilityTime = OriginalStats.InvulnerabilityTime;
        if (multiplierStatsToChange.ContainsKey(StatusEffect.StatsEnum.Character_InvulnerabilityTime))
            stats.InvulnerabilityTime = stats.InvulnerabilityTime * multiplierStatsToChange[StatusEffect.StatsEnum.Character_InvulnerabilityTime];
        else
            stats.InvulnerabilityTime = stats.InvulnerabilityTime;

        CheckStatsValues();
        SetupTimers();
    }

    /// <summary>
    /// Comprueba los valores de las estadisticas del personaje para ver si son validas.
    /// Asigna valores minimos en caso de que haya alguna estadistica no valida.
    /// </summary>
    protected virtual void CheckStatsValues()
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
        if (stats.MovementSpeed <= 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de MovementSpeed es igual o menor a 0.");
            stats.MovementSpeed = 0.1f;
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