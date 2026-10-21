using System;
using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

[Serializable]
public class SerialKillerMurder
{
	private SerialKillerData data;

	private bool spawnedMurderPins;

	private bool spawnedEvidencePins;

	private ResourceRequest murderImageRequest;

	private ResourceRequest cardRequest;

	private ResourceRequest evidenceRequest;

	private ResourceRequest[] framesRequests;

	public string Id { get; set; }

	public int Number { get; set; }

	public Location Location => new Location(LocationDatabase.Instance[data.LocationId]);

	public bool ClueFound { get; set; }

	public bool FramesFound { get; set; }

	public int RightFrameIndex => data.RightFrameIndex;

	public int SelectedFrameIndex { get; set; }

	public int FrameOrderInSequence => data.FrameOrder;

	public bool EvidenceFound { get; set; }

	public int EvidenceDay { get; set; }

	public float EvidenceTimeOfDay { get; set; }

	public bool EvidenceTimedOut => GameManager.State.Day > EvidenceDay + 1 || (GameManager.State.Day > EvidenceDay && GameManager.State.HoursPassed >= EvidenceTimeOfDay - 0.1f);

	public List<bool> LocationsChecked { get; set; }

	public string Message => TextDatabase.GetLocalizedText(Id + "_MESSAGE");

	public SVGAsset MurderImage
	{
		get
		{
			if (murderImageRequest != null && murderImageRequest.isDone)
			{
				return murderImageRequest.asset as SVGAsset;
			}
			return SerialKillerDatabase.GetMurderImage(Id);
		}
	}

	public SVGAsset CardImage
	{
		get
		{
			if (cardRequest != null && cardRequest.isDone)
			{
				return cardRequest.asset as SVGAsset;
			}
			return SerialKillerDatabase.GetCardImage(Id);
		}
	}

	public SVGAsset EvidenceImage
	{
		get
		{
			if (evidenceRequest != null && evidenceRequest.isDone)
			{
				return evidenceRequest.asset as SVGAsset;
			}
			return SerialKillerDatabase.GetEvidenceImage(Id);
		}
	}

	public string EvidenceText
	{
		get
		{
			if (Id == "MURDER5")
			{
				return TextDatabase.GetLocalizedText("SerialKillerEvidence5Text");
			}
			return string.Empty;
		}
	}

	public SerialKillerMurder()
	{
		LocationsChecked = new List<bool>();
	}

	public SVGAsset GetFrame(int index)
	{
		if (framesRequests != null && framesRequests[index - 1].isDone)
		{
			return framesRequests[index - 1].asset as SVGAsset;
		}
		return SerialKillerDatabase.GetFrameImage(Id, index);
	}

	public void StartTheDay()
	{
		spawnedEvidencePins = false;
		spawnedMurderPins = false;
		SpawnInvestigationPin();
		SpawnEvidencePins();
	}

	public void Initialize(SerialKillerData data)
	{
		this.data = data;
		Id = data.Id;
		for (int i = 0; i < data.EvidenceLocationIds.Count; i++)
		{
			LocationsChecked.Add(item: false);
		}
	}

	public void OnMessageRecieved()
	{
		ClueFound = true;
		GameManager.State.SerialKiller.NewItemFound = true;
		if (EvidenceDay == 0)
		{
			EvidenceDay = GameManager.State.Day;
			EvidenceTimeOfDay = GameManager.State.HoursPassed;
			SpawnEvidencePins();
		}
	}

	public void OnDeserialization()
	{
		data = SerialKillerDatabase.Instance[Id];
	}

	public void SpawnInvestigationPin()
	{
		if (!FramesFound && !spawnedMurderPins)
		{
			spawnedMurderPins = true;
			SerialKillerMurderAssignment assignment = new SerialKillerMurderAssignment(this, delegate
			{
				FramesFound = true;
				GameManager.State.SerialKiller.NewItemFound = true;
			});
			DayManager.Instance.AddAssignmentInstanly(assignment);
		}
	}

	public void SpawnEvidencePins()
	{
		if (EvidenceFound || !ClueFound || GameManager.State.SerialKiller.IsCollaboaratingWithFeds || EvidenceTimedOut || spawnedEvidencePins)
		{
			return;
		}
		spawnedEvidencePins = true;
		List<SerialKillerEvidenceAssignment> list = new List<SerialKillerEvidenceAssignment>();
		for (int i = 0; i < data.EvidenceLocationIds.Count; i++)
		{
			if (!LocationsChecked[i])
			{
				int num = i + 1;
				SerialKillerEvidenceAssignment item = new SerialKillerEvidenceAssignment(this, num, num == data.RightLocationIndex, OnDetectivesArrived);
				list.Add(item);
			}
		}
		while (list.Count > 0)
		{
			int index = UnityEngine.Random.Range(0, list.Count);
			SerialKillerEvidenceAssignment assignment = list[index];
			list.RemoveAt(index);
			DayManager.Instance.AddAssignmentInstanly(assignment);
		}
		ShowStartTutorial();
	}

	public void PreloadAssets()
	{
		murderImageRequest = SerialKillerDatabase.GetMurderImageAsync(Id);
		cardRequest = SerialKillerDatabase.GetCardImageAsync(Id);
		evidenceRequest = SerialKillerDatabase.GetEvidenceImageAsync(Id);
		framesRequests = new ResourceRequest[3];
		for (int i = 0; i < 3; i++)
		{
			framesRequests[i] = SerialKillerDatabase.GetFrameImageAsync(Id, i + 1);
		}
	}

	private void OnDetectivesArrived(int index)
	{
		if (index == data.RightLocationIndex)
		{
			EvidenceFound = true;
			GameManager.State.SerialKiller.NewItemFound = true;
		}
		else
		{
			LocationsChecked[index - 1] = true;
		}
	}

	public Location GetLocation(int index)
	{
		return new Location(LocationDatabase.Instance[data.EvidenceLocationIds[index - 1]]);
	}

	private void ShowStartTutorial()
	{
		if (GameManager.State.Day != GameParametersDatabase.Instance.SerialKillerStartDay)
		{
			return;
		}
		DayManager.Instance.ScheduleAction(GameManager.State.HoursPassed + 0.1f, delegate
		{
			string localizedText = TextDatabase.GetLocalizedText("SerialKillerTutorial1Message");
			BaseWindowSingleton<DeputyTutorialStartWindow>.Instance.Show(localizedText, delegate(bool answer)
			{
				GameSettings.Current.Tutorial.SerialKillerEnabled = answer;
				GameSettings.Current.Tutorial.SerialKillerNotebookShown = false;
				GameSettings.Current.Save();
			});
		});
	}
}
