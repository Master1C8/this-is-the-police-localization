using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

[Serializable]
public class Gang
{
	public string Id { get; set; }

	public string Name => TextDatabase.GetLocalizedText(Id + "_NAME");

	[XmlIgnore]
	public Sprite Logo => GangDatabase.GetGangLogo(Id);

	public List<GangMember> Members { get; set; }

	public int NumInformers
	{
		get
		{
			int num = 0;
			for (int i = 0; i < Members.Count; i++)
			{
				if (Members[i].IsCaught)
				{
					num++;
				}
			}
			return num;
		}
	}

	public int NumAllMembers
	{
		get
		{
			int num = 0;
			for (int i = 0; i < Members.Count; i++)
			{
				num += i + 1;
			}
			return num;
		}
	}

	public int Reward => Members[0].ArrestReward;

	public bool HasInterrogation => Members[Members.Count - 1].NeedsInterrogation;

	public bool IsBeingInvestigated { get; set; }

	public bool IsFailed => IsClosed && !Members[0].IsCaught;

	public bool IsEliminated => IsClosed && Members[0].IsCaught;

	public bool IsClosed { get; set; }

	public Gang()
	{
		Members = new List<GangMember>();
	}

	public void OnDeserialization()
	{
		GangData gangData = GangDatabase.Instance[Id];
		for (int i = 0; i < Members.Count; i++)
		{
			Members[i].Initialize(this, gangData);
		}
		for (int j = Members.Count; j < gangData.Members.Length; j++)
		{
			GangMember gangMember = new GangMember();
			gangMember.Index = j + 1;
			gangMember.Initialize(this, gangData);
			Members.Add(gangMember);
		}
	}

	public void Initialize(string id)
	{
		Id = id;
		GangData gangData = GangDatabase.Instance[id];
		for (int i = 0; i < gangData.Members.Length; i++)
		{
			GangMember gangMember = new GangMember();
			gangMember.Index = i + 1;
			gangMember.Initialize(this, gangData);
			Members.Add(gangMember);
		}
	}

	public GangMember GetInvestigationMember(string investigationId)
	{
		for (int i = 0; i < Members.Count; i++)
		{
			if (Members[i].InvestigationId == investigationId)
			{
				return Members[i];
			}
		}
		return null;
	}

	public void OnInvestigationSuccessful(Investigation investigation)
	{
		foreach (GangMember member in Members)
		{
			if (member.InvestigationId == investigation.Id)
			{
				member.IsCaught = true;
				break;
			}
		}
	}

	public void OnInvestigationFailed(Investigation investigation)
	{
		IsClosed = true;
		GameManager.State.CityHall.UpdateAssignments();
	}

	public void Close()
	{
		if (IsClosed)
		{
			return;
		}
		IsClosed = true;
		GameManager.State.Investigations.GetCurrentGangInvestigation(this)?.FailBecauseOfGangClosed();
		if (IsEliminated)
		{
			if (Id == GangDatabase.Instance.VargasGangId && GameManager.State.Mafia.IsNewMafia)
			{
				GameManager.State.Mafia.Eliminate();
			}
			if (Id == GangDatabase.Instance.SandsGangId && !GameManager.State.Mafia.IsNewMafia)
			{
				GameManager.State.Mafia.Eliminate();
			}
			if (Id == "GANG0004")
			{
				GameManager.State.Church.Eliminate();
			}
			GameManager.State.PressConference.SchedulePressConference(Id);
			GameManager.State.Newspapers.OnGangEliminated(Id);
			GameManager.State.CityHall.UpdateAssignments();
		}
		else
		{
			GameManager.State.CityHall.UpdateAssignments();
		}
	}
}
