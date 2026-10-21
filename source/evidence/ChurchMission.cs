using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

public class ChurchMission : TimedAssignment
{
	private ChurchData data;

	public override string Title => TextDatabase.GetLocalizedText("ChurchMissionTitle");

	public override string Description => TextDatabase.GetLocalizedText(base.Id + "_TEXT");

	public int NumCops => data.NumCops;

	public int Money => data.Money;

	public override Color Color => GameParametersDatabase.Instance.ChurchColor;

	public override Color TextColor => Color.white;

	public override string RemainingTimeText => (!IsTriggerMission) ? base.RemainingTimeText : string.Empty;

	public override bool IsCritical => !IsTriggerMission && base.IsCritical;

	public override bool TimedOut => IsTriggerMission ? GameManager.State.ShiftFinished : (base.TimedOut || !GameManager.State.Church.IsAvailable);

	public bool IsTriggerMission { get; private set; }

	public override SVGAsset VectorImage
	{
		get
		{
			if (IsTriggerMission)
			{
				return Resources.Load<SVGAsset>("Church/ChurchTriggerMission");
			}
			return Resources.Load<SVGAsset>("Church/ChurchMission");
		}
	}

	public override bool CanDieOnTheRoad => false;

	public ChurchMission(ChurchData data, bool triggerMission)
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
			GameManager.State.Church.IsAvailable = true;
			ClickableBuildingSingleton<ChurchBuildingOnTheMap>.Instance.Enable();
			string localizedText = TextDatabase.GetLocalizedText("ChurchStartMessageTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("ChurchStartMessageText");
			string localizedText3 = TextDatabase.GetLocalizedText("ChurchBishopName");
			string localizedText4 = TextDatabase.GetLocalizedText("Proceed");
			BaseWindowSingleton<GenericMessageWithPortraitWindow>.Instance.Show(localizedText, localizedText3, localizedText2, localizedText4, "Church/Bishop", delegate
			{
				ShowMoneyMessage();
			});
		}
		else
		{
			string localizedText5 = TextDatabase.GetLocalizedText("ChurchBishopName");
			MessageList.Instance.AddNewMessage(Title, localizedText5, ShowMoneyMessage);
		}
		FinishCall(successfullyArrived: true, goBackInstantly: false);
	}

	private void ShowMoneyMessage()
	{
		string localizedText = TextDatabase.GetLocalizedText("ChurchMissionMoneyMessage");
		string localizedText2 = TextDatabase.GetLocalizedText("ChurchBishopName");
		BaseWindowSingleton<MoneyRecievedWindow>.Instance.Show(Title, localizedText2, localizedText, "Messages/IllegalMoney", Money, "Sounds/Illegal Money", delegate
		{
			GameManager.State.Jack.Earn(Money);
		});
	}
}
