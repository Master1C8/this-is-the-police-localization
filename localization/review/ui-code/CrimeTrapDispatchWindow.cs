using System.Collections.Generic;
using UnityEngine;

public class CrimeTrapDispatchWindow : DispatchWindowSingletone<CrimeTrapDispatchWindow>
{
	[SerializeField]
	private SmartAssCopsWindow SmartAssWindow;

	private CrimeTrap trap;

	protected override void OnInitialize(Assignment assignment)
	{
		trap = assignment as CrimeTrap;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < trap.MaxCops;
		}
	}

	protected override bool OnSendPressed()
	{
		if (GameManager.State.Day >= GameParametersDatabase.Instance.SmartAssStartingDay && GameManager.State.Employees.TeamLoyalty <= GameParametersDatabase.Instance.SmartAssMaxTL)
		{
			int num = 0;
			if (trap.MaxCops > 5)
			{
				num = 3;
			}
			else if (trap.MaxCops > 1)
			{
				num = 2;
			}
			List<Resource> selectedResources = GetSelectedResources();
			List<Resource> list = selectedResources.FindAll((Resource r) => r.Type == ResourceTypes.Officer);
			if (list.Count < num)
			{
				Employee cop = list[0] as Employee;
				Employee cop2 = ((list.Count <= 1) ? null : (list[1] as Employee));
				DeactivateCardList();
				SmartAssWindow.Show(cop, cop2, base.ActivateCardList);
				return false;
			}
		}
		return true;
	}
}
