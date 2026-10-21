using System;

public static class SwatUpdateTypesExtensions
{
	public static string GetDescription(this SwatUpdateTypes upgrade, int level)
	{
		return upgrade switch
		{
			SwatUpdateTypes.Effectiveness => string.Format(TextDatabase.GetLocalizedText("SwatUpgradeEffectivenessDescription"), (float)level * GameParametersDatabase.Instance.SwatEffectivenessUpgrade), 
			SwatUpdateTypes.Endurance => string.Format(TextDatabase.GetLocalizedText("SwatUpgradeEnduranceDescription"), level + 1), 
			_ => throw new ApplicationException("Invalid Swat upgrade: " + upgrade), 
		};
	}

	public static void Execute(this SwatUpdateTypes upgrade)
	{
		switch (upgrade)
		{
		case SwatUpdateTypes.Effectiveness:
			GameManager.State.Swat.UpgradePower();
			break;
		case SwatUpdateTypes.Endurance:
			GameManager.State.Swat.UpgradeEndurance();
			break;
		default:
			throw new ApplicationException("Invalid Swat upgrade: " + upgrade);
		}
	}
}
