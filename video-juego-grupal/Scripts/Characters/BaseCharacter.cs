using System;
using System.Collections.Generic;
using Godot;

public partial class BaseCharacter : CharacterBody3D
{
    [Signal] public delegate void Signal_StatChangeApliedEventHandler(StatChangeResource resource, Timer timer);
    [Export] public CharacterStats originalStats { get; private set; } // Las estadisticas del personaje.
    protected CharacterStats stats; // Copia de las estadisticas que guarda los valores originales.
    [Export] public EnumCharacterType characterType { get; set; } // El Tipo de entidad que es.
    public enum EnumCharacterType { Player = 0, Enemy = 1 }
    [Export] public float gravityStrength = 10f;

    [Export] public PackedScene damageNumber;
    [Export] public Area3D damageTrigger;
    [Export] public CollisionShape3D damageTriggerShape;

    public float currentHealth { get; protected set; } // Vida actual del personaje.
    public bool canBeDamaged { get; protected set; } = true; // Booleano que determina si el personaje esta en un estado de invulnerabilidad o no.
    public Vector3 characterFacingDirection { get; protected set; } = Vector3.Back; // Direccion en la que mira el personaje.

    protected Timer invulnerabilityTimer = new Timer(); //Timer para la invulnerabilidad del personaje.

    protected virtual Vector3 GetMovementDirection() => Vector3.Zero; //Los personajes lo sobreescriben para determinar la direccion de movimiento.
    protected virtual void OnCollided(Node collider) { }
    [Export] protected AnimatedSprite3D characterAnimation = new AnimatedSprite3D(); // Animacion del personaje.

    private List<StatChangeResource> activeStatChanges = new List<StatChangeResource>();

    public override void _Ready()
    {
        //Input.MouseMode = Input.MouseModeEnum.Hidden;
        CheckExportedValues();
        stats = (CharacterStats) originalStats.Duplicate();
        CheckStatsValues();

        CollisionLayer = 0;
        CollisionMask = 0;

        SetCollisionLayerValue(2, true);  //Asigna a el personaje con la colision tipo "Character"
        SetCollisionMaskValue(1, true); //Asigna que puede interactuar con collisiones tipo "World"

        currentHealth = stats.MaxHealth;

        InitializeTimer(invulnerabilityTimer, stats.InvulnerabilityTime, true, false, () => canBeDamaged = true);
    }



    /// <summary>
    /// Inicializa un Timer. Lo añade a la escena y inicializa sus valores que siempre necesitan ser asignados.
    /// </summary>
    /// <param name="timer">El Timer a ser inicializado.</param>
    /// <param name="waitTime">El tiempo de duracion del timer en segundos.</param>
    /// <param name="oneshot">Si el Timer se ejecuta una sola vez, o si se reinicia cada vez que se acaba.</param>
    /// <param name="onTimeout">La accion que se debe de realizar cuando el Timer termina.</param>
    protected virtual void InitializeTimer(Timer timer, double waitTime, bool oneshot, bool autoStart, Action onTimeout)
    {
        timer.WaitTime = waitTime;
        timer.OneShot = oneshot;
        timer.Autostart = autoStart;
        timer.Timeout += onTimeout;

        if (!timer.IsInsideTree())
        {
            AddChild(timer);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        Movement(GetMovementDirection(), stats.MovementSpeed, delta);

        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            if (GetSlideCollision(i).GetCollider() is Node collider)
                OnCollided(collider);
        }
    }

    /// <summary>
    /// Realiza el movimiento del personaje. Utiliza el valor de GetMovementDirection(). Los hijos pueden sobreescribirlo.
    /// </summary>
    protected virtual void Movement(Vector3 direction, float speed, double delta)
    {
        if (direction != Vector3.Zero)
        {
            characterFacingDirection = direction;
            PlayAnimation(GetWalkAnimation(direction));
        }
        else
        {
            //characterAnimation.Play("Idle");
        }

        Velocity = new Vector3(direction.X * speed, Velocity.Y, direction.Z * speed);

        if (!IsOnFloor())
        {
            Velocity += GetGravity() * gravityStrength * (float)delta;
        }

        MoveAndSlide();
    }
    protected void PlayAnimation(string animationName)
    {
        if (characterAnimation == null || characterAnimation.SpriteFrames == null) return;
        // Evita reiniciar la animación en cada frame
        if (characterAnimation.Animation != animationName)
        {
            characterAnimation.Play(animationName);
        }
    }
    protected string GetWalkAnimation(Vector3 direction)
    {
        // Animacion izquierda o/y derecha
        if (Mathf.Abs(direction.X) > Mathf.Abs(direction.Z))
        {
            return direction.X > 0 ? "Walking_Right" : "Walking_Left";
        }
        // Animacion arriba o/y abajo
        return direction.Z < 0 ? "Walking_Down" : "Walking_Up";
    }

