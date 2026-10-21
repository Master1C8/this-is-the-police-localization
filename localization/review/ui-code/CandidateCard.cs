using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CandidateCard : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Type;

	[SerializeField]
	private Image Portrait;

	[SerializeField]
	private Image PortraitBackground;

	[SerializeField]
	private TextMeshProUGUI Professionalism;

	[SerializeField]
	private TextMeshProUGUI PoliticalViews;

	[SerializeField]
	private Material GrayscaleMaterial;

	private Action hireCallback;

	public Employee Employee { get; private set; }

	public void Initialize(Employee employee, Action hireCallback)
	{
		Employee = employee;
		this.hireCallback = hireCallback;
		if (employee.Type == ResourceTypes.Detective)
		{
			Name.color = EmployeeDatabase.Instance.DetectiveNameColor;
		}
		Name.text = employee.FullName;
		Type.text = employee.Type.GetText();
		Portrait.sprite = employee.Portrait;
		Professionalism.text = employee.Professionalism.ToString();
		UpdatePoliticalView();
	}

	public void UpdatePoliticalView()
	{
		PortraitBackground.color = Employee.GetKnownPoliticalView(isCandidate: true).GetColor();
		PoliticalViews.text = Employee.GetKnownPoliticalView(isCandidate: true).GetText();
	}

	public void HireForShiftA()
	{
		Hire(Shifts.A);
	}

	public void HireForShiftB()
	{
		Hire(Shifts.B);
	}

	private void Hire(Shifts shift)
	{
		GameManager.State.Employees.Candidates.Hire(Employee, shift);
		GetComponent<Button>().interactable = false;
		Image[] componentsInChildren = GetComponentsInChildren<Image>();
		foreach (Image image in componentsInChildren)
		{
			image.material = GrayscaleMaterial;
		}
		LayoutUtils.SelectNextObjectInSiblings(base.transform);
		GetComponentInParent<UIGroupNavigation>().ForceFixNavigation();
		if (hireCallback != null)
		{
			hireCallback();
		}
	}
}
