using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LoadGameWindow : BaseWindowSingleton<LoadGameWindow>
{
	[SerializeField]
	private OptionsList Months;

	[SerializeField]
	private CalendarDayButton DayButtonTemplate;

	[SerializeField]
	private GameObject EmptyDayTemplate;

	[SerializeField]
	private TextMeshProUGUI InfoDate;

	[SerializeField]
	private TextMeshProUGUI InfoMoney;

	[SerializeField]
	private UIGroupNavigation Navigation;

	private bool clicked;

	private List<GameObject> emptyDays = new List<GameObject>();

	private List<CalendarDayButton> days = new List<CalendarDayButton>();

	public override void Open()
	{
		base.Open();
		Initialize();
	}

	public void OnMonthChanged()
	{
		InitializeMonth(GetCurrentMonth());
	}

	private void OnDaySelected(int day)
	{
		GameState saveData = GetSaveData(day);
		if (saveData != null)
		{
			UpdateInfo(saveData.Day + 1, saveData.Jack.Money);
		}
		else
		{
			UpdateInfo(1, GameParametersDatabase.Instance.InitialMoneyInBank);
		}
	}

	private void UpdateInfo(int dayNumbre, int money)
	{
		InfoDate.text = TextDatabase.GetLocalizedText("Day") + " " + dayNumbre;
		InfoMoney.text = TextFormatter.Money(money);
	}

	private void OnDayClick(int day)
	{
		if (clicked)
		{
			return;
		}
		clicked = true;
		GameState saveData = GetSaveData(day);
		if (saveData != GameManager.GameSave.LastDay)
		{
			BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("LoadGameConfirmation"), delegate(bool accepted)
			{
				if (accepted)
				{
					LoadGame(saveData);
				}
				else
				{
					clicked = false;
				}
			});
		}
		else
		{
			LoadGame(saveData);
		}
	}

	private static void LoadGame(GameState saveData)
	{
		int day = saveData?.Day ?? (-1);
		GameLevelManager.LoadDay(day);
	}

	private void Initialize()
	{
		InfoDate.text = string.Empty;
		InfoMoney.text = string.Empty;
		InitializeMonthList();
		InitializeMonth(GetCurrentMonth(), selectLastItem: true);
	}

	private void InitializeMonthList()
	{
		Months.Clear();
		DateTime dateTime = new DateTime(GameParametersDatabase.Instance.StartingYear, GameParametersDatabase.Instance.StartingMonth, 1);
		GameState lastDay = GameManager.GameSave.LastDay;
		DateTime dateToLoad = lastDay.DateToLoad;
		while (dateTime <= dateToLoad)
		{
			AddMonth(dateTime.Month);
			dateTime = dateTime.AddMonths(1);
		}
		Months.CurrentIndex = Months.Count - 1;
	}

	private void AddMonth(int month)
	{
		Months.AddItem(TextDatabase.GetLocalizedText("Month" + month));
	}

	private void InitializeMonth(int month, bool selectLastItem = false)
	{
		ClearDays();
		DateTime date = new DateTime(GameParametersDatabase.Instance.StartingYear, 1, 1).AddMonths(month - 1);
		if (month < GameParametersDatabase.Instance.StartingMonth)
		{
			date = date.AddYears(1);
		}
		int num = (int)(6 + date.DayOfWeek) % 7;
		for (int i = 0; i < num; i++)
		{
			AddEmptyDay();
		}
		int num2 = 0;
		while (date.Month == month)
		{
			SetupDayButton(date);
			date = date.AddDays(1.0);
			num2++;
		}
		Navigation.Activate(autoActivate: true);
		if (selectLastItem)
		{
			Navigation.SelectLastItem();
		}
	}

	private void ClearDays()
	{
		DayButtonTemplate.gameObject.SetActive(value: false);
		EmptyDayTemplate.gameObject.SetActive(value: false);
		foreach (GameObject emptyDay in emptyDays)
		{
			UnityEngine.Object.DestroyImmediate(emptyDay);
		}
		emptyDays.Clear();
		foreach (CalendarDayButton day in days)
		{
			day.gameObject.SetActive(value: false);
		}
	}

	private void AddEmptyDay()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(EmptyDayTemplate);
		gameObject.transform.SetParent(DayButtonTemplate.transform.parent);
		gameObject.transform.SetSiblingIndex(EmptyDayTemplate.transform.GetSiblingIndex());
		gameObject.transform.localScale = Vector3.one;
		gameObject.SetActive(value: true);
		emptyDays.Add(gameObject);
	}

	private void SetupDayButton(DateTime date)
	{
		CalendarDayButton dayButton = GetDayButton(date.Day - 1);
		bool flag = ShouldBeAvailable(date);
		dayButton.Initialize(date.Day, flag, OnDaySelected, OnDayClick);
	}

	private bool ShouldBeAvailable(DateTime date)
	{
		if (GameParametersDatabase.Instance.StartingDate.Month == date.Month && GameParametersDatabase.Instance.StartingDate.Day == date.Day)
		{
			return true;
		}
		if (GameManager.GameSave.LastDay.DateToLoad.Month == date.Month && GameManager.GameSave.LastDay.DateToLoad.Day == date.Day)
		{
			return true;
		}
		GameState saveData = GetSaveData(date.Day);
		if (saveData != null)
		{
			if (saveData.IsForcedCheckPoint)
			{
				return true;
			}
			if (date.DayOfWeek == DayOfWeek.Monday)
			{
				return true;
			}
		}
		return false;
	}

	private int GetCurrentMonth()
	{
		int num = Months.CurrentIndex + GameParametersDatabase.Instance.StartingMonth;
		if (num > 12)
		{
			num -= 12;
		}
		return num;
	}

	private GameState GetSaveData(int dayInMonth)
	{
		int currentMonth = GetCurrentMonth();
		if (GameParametersDatabase.Instance.StartingDate.Month == currentMonth && GameParametersDatabase.Instance.StartingDate.Day == dayInMonth)
		{
			return null;
		}
		foreach (GameState finishedDay in GameManager.GameSave.FinishedDays)
		{
			if (finishedDay.DateToLoad.Day == dayInMonth && finishedDay.DateToLoad.Month == currentMonth)
			{
				return finishedDay;
			}
		}
		return null;
	}

	private CalendarDayButton GetDayButton(int dayIndex)
	{
		CalendarDayButton calendarDayButton = null;
		if (days.Count > dayIndex)
		{
			calendarDayButton = days[dayIndex];
		}
		else
		{
			calendarDayButton = UnityEngine.Object.Instantiate(DayButtonTemplate.gameObject).GetComponent<CalendarDayButton>();
			calendarDayButton.transform.SetParent(DayButtonTemplate.transform.parent);
			calendarDayButton.transform.localScale = Vector3.one;
			days.Add(calendarDayButton);
		}
		calendarDayButton.gameObject.SetActive(value: true);
		return calendarDayButton;
	}
}
