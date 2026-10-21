using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

public class RGInvestigation : Investigation
{
	private InvestigationData.InvestigationArrestData[] arrests;

	[XmlIgnore]
	public override Sprite Image => RGIDatabase.GetImage(base.Id);

	[XmlIgnore]
	public override PoliticalViewTypes PoliticalView => PoliticalViewTypes.Neutral;

	[XmlIgnore]
	public override int NumClues => RGIClues.Count;

	[XmlIgnore]
	public override Sprite BeginFrame => null;

	[XmlIgnore]
	public override Sprite EndFrame => null;

	public int RandomSeed { get; set; }

	public int SequenceLength { get; set; }

	public int[] CorrectOrder { get; set; }

	public int[] Scores { get; set; }

	public List<int> Locations { get; set; }

	public List<RGInvestigationClue> RGIClues { get; set; }

	public bool DetectiveCanDie { get; set; }

	public override Sprite GetFrame(int frame)
	{
		return RGIDatabase.GetFrame(base.Id, frame);
	}

	public void Generate(string id, int sequenceLength, int numLocations, int numSuspects, bool detectiveCanDie)
	{
		base.Id = id;
		DetectiveCanDie = detectiveCanDie;
		RandomSeed = Random.Range(0, 10000);
		SequenceLength = sequenceLength;
		GenerateCorrectOreder();
		GenerateClues();
		GenerateArrests(numLocations, numSuspects);
		base.Location = new Location(LocationDatabase.Instance.Items[Random.Range(0, 160)]);
		Scores = new int[5];
		for (int i = 0; i < Scores.Length; i++)
		{
			Scores[i] = sequenceLength * 100 - i * 50;
		}
		Initialize();
	}

	public string GetFrameName(int frameIndexInSequence)
	{
		int num = CorrectOrder[frameIndexInSequence];
		string id = $"{base.Id}_FRAME{num:00}";
		return TextDatabase.GetLocalizedText(id);
	}

	public void Initialize()
	{
		base.WitnessNames = new LocalizedTextCollectionPattern("RGIClueTitle");
		base.Clues = new RGInvestigationClueTexts(this);
		base.SuspectNames = new LocalizedTextCollectionPattern("RGISuspectName");
		arrests = new InvestigationData.InvestigationArrestData[Locations.Count];
		int score = (Scores[0] + Scores[1]) / 2;
		for (int i = 0; i < arrests.Length; i++)
		{
			InvestigationData.InvestigationArrestData investigationArrestData = new InvestigationData.InvestigationArrestData();
			investigationArrestData.LocationId = $"LOCATION{Locations[i]:0000}";
			if (i < base.NumSuspects)
			{
				investigationArrestData.ActualOffenders = new int[1] { i + 1 };
				investigationArrestData.PossibleOffenders = new int[Locations.Count - 1];
				int num = 0;
				for (int j = 0; j < base.NumSuspects; j++)
				{
					int num2 = j + 1;
					if (num2 != investigationArrestData.ActualOffenders[0])
					{
						investigationArrestData.PossibleOffenders[num] = num2;
						investigationArrestData.Score = score;
						num++;
					}
				}
			}
			else
			{
				investigationArrestData.ActualOffenders = new int[0];
				investigationArrestData.PossibleOffenders = new int[base.NumSuspects];
				for (int k = 0; k < base.NumSuspects; k++)
				{
					investigationArrestData.PossibleOffenders[k] = k + 1;
				}
			}
			arrests[i] = investigationArrestData;
		}
		Initialize(16, CorrectOrder, Scores, arrests, DetectiveCanDie);
	}

	protected override string GetArrestDescription(int arrestIndex)
	{
		int num = (RandomSeed + arrestIndex) % 13 + 1;
		return TextDatabase.GetLocalizedText("RGILocationDescription" + num);
	}

	protected override void OnDeserialization2()
	{
		Initialize();
	}

	private void GenerateCorrectOreder()
	{
		List<int> list = new List<int>();
		list.Add(1);
		list.Add(2);
		list.Add(3);
		list.Add(4);
		list.Add(5);
		list.Add(6);
		list.Add(7);
		list.Add(8);
		List<int> list2 = ListRandomizer.Randomize(list);
		list2.RemoveRange(0, 8 - SequenceLength);
		for (int i = 0; i < list2.Count; i++)
		{
			List<int> list3 = (list = list2);
			int index2;
			int index = (index2 = i);
			index2 = list[index2];
			list3[index] = index2 + ((Random.Range(0, 100) >= 50) ? 8 : 0);
		}
		CorrectOrder = new int[SequenceLength];
		for (int j = 0; j < SequenceLength; j++)
		{
			CorrectOrder[j] = list2[j];
		}
	}

	private void GenerateClues()
	{
		RGIClues = new List<RGInvestigationClue>();
		for (int i = 0; i < 7 && i < SequenceLength; i++)
		{
			RGInvestigationClue clue = null;
			do
			{
				clue = new RGInvestigationClue();
				clue.ClueType = (RGIClueTypes)Random.Range(0, 3);
				switch (clue.ClueType)
				{
				case RGIClueTypes.Before:
					clue.First = Random.Range(0, SequenceLength - 1);
					clue.Second = Random.Range(clue.First + 1, SequenceLength);
					break;
				case RGIClueTypes.After:
					clue.First = Random.Range(1, SequenceLength);
					clue.Second = Random.Range(0, clue.First);
					break;
				case RGIClueTypes.Between:
					clue.Middle = Random.Range(1, SequenceLength - 1);
					clue.First = Random.Range(0, clue.Middle);
					clue.Second = Random.Range(clue.Middle + 1, SequenceLength);
					break;
				}
			}
			while (RGIClues.Find((RGInvestigationClue c) => c.AreSame(clue)) != null);
			RGIClues.Insert(Random.Range(0, RGIClues.Count + 1), clue);
		}
	}

	private void GenerateArrests(int numLocations, int numSuspects)
	{
		base.NumSuspects = numSuspects;
		Locations = new List<int>();
		for (int i = 0; i < numLocations; i++)
		{
			int num = 0;
			do
			{
				num = Random.Range(1, 160);
			}
			while (Locations.Contains(num));
			Locations.Add(num);
		}
	}
}
