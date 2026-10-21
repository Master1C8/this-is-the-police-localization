using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class WildCorruptionist : MonoBehaviour
{
	[SerializeField]
	private GameObject Background;

	[SerializeField]
	private WCCrossHair crossHair;

	[SerializeField]
	private WCScreenFlash screenFlash;

	[SerializeField]
	private WCScore Score;

	[SerializeField]
	private GameObject YouWinText;

	[SerializeField]
	private GameObject YouLoseText;

	[SerializeField]
	private TextMeshProUGUI ScoreText;

	[SerializeField]
	private WCScreen[] Screens;

	private int score;

	private int currentScreen;

	public WCCrossHair CrossHair => crossHair;

	public WCScreenFlash ScreenFlash => screenFlash;

	public static WildCorruptionist Instance { get; private set; }

	public bool IsPaused { get; private set; }

	public void Pause()
	{
		CustomCursor.FadeIn();
		IsPaused = true;
		Time.timeScale = 0f;
	}

	public void Resume()
	{
		CustomCursor.FadeOut();
		IsPaused = false;
		Time.timeScale = 1f;
	}

	public void GoToNextScreen(float duration)
	{
		if (currentScreen < Screens.Length - 1)
		{
			Background.SetActive(value: true);
			Screens[currentScreen].Exit(duration);
			currentScreen++;
			Screens[currentScreen].Enter(duration);
		}
	}

	public void AddScore(int value, Vector2 position)
	{
		score += value;
		Score.Show(value, position);
	}

	public void GamOver(bool playerWon)
	{
		if (playerWon)
		{
			score = 500000;
			YouWinText.SetActive(value: true);
		}
		else
		{
			YouLoseText.SetActive(value: true);
		}
		ScoreText.gameObject.SetActive(value: true);
		ScoreText.text = "Score: $" + score;
		StartCoroutine(GamOverCoroutine());
	}

	private IEnumerator GamOverCoroutine()
	{
		yield return new WaitForSeconds(1f);
		yield return new WaitUntil(() => InputManager.AnyButtonDown);
		GameLevelManager.LoadLevel("DayStart", checkpoint: true);
	}

	private void Start()
	{
		Instance = this;
		CustomCursor.FadeOut();
		Background.SetActive(value: false);
		for (int i = 0; i < Screens.Length; i++)
		{
			Screens[i].gameObject.SetActive(value: false);
		}
		currentScreen = 0;
		Screens[currentScreen].Enter(0f);
		ScreenFade.DistortionEnabled = true;
		InitializeDay();
	}

	private void InitializeDay()
	{
		GameManager.InitializeNewDay();
		GameManager.State.Day = GameParametersDatabase.Instance.ComaEndDay - 1;
		GameManager.State.IsForcedCheckPoint = true;
		GameManager.State.Jack.ClearMusicLibrary();
		List<Employee> list = ListRandomizer.Randomize(GameManager.State.Employees.Employees);
		list.RemoveAll((Employee e) => e.Type == ResourceTypes.Detective || e.IsFired || e.IsUnderInvestigation || e.IsDead);
		for (int num = 0; num < 5 && num < list.Count; num++)
		{
			if (num < 2)
			{
				list[num].Kill();
				list[num].DeclareDead();
				list[num].HadFuneral = true;
				Debug.Log("Killed " + list[num].FullName);
			}
			else if (num < 4)
			{
				ChangeProfessionalism(list[num], 0.7f);
			}
			else
			{
				ChangeProfessionalism(list[num], 1.5f);
			}
		}
		GameManager.State.Employees.DeclareAllSoulsDead();
		GameManager.State.Employees.ClearFunerals();
		GameManager.State.Employees.Candidates.RefreshListIfNoCandidates();
		CandidateCollection candidates = GameManager.State.Employees.Candidates;
		if (candidates.Count > 0)
		{
			string id = candidates[Random.Range(0, candidates.Count)];
			Employee employee = new Employee();
			employee.Initialize(id);
			GameManager.State.Employees.Candidates.Hire(employee, ShiftsExtension.RandomShift);
			Debug.Log("Hired: " + employee.FullName + " to " + employee.Shift.GetText());
		}
		if (GameManager.State.Employees.CopSlots < GameManager.State.Employees.NumCops)
		{
			GameManager.State.Employees.CopSlots = GameManager.State.Employees.NumCops;
		}
		if (GameManager.State.Employees.DetectivesSlots < GameManager.State.Employees.NumDetectives)
		{
			GameManager.State.Employees.DetectivesSlots = GameManager.State.Employees.NumDetectives;
		}
		if (GameManager.State.Mafia.Loyalty < GameParametersDatabase.Instance.MafiaDissatisfactionThreshold)
		{
			GameManager.State.Mafia.Loyalty = GameParametersDatabase.Instance.MafiaDissatisfactionThreshold;
		}
		if (GameManager.State.CityHall.Loyalty < GameParametersDatabase.Instance.InitialCHL)
		{
			GameManager.State.CityHall.Loyalty = GameParametersDatabase.Instance.InitialCHL;
		}
		if (GameManager.State.Employees.TeamLoyalty < GameParametersDatabase.Instance.InitialTL)
		{
			GameManager.State.Employees.TeamLoyalty = GameParametersDatabase.Instance.InitialTL;
		}
		GameManager.State.LabourUnion.ClearComplaints();
	}

	private void OnDestroy()
	{
		CustomCursor.FadeIn();
		ScreenFade.DistortionEnabled = false;
		Instance = null;
		Time.timeScale = 1f;
	}

	private void ChangeProfessionalism(Employee employee, float coef)
	{
		int professionalism = employee.Professionalism;
		int professionalism2 = Mathf.RoundToInt((float)professionalism * coef / 5f) * 5;
		employee.Professionalism = professionalism2;
		if (coef < 1f)
		{
			Debug.Log("Decreased professionalism of " + employee.FullName + " from " + professionalism + " to " + employee.Professionalism);
		}
		else
		{
			Debug.Log("Increase professionalism of " + employee.FullName + " from " + professionalism + " to " + employee.Professionalism);
		}
	}
}
