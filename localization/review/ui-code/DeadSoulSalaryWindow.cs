using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DeadSoulSalaryWindow : BaseWindowSingleton<DeadSoulSalaryWindow>
{
	[SerializeField]
	private DeadSoulMoneyAnimator MoneyAnimator;

	[SerializeField]
	private TextMeshProUGUI ShareButtonText;

	private List<Employee> deadSouls;

	private Action takeEverythingCallback;

	private Action shareCallback;

	public void Show(List<Employee> deadSouls, Action takeEverythingCallback, Action shareCallback)
	{
		this.deadSouls = deadSouls;
		this.takeEverythingCallback = takeEverythingCallback;
		this.shareCallback = shareCallback;
		Open();
		StartCoroutine(Initialize());
	}

	private IEnumerator Initialize()
	{
		ShareButtonText.text = string.Format(TextDatabase.GetLocalizedText("LootShareButton"), GameParametersDatabase.Instance.DeadSoulSharePercentage);
		yield return new WaitForSeconds(0.5f);
		foreach (Employee soul in deadSouls)
		{
			MoneyAnimator.AddAmount(soul.Surname, soul.OutstandingSalary);
			yield return new WaitForSeconds(1f);
		}
		MoneyAnimator.ShowTotal();
		yield return 0;
	}

	public void TakeEverything()
	{
		takeEverythingCallback();
		Close();
	}

	public void ShareWithPersonnel()
	{
		shareCallback();
		Close();
	}
}
