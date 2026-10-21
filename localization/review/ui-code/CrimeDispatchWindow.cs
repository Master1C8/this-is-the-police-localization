using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CrimeDispatchWindow : DispatchWindowSingletone<CrimeDispatchWindow>
{
	[SerializeField]
	private GenericTutorialWindow CiPTutorialWindow;

	[SerializeField]
	private GenericTutorialWindow PaddyWagonTutorialWindow;

	[SerializeField]
	private SmartAssCopsWindow SmartAssWindow;

	private Crime crime;

	private bool tutorialShown;

	protected override void OnInitialize(Assignment assignment)
	{
		crime = assignment as Crime;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < crime.MaxCops;
		}
		base.SwatSlot.SlotEnabled = crime.CanSendSwat;
		base.PaddyWagonSlot.SlotEnabled = crime.CanSendPaddyWagon;
	}

	protected override void OnOpen()
	{
		StartCoroutine(ShowTutorial());
		base.OnOpen();
	}

	protected override bool OnSendPressed()
	{
		if (GameManager.State.Day >= GameParametersDatabase.Instance.SmartAssStartingDay && GameManager.State.Employees.TeamLoyalty <= GameParametersDatabase.Instance.SmartAssMaxTL)
		{
			int num = 0;
			if (crime.MaxCops > 5)
			{
				num = 3;
			}
			else if (crime.MaxCops > 1)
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

	private IEnumerator ShowTutorial()
	{
		if (!GameSettings.Current.Tutorial.IsEnabled || tutorialShown || GameManager.State.IsSandbox)
		{
			yield break;
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.GameIntroductionDay)
		{
			tutorialShown = true;
			CiPTutorialWindow.Show(delegate
			{
				ActivateCardList();
			});
			yield return new WaitForSeconds(0.5f);
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.PaddyWagonIntroductionDay && (base.Assignment as Crime).CanSendPaddyWagon)
		{
			tutorialShown = true;
			PaddyWagonTutorialWindow.Show(delegate
			{
				ActivateCardList();
			});
			yield return new WaitForSeconds(0.5f);
		}
	}
}
