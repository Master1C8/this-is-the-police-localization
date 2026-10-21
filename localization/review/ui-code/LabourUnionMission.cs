using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

public class LabourUnionMission : TimedAssignment
{
	private LabourUnionData data;

	public override string Title => TextDatabase.GetLocalizedText("LabourUnionMissionTitle");

	public override string Description => TextDatabase.GetLocalizedText(base.Id + "_TEXT");

	public int NumCops => data.NumCops;

	public int Money => data.Money;

	public override Color Color => GameParametersDatabase.Instance.LabourUnionColor;

	public override Color TextColor => Color.white;

	public override string RemainingTimeText => (!IsTriggerMission) ? base.RemainingTimeText : string.Empty;

	public override bool IsCritical => !IsTriggerMission && base.IsCritical;

	public override bool TimedOut => IsTriggerMission ? GameManager.State.ShiftFinished : (base.TimedOut || !GameManager.State.LabourUnion.IsAvailable);

	public bool IsTriggerMission { get; private set; }

	public override SVGAsset VectorImage
	{
		get
		{
			if (IsTriggerMission)
			{
				return Resources.Load<SVGAsset>("LabourUnion/LabourMission");
			}
			return Resources.Load<SVGAsset>("LabourUnion/LabourTriggerMission");
		}
	}

	public override bool CanDieOnTheRoad => false;

	public LabourUnionMission(LabourUnionData data, bool triggerMission)
	{
		this.data = data;
		base.Id = data.Id;
		IsTriggerMission = triggerMission;
		base.Location = new Location(LocationDatabase.Instance[data.LocationId]);
		base.RemainingTime = data.Duration;
		Time = GameUtilities.DataTimeToGameTime(data.Time);
	}

	public override void SendOfficers(List<Resource> resources)
	{
		base.SendOfficers(resources);
		GameManager.State.LabourUnion.ReportIllegalActivity();
	}

	protected override void OnOfficersArrived()
	{
		if (IsTriggerMission)
		{
			GameManager.State.LabourUnion.IsAvailable = true;
			ClickableBuildingSingleton<LabourUnionBuildingOnTheMap>.Instance.Enable();
			string localizedText = TextDatabase.GetLocalizedText("LabourUnionStartMessageTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("LabourUnionStartMessageText");
			string localizedText3 = TextDatabase.GetLocalizedText("LabourUnionChiefName");
			string localizedText4 = TextDatabase.GetLocalizedText("Proceed");
			BaseWindowSingleton<GenericMessageWithPortraitWindow>.Instance.Show(localizedText, localizedText3, localizedText2, localizedText4, "LabourUnion/LabourChief", delegate
			{
				ShowMoneyMessage();
			});
		}
		else
		{
			string localizedText5 = TextDatabase.GetLocalizedText("LabourUnionChiefName");
			MessageList.Instance.AddNewMessage(Title, localizedText5, ShowMoneyMessage);
		}
		FinishCall(successfullyArrived: true, goBackInstantly: false);
	}

	private void ShowMoneyMessage()
	{
		string localizedText = TextDatabase.GetLocalizedText("LabourUnionMissionMoneyMessage");
		string localizedText2 = TextDatabase.GetLocalizedText("LabourUnionChiefName");
		BaseWindowSingleton<MoneyRecievedWindow>.Instance.Show(Title, localizedText2, localizedText, "Messages/IllegalMoney", Money, "Sounds/Illegal Money", delegate
		{
			GameManager.State.Jack.Earn(Money);
		});
	}
}
