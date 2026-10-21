using System;
using SVGImporter;
using TMPro;
using UnityEngine;

public class SerialKillerMessageWindow : BaseWindowSingleton<SerialKillerMessageWindow>
{
	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private SVGImage Card;

	[SerializeField]
	private GameObject ChoiceButtons;

	[SerializeField]
	private GameObject NormalButtons;

	[NonSerialized]
	private SerialKillerMurder murder;

	private Action closeCallback;

	private bool keepClue;

	public void Show(SerialKillerMurder murder, Action callback)
	{
		closeCallback = callback;
		this.murder = murder;
		Message.text = murder.Message;
		Card.vectorGraphics = murder.CardImage;
		keepClue = false;
		if (murder.Number == 1)
		{
			ChoiceButtons.SetActive(value: true);
			NormalButtons.SetActive(value: false);
		}
		else
		{
			ChoiceButtons.SetActive(value: false);
			NormalButtons.SetActive(value: true);
		}
		Open();
	}

	public void KeepClue()
	{
		keepClue = true;
		Close();
	}

	public void ShareClue()
	{
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("DentistShareClueConfirmation1"), delegate(bool yes1)
		{
			if (yes1)
			{
				BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("DentistShareClueConfirmation2"), delegate(bool flag)
				{
					if (flag)
					{
						keepClue = false;
						Close();
					}
				});
			}
		});
	}

	protected override void OnClose()
	{
		base.OnClose();
		if (murder.Number == 1)
		{
			if (keepClue)
			{
				GameManager.State.SerialKiller.SelectARatCop();
			}
			else
			{
				GameManager.State.SerialKiller.IsCollaboaratingWithFeds = true;
			}
		}
		if (closeCallback != null)
		{
			closeCallback();
			closeCallback = null;
		}
	}
}
