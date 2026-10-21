using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PoliceStationHireTutorial : MonoBehaviour
{
	[SerializeField]
	private BaseWindow PoliceStationWindow;

	[SerializeField]
	private BaseWindow FireWindow;

	[SerializeField]
	private TutorialOverlay LabourMarketButtonOverlay;

	[SerializeField]
	private TutorialOverlay LabourMarketTabOverlay;

	[SerializeField]
	private TutorialOverlay PersonnelTabOverlay;

	[SerializeField]
	private TutorialOverlay PersonnelButtonOverlay;

	[SerializeField]
	private GenericTutorialWindow TutorialWindow;

	[SerializeField]
	private LabourMarketTab LabourMarketTab;

	private bool canGoNext;

	private bool shown;

	public void ShowNext()
	{
		canGoNext = true;
	}

	private void Awake()
	{
		PoliceStationWindow.OnOpenEvent += WindowOpened;
		LabourMarketTab.OnHired += OnHired;
		FireWindow.OnOpenEvent += OnFireWindowOpened;
	}

	private void WindowOpened()
	{
		if (GameSettings.Current.Tutorial.IsEnabled && GameManager.State.Day == GameParametersDatabase.Instance.PoliceStationIntroductionDay && !shown && !GameManager.State.IsSandbox)
		{
			shown = true;
			StartCoroutine(TutorialCoroutine());
		}
	}

	private void OnHired()
	{
		canGoNext = true;
	}

	private void OnFireWindowOpened()
	{
		canGoNext = true;
	}

	private IEnumerator TutorialCoroutine()
	{
		LabourMarketButtonOverlay.Show();
		while (!canGoNext)
		{
			yield return 0;
		}
		canGoNext = false;
		ShowTutorialMessage(2);
		while (!canGoNext)
		{
			yield return 0;
		}
		canGoNext = false;
		LabourMarketTabOverlay.Show();
		yield return StartCoroutine(ClickOnSelectedItem());
		while (!canGoNext)
		{
			yield return 0;
		}
		canGoNext = false;
		LabourMarketTabOverlay.Hide();
		PersonnelButtonOverlay.Show();
		while (!canGoNext)
		{
			yield return 0;
		}
		canGoNext = false;
		ShowTutorialMessage(3);
		while (!canGoNext)
		{
			yield return 0;
		}
		canGoNext = false;
		EmployeeCardPoliceStation[] cards = GetComponentsInChildren<EmployeeCardPoliceStation>();
		EmployeeCardPoliceStation[] array = cards;
		foreach (EmployeeCardPoliceStation item in array)
		{
			item.UpdateForTutorial(isTutorial: true);
		}
		PersonnelTabOverlay.Show();
		yield return StartCoroutine(ClickOnSelectedItem());
		while (!canGoNext)
		{
			yield return 0;
		}
		canGoNext = false;
		ShowTutorialMessage(4);
		PersonnelTabOverlay.Hide();
		EmployeeCardPoliceStation[] array2 = cards;
		foreach (EmployeeCardPoliceStation item2 in array2)
		{
			item2.UpdateForTutorial(isTutorial: false);
		}
	}

	private IEnumerator ClickOnSelectedItem()
	{
		float time = 0f;
		while (EventSystem.current.currentSelectedGameObject == null && time < 1f)
		{
			yield return 0;
			time += Time.deltaTime;
		}
		GameObject selected = EventSystem.current.currentSelectedGameObject;
		if (!(selected == null))
		{
			Button button = selected.GetComponent<Button>();
			if (button != null)
			{
				button.OnPointerClick(new PointerEventData(EventSystem.current));
			}
		}
	}

	private void ShowTutorialMessage(int index)
	{
		string localizedText = TextDatabase.GetLocalizedText($"HiringTutorial{index}Title");
		string localizedText2 = TextDatabase.GetLocalizedText($"HiringTutorial{index}");
		string localizedText3 = TextDatabase.GetLocalizedText("Proceed");
		TutorialWindow.Show(localizedText, localizedText2, localizedText3, delegate
		{
			canGoNext = true;
		});
	}
}
