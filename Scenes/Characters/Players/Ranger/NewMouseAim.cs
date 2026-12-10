using Godot;
using System;

public partial class NewMouseAim : Sprite3D
{
	[Export] public Camera3D camera;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		Vector2 mousePos = GetViewport().GetMousePosition();
		Vector3 from = camera.ProjectRayOrigin(mousePos);

		Vector3 to = from + camera.ProjectRayNormal(mousePos) * 1000;
		
		var space = GetWorld3D().DirectSpaceState;

		var rayQuery = new PhysicsRayQueryParameters3D();
		rayQuery.From = from;
		rayQuery.To = to;

		var result = space.IntersectRay(rayQuery);

		//GD.Print(result);

		if (result.Count != 0)
		{
			Vector3 rayPosition = (Vector3) result["position"];

			Position = new Vector3(rayPosition.X, rayPosition.Y + 0.5f, rayPosition.Z);
		}
	}
}
