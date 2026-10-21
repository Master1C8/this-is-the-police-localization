using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

public class AtticusMission : TimedAssignment
{
	private AtticusData data;

	public override string Title => TextDatabase.GetLocalizedText("AtticusMissionTitle");

	public override string Description => TextDatabase.GetLocalizedText(base.Id + "_TEXT");

	public int NumCops => data.NumCops;

	public int Money => data.Money;

	public override Color Color => GameParametersDatabase.Instance.AtticusColor;

	public override Color TextColor => Color.white;

	public override string RemainingTimeText => (!IsTriggerMission) ? base.RemainingTimeText : string.Empty;

	public override bool IsCritical => !IsTriggerMission && base.IsCritical;

	public override bool TimedOut => IsTriggerMission ? GameManager.State.ShiftFinished : (base.TimedOut || !GameManager.State.Atticus.IsAvailable);

	public bool IsTriggerMission { get; private set; }

	public override SVGAsset VectorImage
	{
		get
		{
			if (IsTriggerMission)
			{
				return Resources.Load<SVGAsset>("Atticus/AtticusTriggerMission");
			}
			return Resources.Load<SVGAsset>("Atticus/AtticusMission");
		}
	}

	public override bool CanDieOnTheRoad => false;

	public AtticusMission(AtticusData data, bool triggerMission)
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
			GameManager.State.Atticus.IsAvailable = true;
			ClickableBuildingSingleton<AtticusCorpBuildingOnTheMap>.Instance.Enable();
			string localizedText = TextDatabase.GetLocalizedText("AtticusStartMessageTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("AtticusStartMessageText");
			string localizedText3 = TextDatabase.GetLocalizedText("AtticusBoss");
			string localizedText4 = TextDatabase.GetLocalizedText("Proceed");
			BaseWindowSingleton<GenericMessageWithPortraitWindow>.Instance.Show(localizedText, localizedText3, localizedText2, localizedText4, "Atticus/AtticusBoss", delegate
			{
				ShowMoneyMessage();
			});
		}
		else
		{
			string localizedText5 = TextDatabase.GetLocalizedText("AtticusBoss");
			MessageList.Instance.AddNewMessage(Title, localizedText5, ShowMoneyMessage);
		}
		FinishCall(successfullyArrived: true, goBackInstantly: false);
	}

	private void ShowMoneyMessage()
	{
		string localizedText = TextDatabase.GetLocalizedText("AtticusMissionMoneyMessage");
		string localizedText2 = TextDatabase.GetLocalizedText("AtticusBoss");
		BaseWindowSingleton<MoneyRecievedWindow>.Instance.Show(Title, localizedText2, localizedText, "Messages/IllegalMoney", Money, "Sounds/Illegal Money", delegate
		{
			GameManager.State.Jack.Earn(Money);
		});
	}
}
