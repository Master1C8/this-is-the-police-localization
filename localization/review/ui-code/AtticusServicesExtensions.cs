using System;

public static class AtticusServicesExtensions
{
	public static int GetPrice(this AtticusServices service)
	{
		return service switch
		{
			AtticusServices.BigParty => GameParametersDatabase.Instance.AtticusServiceBigPartyPrice, 
			AtticusServices.SafeFiring => GameParametersDatabase.Instance.AtticusServiceSafeFiringPrice, 
			AtticusServices.OfficerSlot => GameParametersDatabase.Instance.AtticusServiceOfficerSlotPrice, 
			AtticusServices.DetectiveSlot => GameParametersDatabase.Instance.AtticusServiceDetectiveSlotPrice, 
			AtticusServices.SecretAccount => 0, 
			_ => throw new ApplicationException("Invalid Atticus service: " + service), 
		};
	}

	public static string GetTitle(this AtticusServices service)
	{
		switch (service)
		{
		case AtticusServices.BigParty:
		case AtticusServices.SafeFiring:
		case AtticusServices.OfficerSlot:
		case AtticusServices.DetectiveSlot:
		case AtticusServices.SecretAccount:
			return TextDatabase.GetLocalizedText(string.Concat("AtticusService", service, "Title"));
		default:
			throw new ApplicationException("Invalid Atticus service: " + service);
		}
	}

	public static string GetDescription(this AtticusServices service)
	{
		switch (service)
		{
		case AtticusServices.BigParty:
		case AtticusServices.SafeFiring:
		case AtticusServices.OfficerSlot:
		case AtticusServices.DetectiveSlot:
		case AtticusServices.SecretAccount:
			return TextDatabase.GetLocalizedText(string.Concat("AtticusService", service, "Description"));
		default:
			throw new ApplicationException("Invalid Atticus service: " + service);
		}
	}

	public static string GetHint(this AtticusServices service)
	{
		switch (service)
		{
		case AtticusServices.BigParty:
		case AtticusServices.SafeFiring:
		case AtticusServices.OfficerSlot:
		case AtticusServices.DetectiveSlot:
		case AtticusServices.SecretAccount:
			return TextDatabase.GetLocalizedText(string.Concat("AtticusService", service, "Hint"));
		default:
			throw new ApplicationException("Invalid Atticus service: " + service);
		}
	}

	public static string GetBuyMessage(this AtticusServices service)
	{
		switch (service)
		{
		case AtticusServices.BigParty:
		case AtticusServices.SafeFiring:
		case AtticusServices.OfficerSlot:
		case AtticusServices.DetectiveSlot:
		case AtticusServices.SecretAccount:
			return TextDatabase.GetLocalizedText(string.Concat("AtticusService", service, "BuyMessage"));
		default:
			throw new ApplicationException("Invalid Atticus service: " + service);
		}
	}
}
