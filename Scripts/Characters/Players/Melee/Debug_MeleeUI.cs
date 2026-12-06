using Godot;
using System;

public partial class Debug_MeleeUI : VBoxContainer
{
	[Export] public Character_Melee character;
	[Export] public Label currentAttackStateLabel;
	[Export] public Label mainAttackStep;
	[Export] public Label cooldowns;

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		currentAttackStateLabel.Text = "Current State: " + character.currentAttackState.ToString();
		mainAttackStep.Text = "Combo del Ataque principal: " + character.main_ComboIndex.ToString();
		
		cooldowns.Text =
		"Main Attack Cooldown: " + character.main_CooldownTimer.TimeLeft +
		"\nSkill Attack Cooldown: " + character.skill_CooldownTimer.TimeLeft +
		"\nMovement Skill Cooldown: " + character.movement_CooldownTimer.TimeLeft +
		"\nUltimate Cooldown: " + character.ultimate_CooldownTimer.TimeLeft;
	}
}
