using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CityHallRequestsWindow : BaseWindowSingleton<CityHallRequestsWindow>
{
	[SerializeField]
	private Button SendButton;

	[SerializeField]
	private TextMeshProUGUI DaysNote;

	[SerializeField]
	private TextMeshProUGUI DaysLeftText;

	private CityHallRequestCard[] cards;

	public override void Open()
	{
		base.Open();
		SendButton.interactable = false;
		DaysNote.gameObject.SetActive(!GameManager.State.CityHall.CanSendARequest);
		DaysLeftText.gameObject.SetActive(!GameManager.State.CityHall.CanSendARequest);
		if (!GameManager.State.CityHall.CanSendARequest)
		{
			DaysLeftText.text = string.Format(TextDatabase.GetLocalizedText("CityHallRequestDaysLeft"), GameManager.State.CityHall.DaysLeftToNextRequest);
		}
		cards = base.transform.GetComponentsInChildren<CityHallRequestCard>();
	}

	protected override void Update()
	{
		base.Update();
		if (cards == null || !GameManager.State.CityHall.CanSendARequest)
		{
			return;
		}
		bool interactable = false;
		for (int i = 0; i < cards.Length; i++)
		{
			if (cards[i].IsInteractable && cards[i].IsChecked)
			{
				interactable = true;
				break;
			}
		}
		SendButton.interactable = interactable;
	}

	public void OnSendButton()
	{
		Close();
		List<CityHallRequestTypes> list = new List<CityHallRequestTypes>();
		for (int i = 0; i < cards.Length; i++)
		{
			if (cards[i].IsChecked)
			{
				list.Add(cards[i].RequestType);
			}
		}
		GameManager.State.CityHall.SendARequest(list);
	}
}
