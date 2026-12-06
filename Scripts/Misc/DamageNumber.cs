using Godot;
using System;

public partial class DamageNumber : Marker3D
{
	[Export] public Label3D label;
	private float damageValue = 0;
	
	private Timer aliveTimer = new Timer();
	private float aliveTime = 1;
	private float textOffsetHeight = 0;
	private float textOffsetHorizontalAngle = 180;
	private float textOffsetHorizontalDistance = -3;

	public override void _Ready()
	{	
		label.Text = damageValue.ToString();

		AddChild(aliveTimer);
			aliveTimer.WaitTime = aliveTime;
			aliveTimer.OneShot = true;
			aliveTimer.Timeout += Die;
			aliveTimer.Start();

		Tween tween = GetTree().CreateTween();

		Vector3 offset = new Vector3(Mathf.Sin(-textOffsetHorizontalAngle) * -textOffsetHorizontalDistance, textOffsetHeight, Mathf.Cos(-textOffsetHorizontalAngle) * -textOffsetHorizontalDistance) ;

		tween.TweenProperty(this, "position", offset, 0.1);
	}

	public void Setup(float damage, Vector3 angle, CollisionShape3D shape)
	{
		damageValue = MathF.Round(damage, 1, MidpointRounding.ToZero);
		textOffsetHorizontalAngle = Mathf.Atan2(angle.X, -angle.Z);;

		if (shape.Shape is BoxShape3D)
		{
			BoxShape3D boxShape = (BoxShape3D) shape.Shape;
			textOffsetHeight = boxShape.Size.Y / 2;
			textOffsetHorizontalDistance = boxShape.Size.Y / 2;
		}
		if (shape.Shape is SphereShape3D)
		{
			SphereShape3D sphereShape = (SphereShape3D) shape.Shape;
			textOffsetHeight = sphereShape.Radius / 1.3f;
			textOffsetHorizontalDistance = sphereShape.Radius * 2.5f;
		}
		if (shape.Shape is CapsuleShape3D)
		{
			CapsuleShape3D capsuleShape = (CapsuleShape3D) shape.Shape;
			textOffsetHeight = capsuleShape.Height;
			textOffsetHorizontalDistance = capsuleShape.Radius;
		}
	
	}

	private void Die()
	{
		QueueFree();
	}
}
