using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;

public partial class BaseAttack : CharacterBody3D
{
    [ExportGroup("Stats")]
    [Export] protected AttackStats originalStats; /// Las estadisticas originales de el ataque. Los valores de esta variable NO se pueden cambiar.
    public AttackStats stats = new AttackStats(); /// Las estadisticas activas de el ataque. Los valores de esta variable son las usadas para los calculos.
    [Export] protected float distanceFromPlayer { get; set; } = 2f; //La distancia del centro del jugador a la que spawnea el ataque.


    [ExportGroup("Attack Hitbox")]
    [Export] protected Area3D attackHitboxArea3D; /// El Area3D que contiene la hitbox del ataque.
    [Export] protected CollisionShape3D attackHitboxShape3D; /// El CollisionShape3D que contiene la hitbox del ataque.
    protected BaseCharacter ownerCharacter; /// El BaseCharacter que ha spawneado el ataque.
    protected Vector3 attackDirectionAngle; /// La direcion a la que apunta el ataque.


    protected Vector3 attackSpawnPosition; /// El punto en el espacion 3D en el que spawnea el ataque.
    protected Timer attackTimer = new Timer(); /// Timer para el tiempo de vida de el ataque. Cuando este timer termina, se llamara al metodo Die().
    protected List<BaseCharacter> attackTargets; /// Una lista que contiene todos los objetivos del ataque. Si la lista contiene algun elemento, el ataque ignorara todos los personajes que no estan en la lista, y si la lista esta vacia, se atacara a cualquier enemigo.
    protected bool isProyectile = false; /// Determina si el ataque se considera como un proyectil o no. La variable se inicializa automaticamente en Ready(), dependiendo de el valor de ProyectileSpeed.

    private const float RayHeight = 0.8f; //Altura del rayo (pecho).

    /// <summary>
    /// Inicializa varios valores del ataque.
    /// La llama el personaje justo después de Instantiate y ANTES de AddChild.
    /// </summary>
    /// <param name="owner">El personaje que ha creado este ataque.</param>
    /// <param name="targets">Una lista conteniendo los objetivos del ataque. Si esta vacia, no hay objetivos.</param>
    /// <param name="spawnDirectionAngle">La direccion a la que apunta el ataque al spawnear.</param>
    /// <param name="spawnPosition">La Posicion en la que spawnea el ataque</param>
    /// <param name="attackDamage">El dano base que va a hacer el ataque.</param>
    public void Setup(BaseCharacter owner, List<BaseCharacter> targets, Vector3 spawnDirectionAngle, Vector3 spawnPosition, float attackDamage)
    {
        stats = (AttackStats)originalStats.Duplicate();

        ownerCharacter = owner;
        attackTargets = targets;
        attackDirectionAngle = spawnDirectionAngle;
        attackSpawnPosition = spawnPosition;
        stats.AttackDamage = attackDamage;
    }

    public override void _Ready()
    {
        //Comprueba que todas las variables sean validas.
        CheckExportedValues();
        CheckStatsValues();

        //Inicializa el tiempo de duracion del ataque, siempre que se aun numero valido.
        if (stats.AttackAliveTime > 0)
            InitializeTimer(attackTimer, stats.AttackAliveTime, true, true, EndAttack);

        //En caso de que el ataque sea un proyectil, desconecta su posicion con la de el personaje.
        if (stats.ProjectileSpeed != 0)
        {
            TopLevel = true;
            attackHitboxArea3D.BodyEntered += OnBodyEntered; //Solo los proyectiles se destruyen al tocar una pared.
            isProyectile = true;
        }

        attackHitboxArea3D.AreaEntered += OnAreaEntered;

        if (stats.AttackTarget == AttackStats.EnumAttackTarget.Enemy)
            attackHitboxShape3D.DebugColor = new Color(255, 0, 0, 255);
        if (stats.AttackTarget == AttackStats.EnumAttackTarget.Player)
            attackHitboxShape3D.DebugColor = new Color(170, 130, 0, 255);
        if (stats.AttackTarget == AttackStats.EnumAttackTarget.All)
            attackHitboxShape3D.DebugColor = new Color(255, 0, 255, 255);
        

        PlaceAttack(attackDirectionAngle, attackSpawnPosition); //Inicializa la posicion y direccion del ataque.
    }

    /// <summary>
    /// Los ataques solo necesitan procesar el movimiento en caso de ser un proyectil. Hijos pueden anadir funcionalidad.
    /// </summary>
    public override void _PhysicsProcess(double delta)
	{
        if (isProyectile)
        {
            Velocity = attackDirectionAngle * stats.ProjectileSpeed;
            MoveAndSlide();
        } 
	}

    protected virtual void OnAreaEntered(Area3D area)
    {
        if (area.GetParent() is BaseCharacter target && target.damageTriggerArea3D == area && target != ownerCharacter) ///Comprueba que el Area3D es un BaseCharacter.
        {
            if (attackTargets.Contains(target) || attackTargets.Count == 0) /// Comprueba si el BaseCharacter es un objetivo valido
            {
                if (IsWallBetween(target)) ///Hay una pared entre el atacante y el enemigo.
                {
                    GD.Print($"{Name}: {ownerCharacter.Name} no puede golpear a {target.Name} porque hay una pared entre ellos.");

                    if (isProyectile) /// Si es un proyectil, se destruye.
                        EndAttack(); 

                    return; //Melee: no hace daño, pero el ataque sigue vivo.
                }

                HurtTarget(target, stats.FinalDamage, attackDirectionAngle, 0);
            }
        }
    }

