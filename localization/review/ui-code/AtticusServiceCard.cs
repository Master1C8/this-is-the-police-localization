using System;
using System.Collections.Generic;
using UnityEngine;

public class AtticusServiceCard : ServiceCardBase
{
	[SerializeField]
	private AtticusServices Service;

	protected override bool IsAvailable => GameManager.State.Atticus.CanBuyService(Service);

	protected override string Title => Service.GetTitle();

	protected override string Description => Service.GetDescription();

	protected override int Price => Service.GetPrice();

	protected override void OnYesClicked()
	{
		switch (Service)
		{
		case AtticusServices.BigParty:
			BaseWindowSingleton<CopSelectionWindow>.Instance.Show(Service.GetTitle(), Service.GetHint(), 8, currentShift: true, (Employee cop) => cop.IsWorkingToday && cop.Badges < 3 && !cop.IsGoingToBarbecue && !cop.IsGoingToAcademy && !cop.IsFired && !cop.IsDead, delegate(List<Employee> cops)
			{
				if (cops.Count > 0)
				{
					GameManager.State.Atticus.SendToParty(cops);
				}
				GoBack();
			});
			break;
		case AtticusServices.SafeFiring:
			BaseWindowSingleton<CopSelectionWindow>.Instance.Show(Service.GetTitle(), Service.GetHint(), 1, currentShift: true, (Employee cop) => cop.IsWorkingToday && cop.Badges < 3 && !cop.IsFired && !cop.IsDead && !cop.IsGoingToResign, delegate(List<Employee> cops)
			{
				if (cops.Count > 0)
				{
					GameManager.State.Atticus.FireSafely(cops[0]);
				}
				GoBack();
			});
			break;
		case AtticusServices.OfficerSlot:
			ShowMessage(Service.GetBuyMessage());
			GameManager.State.Atticus.BuyOfficerSlot();
			break;
		case AtticusServices.DetectiveSlot:
			ShowMessage(Service.GetBuyMessage());
			GameManager.State.Atticus.BuyDetectiveSlot();
			break;
		case AtticusServices.SecretAccount:
			BaseWindowSingleton<SecretAccountWindow>.Instance.Open();
			break;
		default:
			throw new ApplicationException("Invalid service: " + Service);
		}
	}
}
