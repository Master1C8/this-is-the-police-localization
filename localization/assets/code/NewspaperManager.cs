using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NewspaperManager
{
	[Serializable]
	public class ConferenceAnswer
	{
		public string ConferenceId;

		public int AnswerIndex;
	}

	private Dictionary<NewspaperTypes, string> titlesDic = new Dictionary<NewspaperTypes, string>();

	private List<string> probableTitles = new List<string>();

	public List<ConferenceAnswer> ConferenceAnswers { get; set; }

	public string EliminatedGangId { get; set; }

	public string SpecialEventId { get; set; }

	public EventActions SpecialEventAction { get; set; }

	public string CHAssignmentId { get; set; }

	public bool CHLWasLow { get; set; }

	public NewspaperManager()
	{
		ConferenceAnswers = new List<ConferenceAnswer>();
	}

	public void InitializeNewDay()
	{
		foreach (int value in Enum.GetValues(typeof(NewspaperTypes)))
		{
			titlesDic[(NewspaperTypes)value] = DeterminNewspaperTitle((NewspaperTypes)value);
		}
		if (GameManager.State.Day == 179)
		{
			if (GameManager.State.Climax.AssaultPlan == AssaultPlans.SlaughterHouse)
			{
				titlesDic[NewspaperTypes.TheFact] = TextDatabase.GetLocalizedText("NewspaperTheFact179Rogers");
				titlesDic[NewspaperTypes.GoldenBird] = TextDatabase.GetLocalizedText("NewspaperGoldenBird179Rogers");
				titlesDic[NewspaperTypes.FreeburgTribune] = TextDatabase.GetLocalizedText("NewspaperFreeburgTribune179Rogers");
			}
			else
			{
				titlesDic[NewspaperTypes.TheFact] = TextDatabase.GetLocalizedText("NewspaperTheFact179Chaffe");
				titlesDic[NewspaperTypes.GoldenBird] = TextDatabase.GetLocalizedText("NewspaperGoldenBird179Chaffe");
				titlesDic[NewspaperTypes.FreeburgTribune] = TextDatabase.GetLocalizedText("NewspaperFreeburgTribune179Chaffe");
			}
		}
		ConferenceAnswers.Clear();
		EliminatedGangId = null;
		SpecialEventId = null;
		CHAssignmentId = null;
		SpecialEventAction = EventActions.None;
		CHLWasLow = GameManager.State.CityHall.IsCHLLowForNewspapers;
	}

	public string GetNewspaperTitle(NewspaperTypes paper)
	{
		return titlesDic[paper];
	}

	public void OnConferenceAnswer(string conferenceId, int answerIndex)
	{
		ConferenceAnswers.Add(new ConferenceAnswer
		{
			ConferenceId = conferenceId,
			AnswerIndex = answerIndex
		});
	}

	public void OnGangEliminated(string gangId)
	{
		EliminatedGangId = gangId;
	}

	public void OnSpecialEventAction(string specialEventId, EventActions action)
	{
		SpecialEventId = specialEventId;
		SpecialEventAction = action;
	}

	public void OnCHAssignmentSuccessful(string chAssignementId)
	{
		CHAssignmentId = chAssignementId;
	}

	private string DeterminNewspaperTitle(NewspaperTypes paper)
	{
		List<string> list = GetProbableTitles(paper);
		if (list.Count == 0)
		{
			return GetDefaultTitle(paper);
		}
		if (list.Count == 1)
		{
			return list[0];
		}
		return list[UnityEngine.Random.Range(0, list.Count)];
	}

	private List<string> GetProbableTitles(NewspaperTypes paper)
	{
		probableTitles.Clear();
		List<NewspaperData> titlesOfNewspaper = NewspaperDatabase.Instance.GetTitlesOfNewspaper(paper);
		for (int i = 0; i < titlesOfNewspaper.Count; i++)
		{
			if (titlesOfNewspaper[i].Day == GameManager.State.Day)
			{
				probableTitles.Add(GetText(titlesOfNewspaper[i]));
				break;
			}
		}
		if (titlesOfNewspaper.Count == 0)
		{
			probableTitles.Add(GetDefaultTitle(paper));
		}
		bool chlLow = GameManager.State.CityHall.IsCHLLowForNewspapers && !CHLWasLow;
		for (int j = 0; j < titlesOfNewspaper.Count; j++)
		{
			NewspaperData newspaperData = titlesOfNewspaper[j];
			if (IsPossible(newspaperData, chlLow))
			{
				probableTitles.Add(GetText(newspaperData));
			}
		}
		return probableTitles;
	}

	private bool IsPossible(NewspaperData item, bool chlLow)
	{
		if (chlLow && item.CHLLow)
		{
			return true;
		}
		if (!string.IsNullOrEmpty(EliminatedGangId) && item.GangId == EliminatedGangId)
		{
			return true;
		}
		if (ConferenceAnswers.Count > 0 && !string.IsNullOrEmpty(item.ConferenceId))
		{
			for (int i = 0; i < ConferenceAnswers.Count; i++)
			{
				ConferenceAnswer conferenceAnswer = ConferenceAnswers[i];
				if (conferenceAnswer.ConferenceId == item.ConferenceId && conferenceAnswer.AnswerIndex == item.ConferenceAnswer)
				{
					return true;
				}
			}
		}
		if (!string.IsNullOrEmpty(SpecialEventId) && item.SpecialEventId == SpecialEventId && item.SpecialEventAction == SpecialEventAction)
		{
			return true;
		}
		if (!string.IsNullOrEmpty(CHAssignmentId) && item.CHAssignmentId == CHAssignmentId)
		{
			return true;
		}
		return false;
	}

	private string GetText(NewspaperData data)
	{
		return TextDatabase.GetLocalizedText(data.Id + "_TEXT");
	}

	private string GetDefaultTitle(NewspaperTypes paper)
	{
		return "Boring title: everything is OK";
	}
}
