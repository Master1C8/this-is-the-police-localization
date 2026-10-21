using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NextShiftToggle : MonoBehaviour
{
	[SerializeField]
	private ShiftWindow ShiftWindow;

	[SerializeField]
	private Transform NextShiftTitle;

	[SerializeField]
	private TextMeshProUGUI NextShiftTitleText;

	[SerializeField]
	private Image NextShiftTitleBackground;

	[SerializeField]
	private GameObject NextShiftHint;

	[SerializeField]
	private Transform NextShiftGrid;

	[SerializeField]
	private Transform CurrentShiftTitle;

	[SerializeField]
	private Image CurrentShiftBackground;

	[SerializeField]
	private GameObject CurrentShiftHint;

	[SerializeField]
	private Transform CurrentShiftGrid;

	[SerializeField]
	private EmployeeCard CardPrefab;

	[SerializeField]
	private GameObject EmptyCellTemplate;

	[SerializeField]
	private int NumCellsInARow = 8;

	[SerializeField]
	private Color SelectedTitleColor = Color.blue;

	[SerializeField]
	private Color UnselectedTitleColor = Color.blue;

	private bool showingCurrentShift;

	private bool firstUpdate = true;

	private List<Employee> cops = new List<Employee>();

	private Dictionary<Employee, EmployeeCard> cards = new Dictionary<Employee, EmployeeCard>();

	private List<GameObject> emptyCells = new List<GameObject>();

	public void ShowCurrentShift()
	{
		if (ShiftWindow.HasFocus && !(InputManager.ExclusiveFocusHolder != null) && !showingCurrentShift)
		{
			showingCurrentShift = true;
			UpdateUI();
		}
	}

	public void ShowNextShift()
	{
		if (ShiftWindow.HasFocus && !(InputManager.ExclusiveFocusHolder != null) && showingCurrentShift)
		{
			showingCurrentShift = false;
			UpdateUI();
		}
	}

	private void Start()
	{
		NextShiftTitleText.text = GameManager.State.Shift.NextShift().GetText();
		showingCurrentShift = true;
		UpdateUI();
	}

	private void UpdateUI()
	{
		if (showingCurrentShift)
		{
			NextShiftTitle.SetAsFirstSibling();
			CurrentShiftBackground.color = SelectedTitleColor;
			NextShiftTitleBackground.color = UnselectedTitleColor;
		}
		else
		{
			CurrentShiftTitle.SetAsFirstSibling();
			CurrentShiftBackground.color = UnselectedTitleColor;
			NextShiftTitleBackground.color = SelectedTitleColor;
		}
		NextShiftHint.SetActive(showingCurrentShift);
		CurrentShiftHint.SetActive(!showingCurrentShift);
		NextShiftGrid.gameObject.SetActive(!showingCurrentShift);
		CurrentShiftGrid.gameObject.SetActive(showingCurrentShift);
		if (!showingCurrentShift)
		{
			AddCards();
		}
	}

	private void AddCards()
	{
		bool flag = false;
		foreach (Employee employee in GameManager.State.Employees.Employees)
		{
			if ((employee.Shift != GameManager.State.Shift || employee.WorksExtra || employee.IsMovingToOtherShift) && !cops.Contains(employee) && !employee.IsAbsentTomorrow)
			{
				AddCard(employee);
				flag = true;
			}
		}
		if (flag || firstUpdate)
		{
			cops.Sort();
			for (int num = cops.Count - 1; num >= 0; num--)
			{
				Employee key = cops[num];
				cards[key].transform.SetSiblingIndex(cops.Count - num - 1);
			}
			UpdateEmptyCells();
		}
		firstUpdate = false;
	}

	private void AddCard(Employee cop)
	{
		EmployeeCard employeeCard = Object.Instantiate(CardPrefab);
		employeeCard.Initialize(cop);
		employeeCard.transform.SetParent(NextShiftGrid);
		employeeCard.transform.localScale = Vector3.one;
		cops.Add(cop);
		cards[cop] = employeeCard;
	}

	private void UpdateEmptyCells()
	{
		foreach (GameObject emptyCell in emptyCells)
		{
			emptyCell.SetActive(value: false);
			Object.Destroy(emptyCell);
		}
		emptyCells.Clear();
		int count = cops.Count;
		int num = 0;
		if (count % NumCellsInARow != 0)
		{
			num = NumCellsInARow - count % NumCellsInARow;
		}
		if (count + count <= NumCellsInARow * 2)
		{
			num = NumCellsInARow * 2 - count;
		}
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = Object.Instantiate(EmptyCellTemplate);
			gameObject.transform.SetParent(NextShiftGrid);
			gameObject.transform.localScale = Vector3.one;
			emptyCells.Add(gameObject);
		}
	}
}
