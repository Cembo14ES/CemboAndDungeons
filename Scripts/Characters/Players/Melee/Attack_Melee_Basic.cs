using System;
using Godot;

public partial class Attack_Melee_Basic : BaseAttack
{
    [Signal] public delegate void Signal_ReturnToNormalityBasicEventHandler();

    public override void _Ready()
    {
        base._Ready();
    }
    public override void EndAttack()
    {
        EmitSignal(SignalName.Signal_ReturnToNormalityBasic);
        base.EndAttack();
    }
}

