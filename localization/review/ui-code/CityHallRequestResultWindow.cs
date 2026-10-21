using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CityHallRequestResultWindow : BaseWindowSingleton<CityHallRequestResultWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private Image Image;

	[SerializeField]
	private TextMeshProUGUI RequestTitle;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private GameObject ProceedButton;

	[SerializeField]
	private GameObject CloseButton;

	private Action closedCallback;

	private List<CityHallRequestTypes> requests;

	private CityHallRequestTypes request;

	private bool approved;

	public void Show(List<CityHallRequestTypes> requests, bool approved, Action callback = null)
	{
		closedCallback = callback;
		this.requests = requests;
		request = requests[0];
		this.requests.RemoveAt(0);
		this.approved = approved;
		Open();
		Initialize();
	}

	private void Initialize()
	{
		RequestTitle.text = request.GetTitle();
		if (approved)
		{
			if (request != CityHallRequestTypes.SwatUpgrade)
			{
				request.ExecuteRequest();
			}
			Title.text = TextDatabase.GetLocalizedText("CityHallRequestApproved");
			Image.sprite = Resources.Load<Sprite>("Messages/RequestApproved");
			Message.text = string.Format(request.GetApproveMessage(), TextFormatter.Money(GameManager.State.Jack.Salary));
			ProceedButton.SetActive(value: true);
			CloseButton.SetActive(value: false);
		}
		else
		{
			Title.text = TextDatabase.GetLocalizedText("CityHallRequestDenied");
			Image.sprite = Resources.Load<Sprite>("Messages/RequestDenied");
			Message.text = TextDatabase.GetLocalizedText("CityHallRequestDeniedMessage");
			ProceedButton.SetActive(value: false);
			CloseButton.SetActive(value: true);
		}
	}

	protected override void OnClose()
	{
		if (requests == null)
		{
			return;
		}
		if (approved)
		{
			switch (request)
			{
			case CityHallRequestTypes.NewOfficer:
				BaseWindowSingleton<PoliceStationWindow>.Instance.ShowLabourMarket();
				break;
			case CityHallRequestTypes.NewDetective:
				BaseWindowSingleton<PoliceStationWindow>.Instance.ShowLabourMarket();
				break;
			case CityHallRequestTypes.SwatUpgrade:
				BaseWindowSingleton<SwatUpgradeWindow>.Instance.Open();
				break;
			default:
				throw new ApplicationException("Invalid City Hall request: " + request);
			case CityHallRequestTypes.SalaryIncrease:
				break;
			}
		}
		if (requests.Count > 0)
		{
			Show(requests, approved, closedCallback);
			return;
		}
		Action action = closedCallback;
		if (action != null)
		{
			closedCallback = null;
			action();
		}
	}
}
