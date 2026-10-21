using System.Collections.Generic;
using UnityEngine;

public class LabourUnionServiceCard : ServiceCardBase
{
	[SerializeField]
	private LabourUnionServices Service;

	protected override bool IsAvailable => GameManager.State.LabourUnion.CanBuySerive(Service);

	protected override string Title => Service.GetTitle();

	protected override string Description => Service.GetDescription();

	protected override int Price => Service.GetPrice();

	protected override void OnYesClicked()
	{
		if (Service == LabourUnionServices.HireSnitch)
		{
			BaseWindowSingleton<CopSelectionWindow>.Instance.Show(TextDatabase.GetLocalizedText("HireSnitchTitle"), TextDatabase.GetLocalizedText("HireSnitchHint"), 1, currentShift: true, (Employee cop) => cop.IsWorkingToday && !cop.IsFired && !cop.IsDead, delegate(List<Employee> cops)
			{
				if (cops.Count > 0)
				{
					GameManager.State.LabourUnion.HireAsSnitch(cops[0]);
				}
				GoBack();
			});
		}
		else
		{
			GameManager.State.LabourUnion.BuyService(Service);
			ShowMessage(Service.GetBuyMessage());
		}
	}
}
