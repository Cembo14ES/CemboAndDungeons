using Godot;
using System;

public partial class Debug_RangerUI : VBoxContainer
{
	[Export] public Character_Ranger character;
	[Export] public Label currentAttackStateLabel;
	[Export] public Label mainAttackChargeTime;
	[Export] public Label ultimateDUrationTimer;
	[Export] public Label cooldowns;
	public Timer UltimateTimer;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		character.Signal_StatChangeAplied += On_Ultimate;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		currentAttackStateLabel.Text = "Current State: " + character.currentAttackState.ToString();

		float chargePercent = ((character.main_MaxChargeTime - (float)character.main_ChargeTimer.TimeLeft) / character.main_MaxChargeTime) * 100;
		mainAttackChargeTime.Text = "Carga de Ataque: " + chargePercent.ToString() + "%";

		if (UltimateTimer != null)
		{
			ultimateDUrationTimer.Text = "Tiempo restante de Ulti: " + UltimateTimer.TimeLeft;
		}
		else
		{
			ultimateDUrationTimer.Text = "";
		}

		cooldowns.Text =
		"Main Attack Cooldown: " + character.main_CooldownTimer.TimeLeft +
		"\nSkill Attack Cooldown: " + character.skill_CooldownTimer.TimeLeft +
		"\nMovement Skill Cooldown: " + character.movement_CooldownTimer.TimeLeft +
		"\nUltimate Cooldown: " + character.ultimate_CooldownTimer.TimeLeft;
	}

	public void On_Ultimate(StatusEffect resource, Timer timer)
	{
		if (resource == character.ultimate_Buff)
		{
			//UltimateTimer = timer;
		}
	}
}
