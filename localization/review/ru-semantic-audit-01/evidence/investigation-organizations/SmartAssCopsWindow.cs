using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SmartAssCopsWindow : BaseWindow
{
	[SerializeField]
	private Image Portrait1;

	[SerializeField]
	private Image PortraitBackground1;

	[SerializeField]
	private Image Portrait2;

	[SerializeField]
	private Image PortraitBackground2;

	[SerializeField]
	private TextMeshProUGUI Names;

	[SerializeField]
	private TextMeshProUGUI Message;

	private Action callback;

	public void Show(Employee cop1, Employee cop2, Action callback)
	{
		this.callback = callback;
		Portrait1.sprite = cop1.Portrait;
		PortraitBackground1.color = cop1.GetKnownPoliticalView(isCandidate: false).GetColor();
		Names.text = cop1.Surname;
		if (cop2 == null)
		{
			PortraitBackground2.gameObject.SetActive(value: false);
			Message.text = TextDatabase.GetLocalizedText("SmartAssMessage1");
		}
		else
		{
			PortraitBackground2.gameObject.SetActive(value: true);
			Portrait2.sprite = cop2.Portrait;
			PortraitBackground2.color = cop2.GetKnownPoliticalView(isCandidate: false).GetColor();
			TextMeshProUGUI names = Names;
			names.text = names.text + ", " + cop2.Surname;
			Message.text = TextDatabase.GetLocalizedText("SmartAssMessage2");
		}
		base.Open();
	}

	protected override void OnClose()
	{
		base.OnClose();
		callback();
		callback = null;
	}
}
