using System;
using System.Xml.Serialization;
using UnityEngine;

[Serializable]
public class MafiaAssignment
{
	private float multiplier = 1f;

	private MafiaAssignmentData data;

	private CrimeData crimeData;

	private float crimeTimeOverride;

	private bool failed;

	private bool successful;

	public string Id { get; set; }

	public float Time => (data == null) ? 0f : GameUtilities.DataTimeToGameTime(data.Time);

	public bool IsCrimeAssignment => !string.IsNullOrEmpty(CrimeId);

	public string CrimeId { get; set; }

	public string InvestigationId { get; set; }

	public string LocationName => TextDatabase.GetLocalizedText(crimeData.LocationId + "_NAME");

	private float CrimeT => (crimeTimeOverride != 0f) ? crimeTimeOverride : crimeData.Time;

	public string CrimeTime => default(DateTime).AddHours(CrimeT).ToString("HH:mm");

	public int Reward => Mathf.RoundToInt((float)OriginalReward * multiplier);

	public int OriginalReward { get; set; }

	public string From
	{
		get
		{
			if (IsFromNewMafia)
			{
				return GameManager.State.Mafia.NewMafiaBossName;
			}
			return GameManager.State.Mafia.OldMafiaBossName;
		}
	}

	public int DeadlineDay { get; set; }

	public float DeadlineTime { get; set; }

	public bool IsFromNewMafia
	{
		get
		{
			if (GameManager.State.IsSandbox)
			{
				return GameManager.State.Mafia.IsNewMafia;
			}
			if (GameManager.State.Day >= GameParametersDatabase.Instance.ComaEndDay)
			{
				return GameManager.State.Mafia.IsNewMafia;
			}
			return data.NewMafia;
		}
	}

	[XmlIgnore]
	public bool ShouldShowUp { get; private set; }

	public int BacklogMessageId { get; set; }

	public void Initialize(MafiaAssignmentData data, float crimeTimeOverride = 0f)
	{
		this.data = data;
		Id = data.Id;
		OriginalReward = data.Reward;
		this.crimeTimeOverride = crimeTimeOverride;
		CrimeId = data.CrimeId;
		InvestigationId = data.InvestigationId;
		if (!string.IsNullOrEmpty(CrimeId))
		{
			crimeData = CrimeDatabase.Instance[CrimeId];
		}
		ShouldShowUp = true;
		if (!GameManager.State.IsSandbox && GameManager.State.Day > GameParametersDatabase.Instance.ComaEndDay && !GameManager.State.Mafia.IsNewMafia)
		{
			ShouldShowUp = UnityEngine.Random.Range(0, 100) < 50;
			multiplier = 0.5f;
		}
	}

	public void OnDeserialization()
	{
		if (!GameManager.State.IsSandbox)
		{
			data = MafiaAssignmentDatabase.Instance[Id];
			CrimeId = data.CrimeId;
			InvestigationId = data.InvestigationId;
			OriginalReward = data.Reward;
		}
		if (!string.IsNullOrEmpty(CrimeId))
		{
			crimeData = CrimeDatabase.Instance[CrimeId];
		}
	}

	public void SetBacklogMessageId(int messageId)
	{
		BacklogMessageId = messageId;
		if (failed)
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Fail);
		}
		else if (successful)
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Success);
		}
		else
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.InProgress);
		}
	}

	public void Fail()
	{
		failed = true;
		if (IsCrimeAssignment)
		{
			GameManager.State.Mafia.Loyalty += Mathf.RoundToInt((float)GameParametersDatabase.Instance.MafiaCrimeAssignmentLoyaltyPenalty * multiplier);
		}
		else
		{
			GameManager.State.Mafia.Loyalty += Mathf.RoundToInt((float)GameParametersDatabase.Instance.MafiaInvestigationAssignmentLoyaltyPenalty * multiplier);
		}
		GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Fail);
	}

	public void Succeed()
	{
		successful = true;
		if (IsCrimeAssignment)
		{
			GameManager.State.Mafia.Loyalty += GameParametersDatabase.Instance.MafiaCrimeAssignmentLoyaltyReward;
		}
		else
		{
			GameManager.State.Mafia.Loyalty += GameParametersDatabase.Instance.MafiaInvestigationAssignmentLoyaltyReward;
		}
		GameManager.State.Jack.Earn(Reward);
		GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Success);
	}

	public bool HasPastDealine()
	{
		if (GameManager.State.Day < DeadlineDay)
		{
			return false;
		}
		if (GameManager.State.Day > DeadlineDay)
		{
			return true;
		}
		return GameManager.State.HoursPassed >= DeadlineTime;
	}
}
