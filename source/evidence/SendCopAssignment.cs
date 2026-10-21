using System;
using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

public class SendCopAssignment : Assignment
{
	private SendCopAssignmentData data;

	private SendCopAssignmentGivers from;

	private bool shouldShowUp = true;

	private float multiplier = 1f;

	public override string Title => from switch
	{
		SendCopAssignmentGivers.CityHall => TextDatabase.GetLocalizedText("MunicipalAssignmentTitle"), 
		SendCopAssignmentGivers.OldMafia => string.Format(TextDatabase.GetLocalizedText("MafiaSendCopAssignmentTitle"), GameManager.State.Mafia.OldMafiaFamilyName), 
		SendCopAssignmentGivers.NewMafia => string.Format(TextDatabase.GetLocalizedText("MafiaSendCopAssignmentTitle"), GameManager.State.Mafia.NewMafiaFamilyName), 
		_ => throw new ApplicationException("Invalid sender: " + from), 
	};

	public override SVGAsset VectorImage
	{
		get
		{
			if (from == SendCopAssignmentGivers.CityHall)
			{
				return Resources.Load<SVGAsset>("Messages/SendCop/MunicipalAssignment");
			}
			if (GameManager.State.IsSnowing)
			{
				if (GameManager.State.IsDay)
				{
					return Resources.Load<SVGAsset>("Messages/SendCop/CallDaySnow");
				}
				return Resources.Load<SVGAsset>("Messages/SendCop/CallNightSnow");
			}
			if (GameManager.State.IsDay)
			{
				return Resources.Load<SVGAsset>("Messages/SendCop/CallDay");
			}
			return Resources.Load<SVGAsset>("Messages/SendCop/CallNight");
		}
	}

	public override string Description => TextDatabase.GetLocalizedText(data.Id + "_MESSAGE");

	public override bool CanDieOnTheRoad => false;

	public int NumNeededCops => data.NumCops;

	public string From
	{
		get
		{
			if (from == SendCopAssignmentGivers.CityHall)
			{
				return TextDatabase.GetLocalizedText("CityHall");
			}
			if (from == SendCopAssignmentGivers.NewMafia)
			{
				return GameManager.State.Mafia.NewMafiaBossName;
			}
			return GameManager.State.Mafia.OldMafiaBossName;
		}
	}

	public bool IsValid
	{
		get
		{
			if (!shouldShowUp)
			{
				return false;
			}
			return from switch
			{
				SendCopAssignmentGivers.CityHall => !GameManager.State.LabourUnion.NoMunicipalServiceBought, 
				SendCopAssignmentGivers.OldMafia => !GameManager.State.Mafia.IsNewMafia, 
				SendCopAssignmentGivers.NewMafia => GameManager.State.Mafia.IsNewMafia, 
				_ => throw new ApplicationException("Invalid sender: " + from), 
			};
		}
	}

	public SendCopAssignment(SendCopAssignmentData data)
	{
		this.data = data;
		Time = GameUtilities.DataTimeToGameTime(data.Time);
		from = data.From;
		if (from == SendCopAssignmentGivers.BothMafia || (GameManager.State.IsSandbox && from != SendCopAssignmentGivers.CityHall))
		{
			from = ((!GameManager.State.Mafia.IsNewMafia) ? SendCopAssignmentGivers.OldMafia : SendCopAssignmentGivers.NewMafia);
		}
		if (!GameManager.State.IsSandbox)
		{
			if (from == SendCopAssignmentGivers.OldMafia && !GameManager.State.Mafia.IsNewMafia && GameManager.State.Day > GameParametersDatabase.Instance.ComaEndDay && GameManager.State.Day <= GameParametersDatabase.Instance.SecondBlackoutStartDay)
			{
				shouldShowUp = UnityEngine.Random.Range(0, 100) < 50;
				multiplier = 0.5f;
			}
			if ((from == SendCopAssignmentGivers.OldMafia || from == SendCopAssignmentGivers.NewMafia) && GameManager.State.Mafia.IsEliminated)
			{
				shouldShowUp = false;
			}
		}
	}

	public override void SendOfficers(List<Resource> resources)
	{
		base.SendOfficers(resources);
		if (from != SendCopAssignmentGivers.CityHall)
		{
			GameManager.State.LabourUnion.ReportIllegalActivity();
		}
	}

	public override void RefuseToSendOfficers()
	{
		if (from == SendCopAssignmentGivers.CityHall)
		{
			GameManager.State.CityHall.Loyalty += data.Penalty;
		}
		else
		{
			GameManager.State.Mafia.Loyalty += Mathf.RoundToInt((float)data.Penalty * multiplier);
		}
	}

	protected override void OnUpdate(float deltaTime)
	{
	}

	protected override void OnOfficersArrived()
	{
		if (from == SendCopAssignmentGivers.CityHall)
		{
			foreach (Resource allocatedResource in base.AllocatedResources)
			{
				allocatedResource.Stay();
			}
			return;
		}
		FinishCall(successfullyArrived: true, goBackInstantly: false);
	}
}
