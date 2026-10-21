using System.Collections.Generic;
using UnityEngine;

public class MafiaWarsAssignment : TimedAssignment
{
	private MafiaWarsData data;

	public override string Title
	{
		get
		{
			if (data.NewMafia)
			{
				return string.Format(TextDatabase.GetLocalizedText("MafiaSendCopAssignmentTitle"), GameManager.State.Mafia.NewMafiaFamilyName);
			}
			return string.Format(TextDatabase.GetLocalizedText("MafiaSendCopAssignmentTitle"), GameManager.State.Mafia.OldMafiaFamilyName);
		}
	}

	public override Sprite Image => MafiaWarsDatabase.GetMissionImage(data.Id);

	public override string Description => TextDatabase.GetLocalizedText(data.Id + "_MESSAGE");

	public int NumNeededCops => data.NumCops;

	public override bool CanDieOnTheRoad => false;

	public string Sender
	{
		get
		{
			if (data.NewMafia)
			{
				return GameManager.State.Mafia.NewMafiaBossName;
			}
			return GameManager.State.Mafia.OldMafiaBossName;
		}
	}

	public bool IsNewMafia => data.NewMafia;

	public override Color Color => (!data.NewMafia) ? GameParametersDatabase.Instance.OldMafiaWarColor : GameParametersDatabase.Instance.NewMafiaWarColor;

	public override Color TextColor => Color.white;

	public MafiaWarsAssignment(MafiaWarsData data)
	{
		this.data = data;
		Time = GameUtilities.DataTimeToGameTime(data.Time);
		base.Location = new Location(LocationDatabase.Instance[data.LocationId]);
		base.RemainingTime = data.Duration;
	}

	public override void SendOfficers(List<Resource> resources)
	{
		base.SendOfficers(resources);
		GameManager.State.LabourUnion.ReportIllegalActivity();
	}

	protected override void FailBecauseNoCopsArrived()
	{
	}

	protected override void OnOfficersArrived()
	{
		FinishCall(successfullyArrived: true, goBackInstantly: false);
		if (GameManager.State.IsSandbox)
		{
			DayManager.Instance.ScheduleAction(0f, ShowMoneyMessage);
		}
		else
		{
			GameManager.State.Mafia.Wars.OnAssignmentDone(data.NewMafia);
		}
	}

	private void ShowMoneyMessage()
	{
		int reward = Random.Range(GameParametersDatabase.Instance.SandboxMafiaAssignmentsMinReward, GameParametersDatabase.Instance.SandboxMafiaAssignmentsMaxReward) / 100 * 100;
		string localizedText = TextDatabase.GetLocalizedText("MafiaAssignmentRewardMessage");
		string newMafiaBossName = GameManager.State.Mafia.NewMafiaBossName;
		BaseWindowSingleton<MoneyRecievedWindow>.Instance.Show(Title, newMafiaBossName, localizedText, "Messages/IllegalMoney", reward, "Sounds/Illegal Money", delegate
		{
			GameManager.State.Jack.Earn(reward);
		});
	}
}