    /// <summary>
    /// Realiza los procesos de recivir daño del personaje. Los hijo pueden sobreescribirlo.
    /// </summary>
    /// <param name="incomingDamage">El daño recivido</param>
    public void TakeDamage(float incomingDamage, float incomingAttackDirection)
    {
        if (!canBeDamaged || currentHealth <= 0) return;

        float damage = Mathf.Max(0f, incomingDamage - stats.Defense);
        currentHealth -= damage;
        GD.Print($"[DAÑO] {Name} recibe {damage}. Vida: {currentHealth}/{stats.MaxHealth}");

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        canBeDamaged = false;
        invulnerabilityTimer.Start();

        DamageNumber damageUI = damageNumber.Instantiate<DamageNumber>();
        damageUI.Setup(damage, incomingAttackDirection, damageTriggerShape);
        AddChild(damageUI);
    }

    /// <summary>
    /// Muelto. Los hijo pueden sobreescribirlo.
    /// </summary>
    protected virtual void Die()
    {
        SetPhysicsProcess(false);
        QueueFree();
    }

    /// <summary>
    /// Anade un cambio de estadisticas al personaje.
    /// </summary>
    /// <param name="resource">El resource que incluye las estadisticas cambiadas.</param>
    protected virtual void AddStatChange(StatChangeResource resource)
    {
        activeStatChanges.Add(resource);

        if (resource.effectTime > 0)
        {
            Timer statEffectTimer = new Timer();
            InitializeTimer(statEffectTimer, resource.effectTime, true, true, () =>
            {
                RemoveStatEffect(resource);
                statEffectTimer.QueueFree();
            });
            EmitSignal(SignalName.Signal_StatChangeAplied, resource, statEffectTimer);
        }
        else
        {
            EmitSignal(SignalName.Signal_StatChangeAplied, resource);
        }

        ApplyStatEffects();
    }

    /// <summary>
    /// Elimina un cambio de estadisticas del personaje. Este metodo se llama automaticamente cuando el Timer del cambio de estadisticas llega a 0, pero se puede llamar manualmente si hace falta.
    /// </summary>
    /// <param name="resource">El resouce que se quiere eliminar.</param>
    protected virtual void RemoveStatEffect(StatChangeResource resource)
    {
        GD.Print("STat removed");
        activeStatChanges.Remove(resource);
        ApplyStatEffects();
    }

