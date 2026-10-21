using System;
using System.Collections.Generic;
using System.Xml.Serialization;

[Serializable]
public class SpecialEvent
{
	private Employee officerToBlame;

	private SpecialEventData data;

	public string Id { get; set; }

	public string Title => TextDatabase.GetLocalizedText(Id + "_TITLE");

	public string OrderText => TextDatabase.GetLocalizedText(Id + "_ORDER");

	public int HearingDay => (HearingDayOverride != 0) ? HearingDayOverride : data.HearingDay;

	public int HearingDayOverride { get; set; }

	public bool HasHearing { get; private set; }

	public DateTime HearingDate => GameParametersDatabase.Instance.StartingDate.AddDays(HearingDay - 1);

	public int DaysToHearing => HearingDay - GameManager.State.Day;

	public TotemTypes BoughtTotem { get; set; }

	public bool ProsecutorIsThreatened { get; set; }

	public string AdvisorMessage => TextDatabase.GetLocalizedText(Id + "_ADVISER");

	public TotemIcons BlameOfficerIcon => data.TotemOfficerIcon;

	public string BlameOfficerDescription => TextDatabase.GetLocalizedText(Id + "_TOTEM_OFFICER");

	public int BlameOfficerPrice => data.TotemOfficerPrice;

	public TotemIcons BlameMafiaIcon => data.TotemMafiaIcon;

	public string BlameMafiaDescription => TextDatabase.GetLocalizedText(Id + "_TOTEM_MAFIA");

	public int BlameMafiaPrice => data.TotemMafiaPrice;

	[XmlIgnore]
	public Employee OfficerToBlame
	{
		get
		{
			if (officerToBlame == null)
			{
				officerToBlame = GameManager.State.Employees[OfficerToBlameId];
				if (officerToBlame == null)
				{
					officerToBlame = new Employee();
					officerToBlame.Initialize(OfficerToBlameId);
				}
			}
			return officerToBlame;
		}
	}

	public string OfficerToBlameId { get; set; }

	[XmlIgnore]
	public List<HearingQuestion> Questions { get; private set; }

	public int BacklogMessageId { get; set; }

	public void Initialize(SpecialEventData data)
	{
		this.data = data;
		Id = data.Id;
		InitializeQuestiosn();
	}

	public void SetOfficerToBlame(Employee officer)
	{
		OfficerToBlameId = officer.Id;
		officerToBlame = officer;
	}

	public void OnDeserialization()
	{
		Initialize(SpecialEventDatabase.Instance[Id]);
	}

	public void ThreatenProsecutor()
	{
		ProsecutorIsThreatened = true;
		InitializeQuestiosn();
	}

	public void SetBacklogMessageId(int backlogId)
	{
		BacklogMessageId = backlogId;
		GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.InProgress);
	}

	public void CrossOutBacklogMessage()
	{
		GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Success);
	}

	private void InitializeQuestiosn()
	{
		List<HearingData> hearings = HearingDatabase.Instance.GetHearings(Id);
		HasHearing = hearings.Count > 0;
		if (!HasHearing)
		{
			return;
		}
		Questions = new List<HearingQuestion>();
		foreach (HearingData item in hearings)
		{
			HearingQuestion hearingQuestion = new HearingQuestion(item);
			if (!hearingQuestion.IsKey || !ProsecutorIsThreatened)
			{
				Questions.Add(hearingQuestion);
			}
		}
	}
}
