using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

public class Riot : Assignment
{
	private SpecialEventData data;

	private Action<bool> doneCallback;

	private bool obeyedTextQuest;

	private float remainingTime;

	private bool openedDispatch;

	public override string Title => SpecialEvent.Title;

	public override string Description => TextDatabase.GetLocalizedText(data.Id + "_CIP");

	public override Sprite Image => SpecialEventDatabase.GetMainImage(data.Id);

	public override bool IsCritical => remainingTime <= 1f;

	public override bool TimedOut => openedDispatch;

	public override bool CanDieOnTheRoad => false;

	[XmlIgnore]
	public Sprite TextQuestImage => SpecialEventDatabase.GetTextQuestImage(data.Id);

	public int NumNeededCops => data.MaxCops;

	public bool ShouldSendSwat => data.Swat;

	public bool ShouldSendPaddyWagon => data.PaddyWagon;

	[XmlIgnore]
	public SpecialEvent SpecialEvent { get; internal set; }

	public string QuestText => TextDatabase.GetLocalizedText(data.Id + "_QUEST");

	public Riot(SpecialEventData data, SpecialEvent specialEvent, Action<bool> doneCallback)
	{
		this.doneCallback = doneCallback;
		this.data = data;
		SpecialEvent = specialEvent;
		remainingTime = 5f;
		base.Location = new Location(LocationDatabase.Instance[data.LocationId]);
	}

	public override void RefuseToSendOfficers()
	{
		GameManager.State.CityHall.Loyalty += data.CiPDenyCHL;
		doneCallback(obj: false);
		doneCallback = null;
		ShowDissapointmentMessage();
	}

	protected override void OnOfficersSent()
	{
		List<Employee> sortedEmployeeList = GetSortedEmployeeList(onlyFromThisShift: true);
		SpecialEvent.SetOfficerToBlame(sortedEmployeeList[sortedEmployeeList.Count - 1]);
		if (data.Day < GameParametersDatabase.Instance.SecondBlackoutEndDay)
		{
			BaseWindowSingleton<TotemShopWindow>.Instance.Show(SpecialEvent);
		}
	}

	protected override void OnOfficersArrived()
	{
		BaseWindowSingleton<RiotTextQuestWindow>.Instance.Show(this, delegate(int index)
		{
			if (index == 0)
			{
				obeyedTextQuest = true;
				GameManager.State.Newspapers.OnSpecialEventAction(data.Id, EventActions.ObeyedCityHall);
				doneCallback(obj: true);
				doneCallback = null;
				MyAnalytics.CustomEvent("SpecialEventObeyedCH_" + data.Id);
			}
			else
			{
				obeyedTextQuest = false;
				doneCallback(obj: false);
				doneCallback = null;
				MyAnalytics.CustomEvent("SpecialEventDisobeyedCH_" + data.Id);
			}
			if (obeyedTextQuest)
			{
				if (SpecialEvent.HasHearing)
				{
					string localizedText = TextDatabase.GetLocalizedText("ProsecutorOffice");
					MessageList.Instance.ScheduleNewMessage(SpecialEvent.Title, localizedText, delegate
					{
						ShowHearingMessage();
					}, null, 13f);
				}
			}
			else
			{
				string localizedText2 = TextDatabase.GetLocalizedText("SpecialEventDisobeyFrom");
				MessageList.Instance.ScheduleNewMessage(SpecialEvent.Title, localizedText2, delegate
				{
					ShowDissapointmentMessage();
					GameManager.State.CityHall.Loyalty += data.QuestDisobeyCHL;
					if (GameManager.State.Jack.IsUnderScrutiny)
					{
						GameManager.State.Jack.ArrestUnderScrutiny();
					}
				}, null, 13f);
			}
			FinishCall(successfullyArrived: true, goBackInstantly: false);
		});
	}

	public string GetAnswerText(int index)
	{
		return TextDatabase.GetLocalizedText(data.Id + "_OPTION" + (index + 1));
	}

	protected override void OnUpdate(float deltaTime)
	{
		remainingTime -= deltaTime;
		if (remainingTime < 0f)
		{
			remainingTime = 0f;
			if (!openedDispatch)
			{
				openedDispatch = true;
				DispatchWindowSingletone<RiotDispatchWindow>.Instance.Show(this);
			}
		}
	}

	private void ShowDissapointmentMessage()
	{
		BaseWindowSingleton<GenericMessageWindow>.Instance.Show(SpecialEvent.Title, TextDatabase.GetLocalizedText("SpecialEventDisobeyFrom"), TextDatabase.GetLocalizedText("SpecialEventDisobeyMessage"), "Messages/SpecialEvents/MayorDisappointed", "Sounds/Phone Ring", saveTobacklog: false, null);
	}

	private void ShowHearingMessage()
	{
		string localizedText = TextDatabase.GetLocalizedText(data.Id + "_HEARING");
		localizedText = localizedText + "\n\n<b>" + string.Format(TextDatabase.GetLocalizedText("SpecialEventHearingDate"), GameUtilities.DateToStringShort(SpecialEvent.HearingDate)) + "</b>";
		string localizedText2 = TextDatabase.GetLocalizedText("ProsecutorOffice");
		int backlogMessageId = BaseWindowSingleton<GenericMessageWindow>.Instance.Show(SpecialEvent.Title, localizedText2, localizedText, "Messages/SpecialEvents/HearingMessage", "Sounds/Court Order", saveTobacklog: true, delegate
		{
			GameManager.State.SpecialEvents.ScheduleHearing();
		});
		SpecialEvent.SetBacklogMessageId(backlogMessageId);
	}
}
