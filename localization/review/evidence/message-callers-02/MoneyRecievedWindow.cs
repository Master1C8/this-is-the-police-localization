using System;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MoneyRecievedWindow : BaseWindowSingleton<MoneyRecievedWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Sender;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI Money;

	[SerializeField]
	private Image Image;

	[SerializeField]
	private SVGImage VectorImage;

	[SerializeField]
	private AudioSource EffectAudioSource;

	private Action callback;

	public void ShowSalary(int salary)
	{
		Show(TextDatabase.GetLocalizedText("SalaryTitle"), TextDatabase.GetLocalizedText("SalarySender"), TextDatabase.GetLocalizedText("SalaryMessage"), "Messages/LegalMoney", salary, "Sounds/Salary");
	}

	public void ShowAssignmentReward(MafiaAssignment assignment)
	{
		Show(TextDatabase.GetLocalizedText("MafiaAssignmentRewardTitle"), assignment.From, TextDatabase.GetLocalizedText("MafiaAssignmentRewardMessage"), "Messages/IllegalMoney", assignment.Reward, "Sounds/Illegal Money");
	}

	public void Show(string title, string sender, string message, string imagePath, int money, string audio, Action callback = null)
	{
		this.callback = callback;
		Open();
		Title.text = title;
		Sender.text = sender;
		Message.text = message;
		SVGAsset sVGAsset = Resources.Load<SVGAsset>(imagePath);
		if (sVGAsset != null)
		{
			VectorImage.gameObject.SetActive(value: true);
			Image.gameObject.SetActive(value: false);
			VectorImage.vectorGraphics = sVGAsset;
		}
		else
		{
			VectorImage.gameObject.SetActive(value: false);
			Image.gameObject.SetActive(value: true);
			Image.sprite = Resources.Load<Sprite>(imagePath);
		}
		Money.text = TextFormatter.Money(money);
		if (!string.IsNullOrEmpty(audio))
		{
			Resources.Load<AudioClip>(audio).Play(EffectAudioSource);
		}
	}

	protected override void OnClose()
	{
		base.OnClose();
		Action action = callback;
		callback = null;
		action?.Invoke();
	}
}