    /// <summary>
    /// Aplica todos los cambios de estadisticas en activeStatChanges a las estadisticas del personaje.
    /// </summary>
    protected virtual void ApplyStatEffects()
    {
        Dictionary<StatChangeResource.StatsEnum, float> aditionStatsToChange = new Dictionary<StatChangeResource.StatsEnum, float>(); //Contiene los valores de todas las estadisticas a sumar.
        Dictionary<StatChangeResource.StatsEnum, float> multiplierStatsToChange = new Dictionary<StatChangeResource.StatsEnum, float>(); //Contiene los valores de todas las estadisticas a multiplicar.

        foreach (StatChangeResource statChange in activeStatChanges) //Itera por cada cambio de estadistica, para anadir sus valores a los diccionarios de arriba.
        {
            if (statChange == null) // Si por alguna razon es nulo, se elimina de la lista.
            {
                RemoveStatEffect(statChange);
                continue;
            }

            StatChangeResource.StatsEnum statToChange = statChange.statToChange;
            float statToChangeValue = statChange.statToChangeValue;

            if (statChange.operationToCalculate == StatChangeResource.OperationType.Addition) // Si el cambio es una adicion, se anade a el diccionario de las adiciones.
            {
                if (!aditionStatsToChange.ContainsKey(statToChange)) // Comprueba si ya existe un cambio de estadisticas de el mismo campo, para anadirlo directamente, o sumarlo al valor anterior
                    aditionStatsToChange.Add(statToChange, statToChangeValue);
                else
                    aditionStatsToChange[statToChange] = aditionStatsToChange[statToChange] + statToChangeValue;
            }
            else if (statChange.operationToCalculate == StatChangeResource.OperationType.Multiplication) // Si el cambio es una multiplicacion, se anade a el diccionario de las multiplicaciones.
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
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MaxHealth))
            stats.MaxHealth = originalStats.MaxHealth + aditionStatsToChange[StatChangeResource.StatsEnum.Character_MaxHealth];
        else
            stats.MaxHealth = originalStats.MaxHealth;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MaxHealth))
            stats.MaxHealth = stats.Damage * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_MaxHealth];
        else
            stats.MaxHealth = stats.MaxHealth;

        //////////////
        /// DAMAGE ///
        //////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_Damage))
            stats.Damage = originalStats.Damage + aditionStatsToChange[StatChangeResource.StatsEnum.Character_Damage];
        else
            stats.Damage = originalStats.Damage;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_Damage))
            stats.Damage = stats.Damage * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_Damage];
        else
            stats.Damage = stats.Damage;

        ///////////////
        /// DEFENSE ///
        ///////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_Defense))
            stats.Defense = originalStats.Defense + aditionStatsToChange[StatChangeResource.StatsEnum.Character_Defense];
        else
            stats.Defense = originalStats.Defense;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_Defense))
            stats.Defense = stats.Defense * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_Defense];
        else
            stats.Defense = stats.Defense;

        //////////////////////
        /// MOVEMENT SPEED ///
        //////////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MovementSpeed))
            stats.MovementSpeed = originalStats.MovementSpeed + aditionStatsToChange[StatChangeResource.StatsEnum.Character_MovementSpeed];
        else
            stats.MovementSpeed = originalStats.MovementSpeed;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MovementSpeed))
            stats.MovementSpeed = stats.MovementSpeed * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_MovementSpeed];
        else
            stats.MovementSpeed = stats.MovementSpeed;

        ////////////////////
        /// MOVEMENT ACC ///
        ////////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MovementSpeedAcceleration))
            stats.MovementSpeedAcceleration = originalStats.MovementSpeedAcceleration + aditionStatsToChange[StatChangeResource.StatsEnum.Character_MovementSpeedAcceleration];
        else
            stats.MovementSpeedAcceleration = originalStats.MovementSpeedAcceleration;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MovementSpeedAcceleration))
            stats.MovementSpeedAcceleration = stats.MovementSpeedAcceleration * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_MovementSpeedAcceleration];
        else
            stats.MovementSpeedAcceleration = stats.MovementSpeedAcceleration;

        ////////////////////////
        /// REGULAR COOLDOWN ///
        ////////////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_RegularAttackCooldown))
            stats.RegularAttackCooldown = originalStats.RegularAttackCooldown + aditionStatsToChange[StatChangeResource.StatsEnum.Character_RegularAttackCooldown];
        else
            stats.RegularAttackCooldown = originalStats.RegularAttackCooldown;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_RegularAttackCooldown))
            stats.RegularAttackCooldown = stats.RegularAttackCooldown * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_RegularAttackCooldown];
        else
            stats.RegularAttackCooldown = stats.RegularAttackCooldown;

        //////////////////////
        /// SKILL COOLDOWN ///
        //////////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_SkillAttackCooldown))
            stats.SkillAttackCooldown = originalStats.SkillAttackCooldown + aditionStatsToChange[StatChangeResource.StatsEnum.Character_SkillAttackCooldown];
        else
            stats.SkillAttackCooldown = originalStats.SkillAttackCooldown;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_SkillAttackCooldown))
            stats.SkillAttackCooldown = stats.SkillAttackCooldown * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_SkillAttackCooldown];
        else
            stats.SkillAttackCooldown = stats.SkillAttackCooldown;

        /////////////////////////
        /// MOVEMENT COOLDOWN ///
        /////////////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MovementSkillCooldown))
            stats.MovementSkillCooldown = originalStats.MovementSkillCooldown + aditionStatsToChange[StatChangeResource.StatsEnum.Character_MovementSkillCooldown];
        else
            stats.MovementSkillCooldown = originalStats.MovementSkillCooldown;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_MovementSkillCooldown))
            stats.MovementSkillCooldown = stats.MovementSkillCooldown * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_MovementSkillCooldown];
        else
            stats.MovementSkillCooldown = stats.MovementSkillCooldown;

        /////////////////////////
        /// ULTIMATE COOLDOWN ///
        /////////////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_UltimateAttackCooldown))
            stats.UltimateAttackCooldown = originalStats.UltimateAttackCooldown + aditionStatsToChange[StatChangeResource.StatsEnum.Character_UltimateAttackCooldown];
        else
            stats.UltimateAttackCooldown = originalStats.UltimateAttackCooldown;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_UltimateAttackCooldown))
            stats.UltimateAttackCooldown = stats.UltimateAttackCooldown * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_UltimateAttackCooldown];
        else
            stats.UltimateAttackCooldown = stats.UltimateAttackCooldown;

        /////////////////
        /// KNOCKBACK ///
        /////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_PushResistance))
            stats.KnockbackResistance = originalStats.KnockbackResistance + aditionStatsToChange[StatChangeResource.StatsEnum.Character_PushResistance];
        else
            stats.KnockbackResistance = originalStats.KnockbackResistance;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_PushResistance))
            stats.KnockbackResistance = stats.KnockbackResistance * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_PushResistance];
        else
            stats.KnockbackResistance = stats.KnockbackResistance;

        ////////////////////////////
        /// INVULNERABILITY TIME ///
        ////////////////////////////
        if (aditionStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_InvulnerabilityTime))
            stats.InvulnerabilityTime = originalStats.InvulnerabilityTime + aditionStatsToChange[StatChangeResource.StatsEnum.Character_InvulnerabilityTime];
        else
            stats.InvulnerabilityTime = originalStats.InvulnerabilityTime;
        if (multiplierStatsToChange.ContainsKey(StatChangeResource.StatsEnum.Character_InvulnerabilityTime))
            stats.InvulnerabilityTime = stats.InvulnerabilityTime * multiplierStatsToChange[StatChangeResource.StatsEnum.Character_InvulnerabilityTime];
        else
            stats.InvulnerabilityTime = stats.InvulnerabilityTime;

        InitializeTimer(invulnerabilityTimer, stats.InvulnerabilityTime, true, false, () => canBeDamaged = true);
        SetupPlayerTimers();
    }

    private void old()
    {
        Dictionary<StatChangeResource.StatsEnum, float> aditionStatsToChange = new Dictionary<StatChangeResource.StatsEnum, float>(); //Contiene los valores de todas las estadisticas a sumar.
        Dictionary<StatChangeResource.StatsEnum, float> multiplierStatsToChange = new Dictionary<StatChangeResource.StatsEnum, float>(); //Contiene los valores de todas las estadisticas a multiplicar.

        //TODO: Mejorar los foreaches.
        foreach (var aditionChanges in aditionStatsToChange)
        {
            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_MaxHealth)
            {
                stats.MaxHealth = originalStats.MaxHealth + aditionChanges.Value;
                //currentHealth =+ aditionChanges.Value; //Esto igual se cambiara mas adelante.
            }

            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_Damage)
                stats.Damage = originalStats.Damage + aditionChanges.Value;

            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_Defense)
                stats.Defense = originalStats.Defense + aditionChanges.Value;

            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_MovementSpeed)
                stats.MovementSpeed = originalStats.MovementSpeed + aditionChanges.Value;

            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_MovementSpeedAcceleration)
                stats.MovementSpeedAcceleration = originalStats.MovementSpeedAcceleration + aditionChanges.Value;

            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_RegularAttackCooldown)
            {
                stats.RegularAttackCooldown = originalStats.RegularAttackCooldown + aditionChanges.Value;
                SetupPlayerTimers();
            }
            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_SkillAttackCooldown)
            {
                stats.SkillAttackCooldown = originalStats.SkillAttackCooldown + aditionChanges.Value;
                SetupPlayerTimers();
            }
            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_MovementSkillCooldown)
            {
                stats.MovementSkillCooldown = originalStats.MovementSkillCooldown + aditionChanges.Value;
                SetupPlayerTimers();
            }
            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_UltimateAttackCooldown)
            {
                stats.UltimateAttackCooldown = originalStats.UltimateAttackCooldown + aditionChanges.Value;
                SetupPlayerTimers();
            }

            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_PushResistance)
                stats.KnockbackResistance = originalStats.KnockbackResistance + aditionChanges.Value;

            if (aditionChanges.Key == StatChangeResource.StatsEnum.Character_InvulnerabilityTime)
            {
                stats.InvulnerabilityTime = originalStats.InvulnerabilityTime + aditionChanges.Value;
                InitializeTimer(invulnerabilityTimer, stats.InvulnerabilityTime, true, false, () => canBeDamaged = true);
            }
        }

        foreach (var multiplicationChanges in multiplierStatsToChange)
        {
            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_MaxHealth)
            {
                stats.MaxHealth = originalStats.MaxHealth * multiplicationChanges.Value;
                //currentHealth =* aditionChanges.Value; //Esto igual se cambiara mas adelante.
            }

            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_Damage)
                stats.Damage = originalStats.Damage * multiplicationChanges.Value;

            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_Defense)
                stats.Defense = originalStats.Defense * multiplicationChanges.Value;

            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_MovementSpeed)
                stats.MovementSpeed = originalStats.MovementSpeed * multiplicationChanges.Value;

            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_MovementSpeedAcceleration)
                stats.MovementSpeedAcceleration = originalStats.MovementSpeedAcceleration * multiplicationChanges.Value;

            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_RegularAttackCooldown)
            {
                stats.RegularAttackCooldown = originalStats.RegularAttackCooldown * multiplicationChanges.Value;
                SetupPlayerTimers();
            }
            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_SkillAttackCooldown)
            {
                stats.SkillAttackCooldown = originalStats.SkillAttackCooldown * multiplicationChanges.Value;
                SetupPlayerTimers();
            }
            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_MovementSkillCooldown)
            {
                stats.MovementSkillCooldown = originalStats.MovementSkillCooldown * multiplicationChanges.Value;
                SetupPlayerTimers();
            }
            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_UltimateAttackCooldown)
            {
                stats.UltimateAttackCooldown = originalStats.UltimateAttackCooldown * multiplicationChanges.Value;
                SetupPlayerTimers();
            }

            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_PushResistance)
                stats.KnockbackResistance = originalStats.KnockbackResistance * multiplicationChanges.Value;

            if (multiplicationChanges.Key == StatChangeResource.StatsEnum.Character_InvulnerabilityTime)
            {
                stats.InvulnerabilityTime = originalStats.InvulnerabilityTime * multiplicationChanges.Value;
                InitializeTimer(invulnerabilityTimer, stats.InvulnerabilityTime, true, false, () => canBeDamaged = true);
            }
        }
    }

    /// <summary>
    /// NO BORRAR, HACE COSAS.
    /// </summary>
    protected virtual void SetupPlayerTimers()
    {


    }


    /// <summary>
    /// Comprueba los variables Exportados para ver si estan asignados, y pushea un Warning sino.
    /// Los hijos deben expandir el metodo, añadiendo sus propias variables Exportadas.
    /// </summary>
    protected virtual void CheckExportedValues()
    {
        GD.Print($"{Name}: CharacterType: {characterType}");
        if (originalStats == null)
            GD.PushWarning($"{Name}: No tiene Stats asignado.");
        if (damageNumber == null)
            GD.PushWarning($"{Name}: No tiene Damage Number asignado.");
        if (damageTrigger == null)
            GD.PushWarning($"{Name}: No tiene Damage Trigger asignado.");
        if (damageTriggerShape == null)
            GD.PushWarning($"{Name}: No tiene Damage Trigger Shape asignado.");
    }

    /// <summary>
    /// Comprueba los valores de las estadisticas del personaje para ver si son validas.
    /// Asigna valores por defecto en caso de que haya alguna estadistica no valida.
    /// </summary>
    protected virtual void CheckStatsValues()
    {
        if (stats.MaxHealth < 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de MaxHealth es menor a 0.");
            stats.MaxHealth = 10;
        }
        if (stats.Damage < 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de Damage es menor a 0.");
            stats.Damage = 0;
        }
        if (stats.Defense < 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de Defense es menor a 0.");
            stats.Defense = 0;
        }
        if (stats.MovementSpeed < 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de MovementSpeed es menor a 0.");
            stats.MovementSpeed = 0;
        }
        if (stats.MovementSpeedAcceleration < 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de MovementSpeedAcceleration es menor a 0.");
            stats.MovementSpeedAcceleration = 0;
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