using Godot;
using System;

public partial class Character_Ranger_Animator : Node
{
	[Export] private CharacterBody3D character;
    [Export] private AnimationPlayer animation;
    private string direction = "";

    public override void _Ready()
	{
		
	}

    public override void _Process(double delta)
    {
        Vector3 vel = character.Velocity;
        bool movement = new Vector2(vel.X, vel.Z).Length() > 0.1f;

        if (movement)
        {
            direction = GetDirection(vel);
    		Play($"Walking_{direction}");
        }
        else
        {
            Play("Idle");
        }
    }

    private void Play(string nombre)
    {
        if (animation.CurrentAnimation != nombre)
		{
            animation.Play(nombre);
		}
    }
	private static string GetDirection(Vector3 vel)
	{
		if (Mathf.Abs(vel.X) > Mathf.Abs(vel.Z))
		{
			return vel.X > 0 ? "Right" : "Left";
		}
		return vel.Z > 0 ? "Down" : "Up";
	}
}
