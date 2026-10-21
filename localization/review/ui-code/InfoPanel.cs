using TMPro;
using UnityEngine;

public class InfoPanel : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Day;

	[SerializeField]
	private TextMeshProUGUI Time;

	[SerializeField]
	private TextMeshProUGUI Money;

	[SerializeField]
	private Color SlowmoColor = Color.gray;

	[SerializeField]
	private Color PausedColor = Color.red;

	private SystemLanguage? language;

	private int previousSeconds = -1;

	private int previousMoney;

	private void Start()
	{
		UpdateDay();
	}

	private void Update()
	{
		UpdateDay();
		UpdateTime();
		UpdateMoney();
	}

	private void UpdateDay()
	{
		if (GameSettings.Current != null)
		{
			SystemLanguage? systemLanguage = language;
			if (systemLanguage.GetValueOrDefault() != GameSettings.Current.Language || !systemLanguage.HasValue)
			{
				language = GameSettings.Current.Language;
				Day.text = TextDatabase.GetLocalizedText("Day") + " " + GameManager.State.Day + ",";
			}
		}
	}

	private void UpdateTime()
	{
		if (GameManager.IsPaused || GameManager.State.ShiftFinished)
		{
			Time.color = PausedColor;
		}
		else if (GameManager.TimeScale < 1f)
		{
			Time.color = SlowmoColor;
		}
		else
		{
			Time.color = Color.black;
		}
		int second = GameManager.State.TimeOfDay.Second;
		if (second != previousSeconds)
		{
			Time.text = GameManager.State.TimeOfDay.ToString("HH:mm");
		}
		previousSeconds = second;
	}

	private void UpdateMoney()
	{
		int money = GameManager.State.Jack.Money;
		if (money != previousMoney)
		{
			Money.text = TextFormatter.Money(money);
		}
		previousMoney = money;
	}
}