    protected virtual void HurtTarget(BaseCharacter target, float damage, Vector3 attackDirection, float armorPenetration)
    {
        target.TakeDamage(damage, attackDirection, armorPenetration);
        
        if (isProyectile) /// Si es un proyectil, se destruye.
            EndAttack(); 
    }

    protected virtual void OnBodyEntered(Node3D body)
    {
        if (body == ownerCharacter || body is BaseCharacter)
            return;

        if (body is CollisionObject3D obj && (obj.CollisionLayer & 1) != 0)
            EndAttack();
    }
    /// <summary>
    /// Dibuja una línea en el mundo durante un instante, solo para depurar.
    /// Verde = rayo libre, rojo = rayo bloqueado por una pared.
    /// </summary>
    protected void DrawDebugRay(Vector3 from, Vector3 to, bool blocked)
    {
        var mesh = new ImmediateMesh();
        var instance = new MeshInstance3D { Mesh = mesh, TopLevel = true };

        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = blocked ? Colors.Red : Colors.Green
        };

        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, material);
        mesh.SurfaceAddVertex(from);
        mesh.SurfaceAddVertex(to);
        mesh.SurfaceEnd();

        GetTree().CurrentScene.AddChild(instance);
        GetTree().CreateTimer(1.0).Timeout += instance.QueueFree; //Desaparece al cabo de 1 segundo.
    }

    /// <summary>
    /// Devuelve true si hay línea de visión libre entre el origen del ataque y el objetivo.
    /// Lanza varios rayos a distintas alturas del objetivo; basta con que uno llegue limpio.
    /// </summary>
    protected virtual bool IsWallBetween(BaseCharacter target)
    {
        Vector3 origin = stats.ProjectileSpeed != 0 ? GlobalPosition : ownerCharacter.GlobalPosition;
        Vector3 offset = Vector3.Up * RayHeight;

        var ray = PhysicsRayQueryParameters3D.Create(
            origin + offset,
            target.GlobalPosition + offset,
            1
        );
        ray.CollideWithAreas = false;
        ray.CollideWithBodies = true;
        ray.HitFromInside = true;
        ray.Exclude = new Godot.Collections.Array<Rid> { GetRid(), ownerCharacter.GetRid(), target.GetRid() };

        bool blocked = GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0;

        DrawDebugRay(origin + offset, target.GlobalPosition + offset, blocked); //Solo para depurar.

        return blocked;
    }


    /// <summary>
    /// Coloca el ataque en el espacio 3D. Los hijos deberian sobreecribirlo.
    /// </summary>
    /// <param name="attackDirection">La direccion a donde apunta el ataque</param>
    /// <param name="attackPosition">La posicion en la que Spawnea el ataque</param>
    protected virtual void PlaceAttack(Vector3 attackDirection, Vector3 attackPosition)
    {
        GlobalPosition = attackPosition + (attackDirection.Normalized() * distanceFromPlayer); //Asigna un desplacamiento

        float yeehaw = -Mathf.Atan2(attackDirection.X, -attackDirection.Z); // Pasa el angulo horizontal de los ejes X y Z a un solo eje Y, para guiñarlo sobre si mismo.

        Rotation = new Vector3(attackDirection.Y, yeehaw, 0); // Visualmente, el angulo X se aplica con el Y de attackDirection.
    }

    public virtual void EndAttack()
    {
        QueueFree();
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

        AddChild(timer);
    }

    /// <summary>
    /// Comprueba los variables Exportados para ver si estan asignados, y pushea un Warning sino.
    /// Los hijos debed sobreescribir el metodo, añadiendo sus propias variables Exportadas.
    /// </summary>
    protected virtual void CheckExportedValues()
    {
        if (originalStats == null)
            GD.PushWarning($"{Name}: No tiene Stats asignado.");
        if (attackHitboxArea3D == null)
            GD.PushWarning($"{Name}: No tiene Hitbox Area asignado.");
        if (attackHitboxShape3D == null)
            GD.PushWarning($"{Name}: No tiene Hitbox Area Shape asignado.");
    }

    /// <summary>
    /// Comprueba los valores de las estadisticas del ataque para ver si son validas.
    /// Asigna valores por defecto en caso de que haya alguna estadistica no valida.
    /// </summary>
    protected virtual void CheckStatsValues()
    {
        if (stats.AttackMultiplier < 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de AttackMultiplier es menor a 0.");
            stats.AttackMultiplier = 0;
        }

        if (stats.AttackAliveTime <= 0)
        {
            GD.Print($"{Name} Stats: El valor de AttackNodeAliveTimeStat es menor o igual a 0. El ataque durara permanentemente.");
        }

        GD.Print($"{Name} Stats: attackTarget is {stats.AttackTarget}");

        if (stats.ProjectileSpeed < 0)
        {
            GD.PushWarning($"{Name} Stats: El valor de projectileSpeed es menor a 0.");
            stats.ProjectileSpeed = 0;
        }
    }
}