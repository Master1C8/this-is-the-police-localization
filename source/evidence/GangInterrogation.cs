using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

public class GangInterrogation
{
	private const float maxPoints = 10f;

	private GangData gangData;

	public Gang Gang { get; private set; }

	public Sprite Portrait => Gang.Members[Gang.Members.Count - 1].Portrait;

	public SVGAsset InterrogationImage => GangDatabase.GetGangInterroationImage(Gang.Id);

	public string Name => Gang.Members[Gang.Members.Count - 1].Name;

	public int Age => gangData.Age;

	public GenderTypes Gender => gangData.Gender;

	public string MedicalExamination => TextDatabase.GetLocalizedText(gangData.Id + "_MEDICAL");

	public string AdditionalInfo => TextDatabase.GetLocalizedText(gangData.Id + "_ADDITIONAL");

	public string Confession => TextDatabase.GetLocalizedText(gangData.Id + "_CONFESSION");

	public List<GangInterrogationQuestionPack> QuestionPacks { get; private set; }

	public List<TortureOption> Tortures { get; private set; }

	public float HP { get; private set; }

	public float WP { get; private set; }

	public bool HasFainted { get; private set; }

	public bool IsReanimated { get; private set; }

	public bool IsDead { get; private set; }

	public bool IsTortureSuccessful => !IsDead && WP == 0f;

	public bool Failed => Gang.IsClosed;

	public GangInterrogation(Gang gang)
	{
		Gang = gang;
		gangData = GangDatabase.Instance[gang.Id];
		HP = 1f;
		WP = 1f;
		InitializeQuestions();
		InitializeTorture();
	}

	public TortureOption GetTortureByType(GangTortureTypes type)
	{
		foreach (TortureOption torture in Tortures)
		{
			if (torture.Type == type)
			{
				return torture;
			}
		}
		return null;
	}

	public void UseTorture(TortureOption torture)
	{
		GameManager.State.CityHall.OnTortureUsed();
		HP += (float)torture.HP / 10f;
		HP = Mathf.Clamp01(HP);
		if (HP <= 0.1f)
		{
			HP = 0f;
		}
		WP += (float)torture.WP / 10f;
		WP = Mathf.Clamp01(WP);
		if (WP <= 0.1f)
		{
			WP = 0f;
		}
		if (HP == 0f)
		{
			if (!HasFainted)
			{
				HasFainted = true;
				GameManager.State.CityHall.OnSuspectFaintedUnderTorture();
			}
			else
			{
				IsDead = true;
				GameManager.State.CityHall.OnSuspectDiedUnderTorture();
				Fail();
			}
		}
		if (IsTortureSuccessful)
		{
			Success();
		}
	}

	public void Success()
	{
		Gang.Members[Gang.Members.Count - 1].IsInterrogated = true;
	}

	public void Fail()
	{
		Gang.Close();
	}

	public void Reanimate()
	{
		HP = (float)GameParametersDatabase.Instance.TortureHealthAfterReanimate / 100f;
		IsReanimated = true;
	}

	private void InitializeQuestions()
	{
		List<GangInterrogationData> gangInterrogation = GangInterrogationDatabase.Instance.GetGangInterrogation(Gang.Id);
		QuestionPacks = new List<GangInterrogationQuestionPack>();
		GangInterrogationQuestionPack gangInterrogationQuestionPack = null;
		foreach (GangInterrogationData item in gangInterrogation)
		{
			if (gangInterrogationQuestionPack == null || gangInterrogationQuestionPack.Index != item.PackIndex)
			{
				gangInterrogationQuestionPack = new GangInterrogationQuestionPack();
				gangInterrogationQuestionPack.Index = item.PackIndex;
				QuestionPacks.Add(gangInterrogationQuestionPack);
			}
			gangInterrogationQuestionPack.Add(new GangInterrogationQuestion(item));
		}
	}

	private void InitializeTorture()
	{
		Tortures = new List<TortureOption>();
		GangTortureData[] items = GangTortureDatabase.Instance.Items;
		foreach (GangTortureData gangTortureData in items)
		{
			if (string.IsNullOrEmpty(gangTortureData.GangId) || gangTortureData.GangId == Gang.Id)
			{
				Tortures.Add(new TortureOption(gangTortureData));
			}
		}
	}
}
