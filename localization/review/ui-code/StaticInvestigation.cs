using System;
using System.Xml.Serialization;
using UnityEngine;

[Serializable]
public class StaticInvestigation : Investigation
{
	private InvestigationData data;

	[XmlIgnore]
	public override int NumClues => 5;

	[XmlIgnore]
	public override Sprite Image => InvestigationDatabase.GetInvestigationImage(data.Id);

	[XmlIgnore]
	public override Sprite BeginFrame => InvestigationDatabase.GetInvestigationBeginFrame(base.Id);

	[XmlIgnore]
	public override Sprite EndFrame => InvestigationDatabase.GetInvestigationEndFrame(base.Id);

	public override Sprite GetFrame(int frame)
	{
		return InvestigationDatabase.GetInvestigationFrame(base.Id, frame);
	}

	public void Initialize(InvestigationData data)
	{
		Initialize((CallData)data);
		this.data = data;
		base.WitnessNames = new LocalizedTextCollection(data.Id + "_WITNESS");
		base.Clues = new LocalizedTextCollection(data.Id + "_CLUE");
		base.SuspectNames = new LocalizedTextCollection(data.Id + "_SUSPECTNAME");
		base.NumSuspects = data.NumSuspects;
		base.SuspectDescriptions = new LocalizedTextCollection(data.Id + "_SUSPECTDESC");
		Initialize(data.NumFrames, data.CorrectOrder, data.Scores, data.Arrests, data.DetectiveCanDie);
		if (!string.IsNullOrEmpty(data.GangId))
		{
			base.Gang = GameManager.State.Gangs[data.GangId];
			if (base.Gang == null)
			{
				base.Gang = new Gang();
				base.Gang.Initialize(data.GangId);
			}
		}
	}

	internal InvestigationData GetData()
	{
		return data;
	}

	protected override void OnDeserialization2()
	{
		Initialize(InvestigationDatabase.Instance[base.Id]);
	}

	protected override string GetArrestDescription(int arrestIndex)
	{
		return TextDatabase.GetLocalizedText(base.Id + "_LOCATIONDESC" + (arrestIndex + 1));
	}
}
