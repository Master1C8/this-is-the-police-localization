using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BacklogDayItem : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Date;

	[SerializeField]
	private BacklogMessageItem ItemTemplate;

	[SerializeField]
	private Transform Grid;

	private List<BacklogMessage> messages = new List<BacklogMessage>();

	public int Day { get; internal set; }

	public void Initialize(int day)
	{
		Day = day;
		DateTime date = GameParametersDatabase.Instance.StartingDate.AddDays(day - 1);
		Date.text = GameUtilities.DateToStringLong(date);
	}

	public void AddMessage(BacklogMessage message)
	{
		if (!messages.Contains(message))
		{
			AddItem(message);
		}
	}

	private void AddItem(BacklogMessage message)
	{
		BacklogMessageItem component = UnityEngine.Object.Instantiate(ItemTemplate.gameObject).GetComponent<BacklogMessageItem>();
		component.transform.SetParent(Grid);
		component.transform.localScale = new Vector3(1f, 1f, 1f);
		component.Initialie(message);
		messages.Add(message);
	}
}
