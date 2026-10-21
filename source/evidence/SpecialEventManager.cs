using System;
using System.Collections.Generic;
using System.Xml.Serialization;

[Serializable]
public class SpecialEventManager
{
	private Riot riot;

	private Employee officerUnderInvestigation;

	[XmlIgnore]
	public SpecialEvent TodayEvent { get; private set; }

	public List<SpecialEvent> ScheduledHearings { get; set; }

	public SpecialEvent Hearing { get; private set; }

	public bool HasHearing => Hearing != null;

	public bool CanThreatenProsecutor
	{
		get
		{
			foreach (SpecialEvent scheduledHearing in ScheduledHearings)
			{
				if (!scheduledHearing.ProsecutorIsThreatened)
				{
					return true;
				}
			}
			return false;
		}
	}

	public bool OfficerBlamed { get; set; }

	public SpecialEventManager()
	{
		ScheduledHearings = new List<SpecialEvent>();
	}

	public void OnDeserialization()
	{
		foreach (SpecialEvent scheduledHearing in ScheduledHearings)
		{
			scheduledHearing.OnDeserialization();
		}
		if (Hearing != null)
		{
			Hearing.OnDeserialization();
		}
	}

	public void InitializeNewDay()
	{
		if (GameManager.State.PressConference.HasPressConference)
		{
			return;
		}
		officerUnderInvestigation = null;
		if (Hearing != null && OfficerBlamed)
		{
			officerUnderInvestigation = Hearing.OfficerToBlame;
		}
		Hearing = null;
		TodayEvent = null;
		riot = null;
		OfficerBlamed = false;
		foreach (SpecialEvent scheduledHearing in ScheduledHearings)
		{
			if (scheduledHearing.HearingDay == GameManager.State.Day)
			{
				Hearing = scheduledHearing;
				scheduledHearing.CrossOutBacklogMessage();
				break;
			}
		}
		if (Hearing != null)
		{
			ScheduledHearings.Remove(Hearing);
		}
	}

	public void StartTheDay()
	{
		if (Hearing != null || GameManager.State.PressConference.HasPressConference)
		{
			return;
		}
		if (officerUnderInvestigation != null)
		{
			string localizedText = TextDatabase.GetLocalizedText("ProsecutorOffice");
			MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("SpecialEventOfficerUnderInvestigationMessageTitle"), localizedText, delegate
			{
				BaseWindowSingleton<EmployeeUnderInvestigationWindow>.Instance.Show(officerUnderInvestigation);
			});
		}
		foreach (SpecialEvent scheduledHearing in ScheduledHearings)
		{
			ShowWarning(scheduledHearing);
		}
		InitializeTodayEvent();
	}

	public void AddEvent(SpecialEventData data, int hearingDayOverride = 0)
	{
		TodayEvent = new SpecialEvent();
		TodayEvent.Initialize(data);
		TodayEvent.HearingDayOverride = hearingDayOverride;
		DayManager.Instance.DoActionWhenStartingDay(delegate(Action callback)
		{
			string localizedText = TextDatabase.GetLocalizedText(data.Id + "_TITLE");
			string localizedText2 = TextDatabase.GetLocalizedText(data.Id + "_ORDER");
			int backlogId = 0;
			backlogId = BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, TextDatabase.GetLocalizedText("SpecialEventOrderFrom"), localizedText2, "Messages/SpecialEvents/NewOrder", null, saveTobacklog: true, delegate
			{
				riot = new Riot(data, TodayEvent, delegate(bool done)
				{
					GameManager.State.Backlog.SetMessageProgress(backlogId, (!done) ? BacklogItemProgress.Fail : BacklogItemProgress.Success);
				});
				Map.AddNewRiotPin(riot);
				callback();
			});
			GameManager.State.Backlog.SetMessageProgress(backlogId, BacklogItemProgress.InProgress);
		});
	}

	private void ShowWarning(SpecialEvent hearing)
	{
		if (hearing.DaysToHearing <= 3)
		{
			string from = TextDatabase.GetLocalizedText("ProsecutorOffice");
			MessageList.Instance.AddNewMessage(hearing.Title, from, delegate
			{
				string localizedText = TextDatabase.GetLocalizedText("SpecialEventHearingReminderMessage");
				localizedText = localizedText + "\n\n<b>" + string.Format(TextDatabase.GetLocalizedText("SpecialEventHearingReminderDate"), GameUtilities.DateToStringShort(hearing.HearingDate), hearing.DaysToHearing) + "</b>";
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(hearing.Title, from, localizedText, "Messages/SpecialEvents/HearingReminder", "Sounds/Court Order", saveTobacklog: false, null);
			});
		}
	}

	private void InitializeTodayEvent()
	{
		if (!GameManager.State.IsSandbox)
		{
			SpecialEventData todayEvent = SpecialEventDatabase.Instance.GetTodayEvent(GameManager.State.Day);
			if (todayEvent != null)
			{
				AddEvent(todayEvent);
			}
		}
	}

	public void BlameOfficer(int tl)
	{
		GameManager.State.Employees.TeamLoyalty += tl;
		Hearing.OfficerToBlame.IsUnderInvestigation = true;
		OfficerBlamed = true;
	}

	public void Update(float deltaTime)
	{
		if (Hearing == null && riot != null)
		{
			riot.Update(deltaTime);
		}
	}

	public void ScheduleHearing()
	{
		ScheduledHearings.Add(TodayEvent);
	}

	public void ThreatenProsecutor()
	{
		foreach (SpecialEvent scheduledHearing in ScheduledHearings)
		{
			if (!scheduledHearing.ProsecutorIsThreatened)
			{
				scheduledHearing.ThreatenProsecutor();
			}
		}
	}

	public void BuyTotem(TotemTypes totem, int price)
	{
		TodayEvent.BoughtTotem = totem;
		GameManager.State.Jack.Spend(price);
		if (TodayEvent.Id == GameParametersDatabase.Instance.LGBTEventId && totem == TotemTypes.BlameMafia)
		{
			GameManager.State.Employees.OnBoughtTotemAgainstChurch();
		}
	}
}
