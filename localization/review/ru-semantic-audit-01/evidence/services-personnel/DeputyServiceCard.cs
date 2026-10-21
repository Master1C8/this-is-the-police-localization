using System;
using System.Collections.Generic;
using UnityEngine;

public class DeputyServiceCard : ServiceCardBase
{
	[SerializeField]
	private DeputyServices Service;

	protected override bool IsAvailable => GameManager.State.Deputy.CanBuyService(Service);

	protected override string Title => Service.GetTitle();

	protected override string Description => Service.GetDescription();

	protected override int Price => Service.GetPrice();

	protected override void OnYesClicked()
	{
		switch (Service)
		{
		case DeputyServices.PoliceAcademy:
			BaseWindowSingleton<CopSelectionWindow>.Instance.Show(TextDatabase.GetLocalizedText("PoliceAcademyTitle"), TextDatabase.GetLocalizedText("PoliceAcademyHint"), 1, currentShift: true, (Employee cop) => cop.IsWorkingToday && !cop.IsGoingToBarbecue && !cop.IsGoingToAcademy && !cop.IsFired && !cop.IsDead, delegate(List<Employee> cops)
			{
				if (cops.Count > 0)
				{
					GameManager.State.Deputy.SendToAcademy(cops[0]);
				}
				GoBack();
			});
			break;
		case DeputyServices.Barbecue:
			BaseWindowSingleton<CopSelectionWindow>.Instance.Show(TextDatabase.GetLocalizedText("BarbecueTitle"), TextDatabase.GetLocalizedText("BarbecueHint"), 3, currentShift: true, (Employee cop) => cop.IsWorkingToday && !cop.IsGoingToBarbecue && !cop.IsGoingToAcademy && !cop.IsFired && !cop.IsDead, delegate(List<Employee> cops)
			{
				if (cops.Count > 0)
				{
					GameManager.State.Deputy.SendToBarbecue(cops);
				}
				GoBack();
			});
			break;
		case DeputyServices.HireSnitch:
			BaseWindowSingleton<CopSelectionWindow>.Instance.Show(TextDatabase.GetLocalizedText("HireSnitchTitle"), TextDatabase.GetLocalizedText("HireSnitchHint"), 1, currentShift: true, (Employee cop) => cop.IsWorkingToday && !cop.IsFired && !cop.IsDead, delegate(List<Employee> cops)
			{
				if (cops.Count > 0)
				{
					GameManager.State.Deputy.HireAsSnitch(cops[0]);
				}
				GoBack();
			});
			break;
		case DeputyServices.BuyNames:
			ShowMessage(TextDatabase.GetLocalizedText("DeputyBuyNamesMessage"));
			GameManager.State.Deputy.BuyNames();
			break;
		case DeputyServices.BuySilence:
			ShowMessage(TextDatabase.GetLocalizedText("DeputyBuySilenceMessage"));
			GameManager.State.Deputy.BuySilence();
			break;
		case DeputyServices.ConsultingDetective:
			ShowMessage(TextDatabase.GetLocalizedText("ConsultingDetectiveMessage"));
			GameManager.State.Deputy.BuyConsultingDetective();
			break;
		default:
			throw new ApplicationException("Invalid service: " + Service);
		}
	}
}
