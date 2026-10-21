using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReinforcementsDispatchWindow : DispatchWindowSingletone<ReinforcementsDispatchWindow>
{
	[Space(20f)]
	[SerializeField]
	private GameObject CurrentCopsWindow;

	[SerializeField]
	private Image LocationImage;

	[SerializeField]
	private GameObject ReinforcementImage;

	[SerializeField]
	private TextMeshProUGUI WindowTitle;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private Transform CurrentCopsRoot;

	[SerializeField]
	private EmployeeCard CopCardTemplate;

	[SerializeField]
	private Transform SupportRoot;

	[SerializeField]
	private GameObject SwatCardTemplate;

	[SerializeField]
	private GameObject PaddyWagonCardTemplate;

	[SerializeField]
	private GameObject EmptySlotTemplate;

	private Crime crime;

	private Action sendCallback;

	private Action refuseCallback;

	private Action retreatCallback;

	private bool refused;

	private bool retreated;

	public void Show(Crime crime, Action sendCallback, Action refuseCallback, Action retreatCallback)
	{
		Show(crime.Reinforcement);
		this.crime = crime;
		this.sendCallback = sendCallback;
		this.refuseCallback = refuseCallback;
		this.retreatCallback = retreatCallback;
		refused = (retreated = false);
		StartCoroutine(Initialize());
	}

	public void Refuse()
	{
		refused = true;
		Close();
	}

	public void Retreat()
	{
		retreated = true;
		Close();
	}

	private IEnumerator Initialize()
	{
		string title = crime.Title + ": " + crime.Location.Name;
		if (title.Length > 30)
		{
			title = crime.Title;
		}
		WindowTitle.text = title;
		Message.text = TextDatabase.GetLocalizedText("CrimeReinforcementMessage");
		LocationImage.sprite = crime.Location.Image;
		ReinforcementImage.SetActive(value: false);
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < crime.NumReinforcements;
		}
		InitiaizeOnCallCards();
		yield return new WaitForSeconds(1.5f);
		ReinforcementImage.SetActive(value: true);
	}

	private void AddCopCard(Employee employee)
	{
		EmployeeCard component = AddCard(CopCardTemplate.gameObject, CurrentCopsRoot).GetComponent<EmployeeCard>();
		component.Initialize(employee);
	}

	private GameObject AddCard(GameObject template, Transform root)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(template);
		gameObject.transform.SetParent(root);
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
		return gameObject;
	}

	protected override void OnClose()
	{
		base.OnClose();
		if (crime != null)
		{
			ClearOnCallCards();
			if (base.Sent)
			{
				sendCallback();
			}
			if (refused)
			{
				refuseCallback();
			}
			if (retreated)
			{
				retreatCallback();
			}
		}
	}

	private void InitiaizeOnCallCards()
	{
		CurrentCopsWindow.SetActive(value: true);
		ClearOnCallCards();
		for (int i = 0; i < crime.Cops.Count; i++)
		{
			AddCopCard(crime.Cops[i]);
		}
		for (int j = 0; j < 10 - crime.Cops.Count; j++)
		{
			GameObject gameObject = AddCard(EmptySlotTemplate, CurrentCopsRoot);
			if (j >= crime.MaxCops - crime.Cops.Count)
			{
				gameObject.transform.GetChild(0).gameObject.SetActive(value: true);
			}
		}
		int num = 0;
		if (crime.HasSwat)
		{
			num++;
			AddCard(SwatCardTemplate, SupportRoot);
		}
		if (crime.HasPaddyWagon)
		{
			num++;
			AddCard(PaddyWagonCardTemplate, SupportRoot);
		}
		int num2 = 0;
		if (crime.CanSendSwat)
		{
			num2++;
		}
		if (crime.CanSendPaddyWagon)
		{
			num2++;
		}
		for (int k = 0; k < 2 - num; k++)
		{
			GameObject gameObject2 = AddCard(EmptySlotTemplate, SupportRoot);
			if (k >= num2 - num)
			{
				gameObject2.transform.GetChild(0).gameObject.SetActive(value: true);
			}
		}
	}

	private void ClearOnCallCards()
	{
		for (int i = 0; i < CurrentCopsRoot.childCount; i++)
		{
			UnityEngine.Object.Destroy(CurrentCopsRoot.GetChild(i).gameObject);
		}
		for (int j = 0; j < SupportRoot.childCount; j++)
		{
			UnityEngine.Object.Destroy(SupportRoot.GetChild(j).gameObject);
		}
	}
}
