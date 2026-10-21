using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BacklogMessageItem : ListUIItem
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Sender;

	[SerializeField]
	private Image ProgressIcon;

	[SerializeField]
	private Sprite FailSprite;

	[SerializeField]
	private Sprite SuccessSprite;

	[SerializeField]
	private Sprite InProgressSprite;

	private BacklogMessage message;

	public void Initialie(BacklogMessage message)
	{
		this.message = message;
		Title.text = message.Title;
		Sender.text = message.Sender;
		UpdateProgressIcon();
	}

	public void ShowMessage()
	{
		BaseWindowSingleton<GenericMessageWindow>.Instance.Show(message.Title, message.Sender, message.Text, message.ImagePath, message.AudioPath, saveTobacklog: false, null);
	}

	private void OnEnable()
	{
		UpdateProgressIcon();
	}

	private void UpdateProgressIcon()
	{
		if (message != null)
		{
			ProgressIcon.gameObject.SetActive(value: true);
			switch (message.Progress)
			{
			case BacklogItemProgress.None:
				ProgressIcon.gameObject.SetActive(value: false);
				break;
			case BacklogItemProgress.InProgress:
				ProgressIcon.sprite = InProgressSprite;
				break;
			case BacklogItemProgress.Success:
				ProgressIcon.sprite = SuccessSprite;
				break;
			case BacklogItemProgress.Fail:
				ProgressIcon.sprite = FailSprite;
				break;
			default:
				throw new ApplicationException("Invalid backlog progress: " + message.Progress);
			}
		}
	}
}
