using System;

public static class MafiaServicesExtensions
{
	public static int GetPrice(this MafiaServices service)
	{
		return service switch
		{
			MafiaServices.CrimeTrap => GameParametersDatabase.Instance.MafiaCrimeTrapPrice, 
			MafiaServices.InvestigationTrap => GameParametersDatabase.Instance.MafiaInvestigationTrapPrice, 
			MafiaServices.Threaten => GameParametersDatabase.Instance.MafiaThreatenPrice, 
			_ => throw new ApplicationException("Invalid mafia service: " + service), 
		};
	}

	public static string GetTitle(this MafiaServices service)
	{
		return service switch
		{
			MafiaServices.CrimeTrap => TextDatabase.GetLocalizedText("MafiaCrimeTrapTitle"), 
			MafiaServices.InvestigationTrap => TextDatabase.GetLocalizedText("MafiaInvestigationTrapTitle"), 
			MafiaServices.Threaten => TextDatabase.GetLocalizedText("MafiaThreatenTitle"), 
			_ => throw new ApplicationException("Invalid mafia service: " + service), 
		};
	}

	public static string GetDescription(this MafiaServices service)
	{
		return service switch
		{
			MafiaServices.CrimeTrap => TextDatabase.GetLocalizedText("MafiaCrimeTrapDescription"), 
			MafiaServices.InvestigationTrap => TextDatabase.GetLocalizedText("MafiaInvestigationTrapDescription"), 
			MafiaServices.Threaten => TextDatabase.GetLocalizedText("MafiaThreatenDescription"), 
			_ => throw new ApplicationException("Invalid mafia service: " + service), 
		};
	}
}
