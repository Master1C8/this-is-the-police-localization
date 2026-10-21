using System;

public static class LabourUnionServicesExtensions
{
	public static int GetPrice(this LabourUnionServices service)
	{
		return service switch
		{
			LabourUnionServices.PoliticalViews => GameParametersDatabase.Instance.LabourUnionServicePoliticalViewsPrice, 
			LabourUnionServices.NoMunicipal => GameParametersDatabase.Instance.LabourUnionServiceNoMunicipalPrice, 
			LabourUnionServices.FireIllegally => GameParametersDatabase.Instance.LabourUnionServiceFireIllegallyPrice, 
			LabourUnionServices.HireSnitch => GameParametersDatabase.Instance.LabourUnionServiceHireSnitchPrice, 
			_ => throw new ApplicationException("Invalid service: " + service), 
		};
	}

	public static string GetTitle(this LabourUnionServices service)
	{
		return TextDatabase.GetLocalizedText(string.Concat("LabourUnionService", service, "Title"));
	}

	public static string GetDescription(this LabourUnionServices service)
	{
		return TextDatabase.GetLocalizedText(string.Concat("LabourUnionService", service, "Description"));
	}

	public static string GetBuyMessage(this LabourUnionServices service)
	{
		return TextDatabase.GetLocalizedText(string.Concat("LabourUnionService", service, "BuyMessage"));
	}
}
