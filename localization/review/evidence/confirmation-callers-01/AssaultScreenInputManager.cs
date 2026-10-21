using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AssaultScreenInputManager : MonoBehaviour
{
	[SerializeField]
	private ClimaxNoteList NoteList;

	[SerializeField]
	private SquadList NationalGuard;

	[SerializeField]
	private SquadList PrivateSWAT;

	[SerializeField]
	private AssaultPlanUI SlaughterHouse;

	[SerializeField]
	private AssaultPlanUI CityHall;

	[SerializeField]
	private Button ClearAllButton;

	[SerializeField]
	private Button CloseButton;

	[SerializeField]
	private Button AssaultButton;

	[SerializeField]
	private GameObject Background;

	[SerializeField]
	private AssaultSuccessScreen CityHallSuccess;

	[SerializeField]
	private AssaultSuccessScreen SlaughterHouseSuccess;

	private bool startedAssault;

	private SquadList activeSquad;

	private AssaultPlanUI activePlan;

	public void ClearAll()
	{
		if (!startedAssault)
		{
			if (GameManager.State.Climax.AssaultPlan == AssaultPlans.SlaughterHouse)
			{
				SlaughterHouse.ClearAllMarkers();
			}
			else
			{
				CityHall.ClearAllMarkers();
			}
		}
	}

	public void StartTheAssault()
	{
		if (startedAssault)
		{
			return;
		}
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("AssaultConfirmation"), delegate(bool result)
		{
			if (result)
			{
				startedAssault = true;
				ScreenFade.FadeOut(delegate
				{
					HideEverything();
					GameManager.State.Climax.CalculateResults();
					if (GameManager.State.Climax.Won)
					{
						if (GameManager.State.Climax.AssaultPlan == AssaultPlans.CityHouse)
						{
							CityHallSuccess.Show();
						}
						else
						{
							SlaughterHouseSuccess.Show();
						}
						ScreenFade.FadeIn();
					}
					else
					{
						StoryScenePlayer.PlayScene("SSNIPER", delegate
						{
							BaseWindowSingleton<AssaultFailedWindow>.Instance.Show(delegate
							{
								Retry();
								ScreenFade.FadeIn();
							});
						});
					}
				});
			}
		});
	}

	private void OnEnable()
	{
		if (GameManager.State.Climax.AssaultPlan == AssaultPlans.CityHouse)
		{
			SlaughterHouse.gameObject.SetActive(value: false);
			NationalGuard.gameObject.SetActive(value: false);
			CityHall.gameObject.SetActive(value: true);
			activePlan = CityHall;
			PrivateSWAT.gameObject.SetActive(value: true);
			activeSquad = PrivateSWAT;
		}
		else
		{
			SlaughterHouse.gameObject.SetActive(value: true);
			activePlan = SlaughterHouse;
			NationalGuard.gameObject.SetActive(value: true);
			activeSquad = NationalGuard;
			CityHall.gameObject.SetActive(value: false);
			PrivateSWAT.gameObject.SetActive(value: false);
		}
		bool flag = GameManager.State.Climax.IsFinalDay && GameManager.State.ShiftFinished;
		AssaultButton.gameObject.SetActive(flag);
		CloseButton.gameObject.SetActive(!flag);
		UpdateButtons();
	}

	private void Update()
	{
		if (startedAssault)
		{
			return;
		}
		if (!BaseWindowSingleton<AssaultScreen>.Instance.HasFocus || activePlan.IsDragging)
		{
			activeSquad.Deactivate();
			NoteList.Deactivate();
			return;
		}
		if (InputManager.GetButton("Calls"))
		{
			activeSquad.Activate();
			NoteList.Deactivate();
		}
		else if (InputManager.GetButton("Messages"))
		{
			activeSquad.Deactivate();
			NoteList.Activate();
		}
		else
		{
			activeSquad.Deactivate();
			NoteList.Deactivate();
		}
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		bool interactable = false;
		bool interactable2 = true;
		List<AssaultUnit> units = GameManager.State.Climax.Units;
		for (int i = 0; i < units.Count; i++)
		{
			if (units[i].CurrentSlot == AssaultSlots.None)
			{
				interactable2 = false;
			}
			else
			{
				interactable = true;
			}
		}
		ClearAllButton.interactable = interactable;
		AssaultButton.interactable = interactable2;
	}

	private void HideEverything()
	{
		Background.SetActive(value: false);
		CityHall.gameObject.SetActive(value: false);
		SlaughterHouse.gameObject.SetActive(value: false);
		NationalGuard.gameObject.SetActive(value: false);
		PrivateSWAT.gameObject.SetActive(value: false);
	}

	public void Retry()
	{
		startedAssault = false;
		Background.SetActive(value: true);
		if (GameManager.State.Climax.AssaultPlan == AssaultPlans.CityHouse)
		{
			CityHall.gameObject.SetActive(value: true);
			PrivateSWAT.gameObject.SetActive(value: true);
		}
		else
		{
			SlaughterHouse.gameObject.SetActive(value: true);
			NationalGuard.gameObject.SetActive(value: true);
		}
	}
}
