using System;

public static class DeputyServicesExtensions
{
	public static int GetPrice(this DeputyServices service)
	{
		return service switch
		{
			DeputyServices.PoliceAcademy => GameParametersDatabase.Instance.PoliceAcademyPrice, 
			DeputyServices.Barbecue => GameParametersDatabase.Instance.BarbecuePrice, 
			DeputyServices.HireSnitch => GameParametersDatabase.Instance.HireSnitchPrice, 
			DeputyServices.BuyNames => GameParametersDatabase.Instance.BuyNamesPrice, 
			DeputyServices.BuySilence => GameParametersDatabase.Instance.BuySilencePrice, 
			DeputyServices.ConsultingDetective => GameParametersDatabase.Instance.ConsultingDetectivePrice, 
			_ => throw new ApplicationException("Invalid deputy service: " + service), 
		};
	}

	public static string GetTitle(this DeputyServices service)
	{
		switch (service)
		{
		case DeputyServices.PoliceAcademy:
		case DeputyServices.Barbecue:
		case DeputyServices.HireSnitch:
		case DeputyServices.BuyNames:
		case DeputyServices.BuySilence:
		case DeputyServices.ConsultingDetective:
			return TextDatabase.GetLocalizedText(string.Concat(service, "Title"));
		default:
			throw new ApplicationException("Invalid deputy service: " + service);
		}
	}

	public static string GetDescription(this DeputyServices service)
	{
		switch (service)
		{
		case DeputyServices.PoliceAcademy:
		case DeputyServices.Barbecue:
		case DeputyServices.HireSnitch:
		case DeputyServices.BuyNames:
		case DeputyServices.BuySilence:
		case DeputyServices.ConsultingDetective:
			return TextDatabase.GetLocalizedText(string.Concat(service, "Description"));
		default:
			throw new ApplicationException("Invalid deputy service: " + service);
		}
	}
}
