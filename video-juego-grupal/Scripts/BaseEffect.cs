using Godot;
using System;

public partial class BaseEffect : Node
{

	/// <summary> La duracion del efecto. Si es igual o menor a 0, el efecto solo se ejecutara una vez. </summary>
	[Export] protected float effectDuration; 

	/// <summary> El Timer del efecto. Se inicializa automaticamente en Ready</summary>
	protected Timer effectTimer = new Timer();

	/// <summary> Determina si el efecto esta activo o no. Si no esta activo, no se ejecutara el codigo del efecto. </summary>
	protected bool effectActive;
	protected bool oneshot = false;

	/// <summary>
	/// Inicializa el tiempo de duracion del efecto. Los hijos pueden sobreescribirlo y anadir lo que necesiten.
	/// </summary>
	public override void _Ready()
	{
		if (effectDuration > 0)
		{
			effectTimer.WaitTime = effectDuration;
			effectTimer.OneShot = true;
			effectTimer.Autostart = true;
			effectTimer.Timeout += EndEffect;

			if (!effectTimer.IsInsideTree())
			{
				AddChild(effectTimer);
			}
		}
		else
		{
			oneshot = true;
		}

		effectActive = true;
	}

	public override void _Process(double delta)
	{
		if (effectActive)
		{
			RunEffect();
		}

		if (oneshot)
		{
			EndEffect();
		}
	}

	protected virtual void RunEffect()
	{

	}

	protected virtual void EndEffect()
	{
		QueueFree();
	}
}
