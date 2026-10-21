using TMPro;
using UnityEngine;

public class SandboxResultsWindow : BaseWindow
{
	[SerializeField]
	private TextMeshProUGUI DaysPlayed;

	[SerializeField]
	private TextMeshProUGUI MaximumSalary;

	[SerializeField]
	private TextMeshProUGUI MoneyEarned;

	[SerializeField]
	private TextMeshProUGUI MoneySpent;

	[SerializeField]
	private TextMeshProUGUI AssignmentsCompleted;

	[SerializeField]
	private TextMeshProUGUI AssignmentsFailed;

	[SerializeField]
	private TextMeshProUGUI MafiaAssignmentsCompleted;

	[SerializeField]
	private TextMeshProUGUI InvestigationsCompleted;

	[SerializeField]
	private TextMeshProUGUI InvestigationsFailed;

	[SerializeField]
	private TextMeshProUGUI MaxNumEmployees;

	[SerializeField]
	private TextMeshProUGUI OfficersDied;

	[SerializeField]
	private TextMeshProUGUI DetectivesDied;

	[SerializeField]
	private TextMeshProUGUI CiviliansDied;

	[SerializeField]
	private TextMeshProUGUI OfficersFired;

	[SerializeField]
	private TextMeshProUGUI DetectivesFired;

	[SerializeField]
	private TextMeshProUGUI IllegalActivities;

	private bool ending;

	public void EndTheGame()
	{
		if (!ending)
		{
			ending = true;
			GameManager.EndSandboxGame();
			GameLevelManager.LoadLevel("MainMenu", checkpoint: false);
			Close();
		}
	}

	private void Start()
	{
		SetResults();
	}

	private void SetResults()
	{
		GameState state = GameManager.State;
		DaysPlayed.text = state.Day.ToString();
		MaximumSalary.text = state.Jack.MaxSalary.ToString();
		MoneyEarned.text = state.Jack.MoneyEarned.ToString();
		MoneySpent.text = state.Jack.MoneySpent.ToString();
		AssignmentsCompleted.text = state.CrimesSolved.ToString();
		AssignmentsFailed.text = state.CrimesFailed.ToString();
		MafiaAssignmentsCompleted.text = state.Mafia.AssignmentsCompleted.ToString();
		InvestigationsCompleted.text = state.Investigations.NumCasesSolved.ToString();
		InvestigationsFailed.text = (state.Investigations.Investigations.Count - state.Investigations.NumCasesSolved).ToString();
		MaxNumEmployees.text = state.Employees.MaxNumEmployees.ToString();
		OfficersDied.text = state.Employees.OfficersDied.ToString();
		DetectivesDied.text = state.Employees.DetectivesDied.ToString();
		CiviliansDied.text = state.CiviliansDied.ToString();
		OfficersFired.text = state.Employees.OfficersFired.ToString();
		DetectivesFired.text = state.Employees.DetectivesFired.ToString();
		IllegalActivities.text = state.LabourUnion.NumIllegalActivities.ToString();
	}
}
