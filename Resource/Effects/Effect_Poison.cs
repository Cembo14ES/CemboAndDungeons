using Godot;
using System;

[GlobalClass]
public partial class Effect_Poison : BaseEffect
{
    [Export] public float posionDamagePerTick = 0.5f;
    [Export] protected float tickIntervals = 0.3f;

    private Timer tickIntervalTimer = new Timer();
    private bool timeout = false;

    public override void Setup()
    {
        base.Setup();

        tickIntervalTimer.WaitTime = tickIntervals;
        tickIntervalTimer.OneShot = false;
        tickIntervalTimer.Autostart = true;
        tickIntervalTimer.Timeout += () => timeout = true;

        if (!tickIntervalTimer.IsInsideTree())
            targetCharacter.AddChild(tickIntervalTimer);
    }

    public override void RunEffect()
	{
        GD.Print("posion Test");
        if (timeout)
        {
            GD.Print($"[{targetCharacter.Name} Poison] Applied posion Damage");
            targetCharacter.TakeDamage(posionDamagePerTick, Vector3.Zero, 100);

            timeout = false;
        }

        base.RunEffect();
	}

    public override void EndEffect()
	{
        tickIntervalTimer.QueueFree();
        base.EndEffect();
	}

}
