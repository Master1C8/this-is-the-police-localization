using System.Collections.Generic;
using UnityEngine;

public class InvestigationArrest : Assignment
{
	private string arrestTitle;

	private string description;

	private int arrestIndex;

	private InvestigationData.InvestigationArrestData data;

	private List<Employee> Cops = new List<Employee>();

	public override string Title => Investigation.Title;

	public string ArrestTitle => arrestTitle;

	public override string Description => description;

	public override bool TimedOut => GameManager.State.ShiftFinished || Investigation.AllSuspectsCaught || Investigation.SuspectHasEscaped;

	public override Sprite Image => Investigation.Image;

	public override PoliticalViewTypes PoliticalView => Investigation.PoliticalView;

	public override Color Color => GameParametersDatabase.Instance.InvesigationColor;

	public Employee LeadDetective => Investigation.LeadDetective;

	public bool LeadDetectiveAvailable { get; internal set; }

	public bool IsWrongPlace => data.ActualOffenders.Length == 0;

	public CrimeResult Result { get; private set; }

	public Investigation Investigation { get; private set; }

	public InvestigationArrest(Investigation investigation, InvestigationData.InvestigationArrestData data, int arrestIndex, string description)
	{
		Investigation = investigation;
		this.arrestIndex = arrestIndex;
		this.data = data;
		base.Location = new Location(LocationDatabase.Instance[data.LocationId]);
		arrestTitle = TextDatabase.GetLocalizedText("InvestigationArrestTitle") + " ";
		for (int i = 0; i < data.PossibleOffenders.Length; i++)
		{
			arrestTitle += investigation.SuspectNames[data.PossibleOffenders[i] - 1];
			if (i < data.PossibleOffenders.Length - 1)
			{
				arrestTitle += ", ";
			}
		}
		for (int j = 0; j < data.ActualOffenders.Length; j++)
		{
			arrestTitle += investigation.SuspectNames[data.ActualOffenders[j] - 1];
			if (j < data.PossibleOffenders.Length - 1)
			{
				arrestTitle += ", ";
			}
		}
		this.description = description;
		Result = new CrimeResult();
	}

	public override void SendOfficers(List<Resource> resources)
	{
		if (LeadDetectiveAvailable)
		{
			resources.Insert(0, LeadDetective);
		}
		base.SendOfficers(resources);
	}

	protected override void OnOfficersArrived()
	{
		GetCops();
		if (LeadDetective.IsDead || Cops.Count == 0)
		{
			FailBecauseNoCopsArrived();
		}
		if (IsWrongPlace)
		{
			ExecuteResult(CrimeResults.None);
			FinishCall(successfullyArrived: true, goBackInstantly: false);
		}
		else
		{
			Simulate();
		}
	}

	private void FailBecauseNoCopsArrived()
	{
		if (IsWrongPlace)
		{
			ExecuteResult(CrimeResults.None);
		}
		else
		{
			List<CrimeResults> list = GeneratePossibleResults();
			ExecuteResult(list[list.Count - 1]);
		}
		FinishCall(successfullyArrived: false, goBackInstantly: false);
	}

	private void Simulate()
	{
		float num = CalculateJobPoints();
		float num2 = CalculateSRM();
		float score = num * (num2 / 100f);
		List<CrimeResults> results = GeneratePossibleResults();
		CrimeResults result = GetResultByScore(results, new int[1] { data.Score }, score);
		if (!LeadDetectiveAvailable && Random.Range(0, 100) <= GameParametersDatabase.Instance.InvestigationArrestNoLeadFailRate)
		{
			result = CrimeResults.CopsUnharmed | CrimeResults.CiviliansUnharmed;
		}
		ExecuteResult(result);
		FinishCall(successfullyArrived: true, goBackInstantly: false);
	}

	private void ExecuteResult(CrimeResults result)
	{
		Debug.Log("Arrest results: " + result);
		Result.Result = result;
		int num = 0;
		if (!IsWrongPlace)
		{
			foreach (Employee cop in Cops)
			{
				if (!cop.IsDead)
				{
					num++;
					if (result == CrimeResults.BestResult)
					{
						Result.ProfessionalismChanges[cop.Id] = new ProfessionalismChange(cop, GameParametersDatabase.Instance.InvestigationArrestProfessionalismAward, anyoneDied: false);
					}
					else
					{
						Result.ProfessionalismChanges[cop.Id] = new ProfessionalismChange(cop, GameParametersDatabase.Instance.InvestigationArrestProfessionalismPenalty, anyoneDied: false);
					}
				}
			}
		}
		Investigation.OnArrestLocationInvestigated(arrestIndex, result == CrimeResults.BestResult);
		MessageList.Instance.AddNewMessage(Investigation.Title, TextDatabase.GetLocalizedText("CrimeReportMessage"), delegate
		{
			BaseWindowSingleton<CrimeReportWindow>.Instance.Show(this);
		});
	}

	private float CalculateSRM()
	{
		float minCrimeSRMPercent = GameParametersDatabase.Instance.MinCrimeSRMPercent;
		float num = GameParametersDatabase.Instance.MaxCrimeSRMPercent;
		if (base.HasSwat)
		{
			num += GameParametersDatabase.Instance.SwatSRMChangePercent;
		}
		return Random.Range(minCrimeSRMPercent, num);
	}

	private List<CrimeResults> GeneratePossibleResults()
	{
		List<CrimeResults> list = new List<CrimeResults>();
		list.Add(CrimeResults.BestResult);
		list.Add(CrimeResults.CopsUnharmed | CrimeResults.CiviliansUnharmed);
		return list;
	}

	private void GetCops()
	{
		Cops.Clear();
		List<Employee> list = new List<Employee>();
		for (int i = 0; i < base.AllocatedResources.Count; i++)
		{
			if (base.AllocatedResources[i] is Employee employee)
			{
				if (employee.IsDead)
				{
					list.Add(employee);
					base.AllocatedResources.Remove(employee);
				}
				else
				{
					Cops.Add(employee);
				}
			}
		}
	}
}
