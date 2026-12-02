using Godot;
using System;

public partial class Debug_RangerUI : VBoxContainer
{
	[Export] public Character_Ranger ranger;
	[Export] public Label mainAttackChargeTime;
	[Export] public Label ultimateDUrationTimer;
	public Timer UltimateTimer;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		ranger.Signal_StatChangeAplied += On_Ultimate;
		
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		float chargePercent = ((ranger.main_MaxChargeTime - (float)ranger.main_ChargeTimer.TimeLeft) / ranger.main_MaxChargeTime) * 100;
		mainAttackChargeTime.Text = "Carga de Ataque: " + chargePercent.ToString() + "%";

		if (UltimateTimer != null)
		{	
			ultimateDUrationTimer.Text = "Tiempo restante de Ulti: " + UltimateTimer.TimeLeft;
		}
		else
		{
			ultimateDUrationTimer.Text = "";
		}
		
	}

	public void On_Ultimate(StatChangeResource resource, Timer timer)
	{
		if (resource == ranger.ultimateBuff)
		{
			//UltimateTimer = timer;
		}
	}
}
