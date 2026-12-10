using Godot;
using System;

[GlobalClass]
public partial class BaseEffect : Resource
{
	protected BaseCharacter targetCharacter;
	[Export] protected float effectDuration; /// La duracion del efecto. Si es igual o menor a 0, el efecto permanecera permanentemente, y se tendra que eliminar manualmente.
	[Export] protected bool oneshot = false; /// Si el efecto se aplica una sola vez.
	protected Timer effectTimer = new Timer(); /// El Timer del efecto. Se inicializa automaticamente en Ready.
	protected bool effectActive; /// Determina si el efecto esta activo o no. Si no esta activo, no se ejecutara el codigo del efecto.

	/// <summary>
	/// Inicializa el tiempo de duracion del efecto. Los hijos pueden sobreescribirlo y anadir lo que necesiten.
	/// </summary>
	public virtual void Setup()
	{
		if (effectDuration > 0)
		{
			effectTimer.WaitTime = effectDuration;
			effectTimer.OneShot = true;
			effectTimer.Autostart = true;
			effectTimer.Timeout += EndEffect;

			if (!effectTimer.IsInsideTree())
				targetCharacter.AddChild(effectTimer);

		}

		effectActive = true;
	}

	/// <summary>
	/// Este metodo se encarga de aplicar el efecto. Se llama todos los frames en los personajes con el efecto aplicado.
	/// </summary>
	public virtual void RunEffect()
	{
		if (oneshot)
		{
			EndEffect();
		}
	}

	/// <summary>
	/// Elimina el efecto de el personaje que lo tiene asignado, y luego se destruye. Nota: Es muy importante eliminar todo Nodo que se anade en este script, como Timers o lo que sea, ya que al ser un Resource y no un Node no se eliminan solos.
	/// </summary>
	public virtual void EndEffect()
	{
		effectTimer.QueueFree();

		targetCharacter.RemoveEffect(this);
		Dispose();
	}

	public virtual void AssignCharacter(BaseCharacter character)
	{
		targetCharacter = character;
	}
}
