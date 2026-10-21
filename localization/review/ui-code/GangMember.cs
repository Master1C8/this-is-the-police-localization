using System;
using System.Xml.Serialization;
using UnityEngine;

[Serializable]
public class GangMember
{
	private GangData data;

	public int Index { get; set; }

	public bool IsCaught { get; set; }

	public bool IsInterrogated { get; set; }

	public bool InterrogationFailed { get; set; }

	[XmlIgnore]
	public Sprite Portrait => GangDatabase.GetGangMemberPortrait(Gang.Id, Index);

	public string Name => TextDatabase.GetLocalizedText(Gang.Id + "_MEMBER" + Index);

	public string InvestigationId => data.Members[Index - 1].InvestigationId;

	public bool IsUnderInvestigation
	{
		get
		{
			Investigation investigation = GameManager.State.Investigations[InvestigationId];
			return investigation != null && !investigation.CaseIsClosed;
		}
	}

	public int ArrestReward => data.Members[Index - 1].Reward;

	public bool IsLeader => Index == 1;

	public bool IsLast => Gang != null && Index == data.Members.Length;

	public bool IsKnown => Gang != null && (IsLast || !Gang.Members[Index].NeedsInterrogation) && (IsLast || IsLeader || IsCaught || Gang.Members[Index].IsCaught);

	public bool NeedsInterrogation => IsLast && data.HasInterrogation && !IsInterrogated;

	public bool CanBeInvestigated => !IsLast && IsKnown && !NeedsInterrogation && Gang.Members[Index].IsCaught;

	public bool CanBeArrestedForReward => Gang != null && IsCaught && (IsLeader || !Gang.Members[Index - 2].IsCaught);

	[XmlIgnore]
	public Gang Gang { get; private set; }

	[XmlIgnore]
	public bool DetectivesAreOnTheWay { get; set; }

	public void Initialize(Gang gang, GangData data)
	{
		Gang = gang;
		this.data = data;
		if (IsLast)
		{
			IsCaught = true;
		}
	}
}
