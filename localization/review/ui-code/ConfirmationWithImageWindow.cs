using System;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ConfirmationWithImageWindow : BaseWindowSingleton<ConfirmationWithImageWindow>
{
	[SerializeField]
	private SVGImage SVGImage;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI Sender;

	[SerializeField]
	private Button YesButton;

	[SerializeField]
	private TextMeshProUGUI YesText;

	[SerializeField]
	private TextMeshProUGUI NoText;

	[SerializeField]
	private GameObject NotEnoughMoneyMessage;

	private Action<bool> callback;

	private bool accepted;

	public void Show(string title, string sender, string message, string imagePath, int neededMoney, string customYesText, string customNoText, Action<bool> callback)
	{
		this.callback = callback;
		SVGImage.vectorGraphics = Resources.Load<SVGAsset>(imagePath);
		Title.text = title;
		Message.text = message;
		Sender.text = sender;
		Sender.transform.parent.parent.gameObject.SetActive(!string.IsNullOrEmpty(sender));
		YesButton.interactable = GameManager.State.Jack.Money >= neededMoney;
		NotEnoughMoneyMessage.SetActive(!YesButton.interactable);
		string text = TextDatabase.GetLocalizedText("Yes");
		if (!string.IsNullOrEmpty(customYesText))
		{
			text = customYesText;
		}
		if (neededMoney > 0)
		{
			YesText.text = text + " (" + TextFormatter.Money(neededMoney) + ")";
		}
		else
		{
			YesText.text = text;
		}
		string text2 = TextDatabase.GetLocalizedText("No");
		if (!string.IsNullOrEmpty(customNoText))
		{
			text2 = customNoText;
		}
		NoText.text = text2;
		Open();
	}

	public void OnYes()
	{
		accepted = true;
		Close();
	}

	public void OnNo()
	{
		accepted = false;
		Close();
	}

	protected override void OnClose()
	{
		base.OnClose();
		callback(accepted);
		callback = null;
	}
}
