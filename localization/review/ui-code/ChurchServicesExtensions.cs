using System;

public static class ChurchServicesExtensions
{
	public static int GetPrice(this ChurchServices service)
	{
		return service switch
		{
			ChurchServices.Bless => GameParametersDatabase.Instance.ChurchServiceBlessPrice, 
			ChurchServices.ForgiveSins => GameParametersDatabase.Instance.ChurchServiceForgiveSinsPrice, 
			ChurchServices.Burial => GameParametersDatabase.Instance.ChurchServiceBurialPrice, 
			ChurchServices.BurialInAbsentia => GameParametersDatabase.Instance.ChurchServiceBurialInAbsentiaPrice, 
			ChurchServices.Pray => GameParametersDatabase.Instance.ChurchServicePrayPrice, 
			ChurchServices.TouchRelic => GameParametersDatabase.Instance.ChurchServiceTouchRelicPrice, 
			ChurchServices.Homily => GameParametersDatabase.Instance.ChurchServiceHomilyPrice, 
			_ => throw new ApplicationException("Invalid service: " + service), 
		};
	}

	public static string GetTitle(this ChurchServices service)
	{
		return TextDatabase.GetLocalizedText(string.Concat("ChurchService", service, "Title"));
	}

	public static string GetDescription(this ChurchServices service)
	{
		return TextDatabase.GetLocalizedText(string.Concat("ChurchService", service, "Description"));
	}

	public static string GetBuyMessage(this ChurchServices service)
	{
		return TextDatabase.GetLocalizedText(string.Concat("ChurchService", service, "BuyMessage"));
	}
}
