using System;
using UnityEngine;

[Serializable]
public class MafiaWars
{
	public bool IsStartOfMafiaWars => GameParametersDatabase.Instance.MafiaWarsStartDay == GameManager.State.Day;

	public bool SupportingNewMafia { get; set; }

	public int OldMafiaPoints { get; set; }

	public int NewMafiaPoints { get; set; }

	public bool NewMafiaWon { get; set; }

	public bool WarsOngoing => !GameManager.State.IsSandbox && GameManager.State.Day >= GameParametersDatabase.Instance.MafiaWarsStartDay && GameManager.State.Day <= LastDayOfWars;

	public int ConsecutiveDaysLowerPointsForOldMafia { get; set; }

	public bool IsLastDayOfWars => !GameManager.State.IsSandbox && LastDayOfWars == GameManager.State.Day;

	private int LastDayOfWars => GameParametersDatabase.Instance.MafiaWarsStartDay + GameParametersDatabase.Instance.MafiaWarsDuration - 1;

	public void OnAssignmentDone(bool newMafia)
	{
		if (newMafia)
		{
			NewMafiaPoints++;
		}
		else
		{
			OldMafiaPoints++;
		}
	}

	public void StartTheDay()
	{
		if (IsStartOfMafiaWars)
		{
			DayManager.Instance.DoActionWhenStartingDay(delegate(Action callback)
			{
				string localizedText = TextDatabase.GetLocalizedText("MafiaWarsBeginTitle");
				string localizedText2 = TextDatabase.GetLocalizedText("MafiaWarsBeginMessage");
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, null, localizedText2, "Messages/MafiaWars/MafiaWarsBegin", null, saveTobacklog: false, callback);
			});
		}
	}

	public void EndTheDay()
	{
		if (!WarsOngoing)
		{
			return;
		}
		if (!SupportingNewMafia)
		{
			NewMafiaPoints += UnityEngine.Random.Range(0, 3);
		}
		if (OldMafiaPoints < NewMafiaPoints)
		{
			ConsecutiveDaysLowerPointsForOldMafia++;
		}
		else
		{
			ConsecutiveDaysLowerPointsForOldMafia = 0;
		}
		if (IsLastDayOfWars && NewMafiaPoints >= 15 && NewMafiaPoints > OldMafiaPoints)
		{
			NewMafiaWon = true;
			if (SupportingNewMafia)
			{
				GameManager.State.Mafia.Loyalty = GameParametersDatabase.Instance.InitialNewMafiaLoyaltyIfSupported;
			}
			else
			{
				GameManager.State.Mafia.Loyalty = GameParametersDatabase.Instance.InitialNewMafiaLoyaltyIfNotSupported;
			}
		}
	}
}
