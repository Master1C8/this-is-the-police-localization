using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EmployeeCardPoliceStation : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI ChangeShiftButtonText;

	[SerializeField]
	private Button DeclareDeadButton;

	[SerializeField]
	private Button FireButton;

	[SerializeField]
	private Button InfoButton;

	[SerializeField]
	private Button ChangeShiftButton;

	[SerializeField]
	private EmployeeCard EmployeeCard;

	public void ChangeShift()
	{
		EmployeeCard.Employee.IsMovingToOtherShift = !EmployeeCard.Employee.IsMovingToOtherShift;
		UpdateShiftButtons();
	}

	public void Fire()
	{
		BaseWindowSingleton<EmployeeFireWindow>.Instance.Show(EmployeeCard.Employee, delegate(bool fired)
		{
			if (fired)
			{
				DisableCard();
			}
		});
	}

	public void UpdateForTutorial(bool isTutorial)
	{
		InfoButton.interactable = !isTutorial;
		ChangeShiftButton.interactable = !isTutorial;
	}

	public void UpdateShiftButtons()
	{
		if ((EmployeeCard.Employee.Shift == Shifts.A && !EmployeeCard.Employee.IsMovingToOtherShift) || (EmployeeCard.Employee.Shift == Shifts.B && EmployeeCard.Employee.IsMovingToOtherShift))
		{
			ChangeShiftButtonText.text = TextDatabase.GetLocalizedText("ChangeShiftButton").Trim().ToUpper() + " " + Shifts.B;
		}
		else
		{
			ChangeShiftButtonText.text = TextDatabase.GetLocalizedText("ChangeShiftButton").Trim().ToUpper() + " " + Shifts.A;
		}
	}

	private void Reset()
	{
		EmployeeCard = GetComponent<EmployeeCard>();
	}

	private void Start()
	{
		if (EmployeeCard.Employee.IsDeclaredDead || EmployeeCard.Employee.IsFired)
		{
			GetComponent<Selectable>().interactable = false;
		}
		DeclareDeadButton.gameObject.SetActive(EmployeeCard.Employee.IsDead && !EmployeeCard.Employee.IsDeclaredDead);
		if (EmployeeCard.Employee.CannotBeFiredOrKilled || Employee.IsMissionEmployee(EmployeeCard.Employee.Id))
		{
			FireButton.interactable = false;
		}
		else
		{
			FireButton.interactable = true;
		}
	}

	private void DisableCard()
	{
		GetComponent<Button>().interactable = false;
		EmployeeCard.GrayOutCard();
		LayoutUtils.SelectNextObjectInSiblings(base.transform);
		UIGroupNavigation componentInParent = GetComponentInParent<UIGroupNavigation>();
		if (componentInParent != null)
		{
			componentInParent.ForceFixNavigation();
		}
	}
}
