using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EmployeeCard : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI SurnameText;

	[SerializeField]
	private TextMeshProUGUI ProfessionalismText;

	[SerializeField]
	[Space(20f)]
	private Image Background;

	[SerializeField]
	private Image Portrait;

	[SerializeField]
	private Image Badges;

	[SerializeField]
	private Image TopLeftIcon;

	[SerializeField]
	private GameObject DrunkIcon;

	[SerializeField]
	private GameObject SnitchIcon;

	[SerializeField]
	private Image EnergyLevel;

	[SerializeField]
	private GameObject NoEnergyGlow;

	[SerializeField]
	private GameObject DeadIcon;

	[SerializeField]
	private GameObject DeadSoul;

	[SerializeField]
	private Material GrayscaleMaterial;

	private PoliticalViewTypes? previousPoliticalViews;

	private int previousEnergy = -1;

	private int previousBadges = -1;

	private bool forcedshowDeadSoul;

	private float timeSinceUpdate = 1f;

	private int previousProfessionalism;

	private bool grayedOut;

	public Employee Employee { get; private set; }

	public void Initialize(Employee employee)
	{
		TurnNormal();
		Employee = employee;
		SurnameText.text = employee.Surname;
		ProfessionalismText.text = employee.Professionalism.ToString();
		previousProfessionalism = employee.Professionalism;
		previousPoliticalViews = null;
		SetBackground();
		SetEnergy(employee.Energy);
		SetBadges(employee.Badges);
		SnitchIcon.SetActive(employee.IsSnitch);
		DrunkIcon.gameObject.SetActive(employee.IsDrunk);
		SetDeathIcon();
		forcedshowDeadSoul = false;
		SetTopLeftIcon();
		Portrait.sprite = employee.Portrait;
		Portrait.sprite.texture.mipMapBias = -0.5f;
		Button component = GetComponent<Button>();
		if (component != null && employee.IsBeingQuestionedForInspection)
		{
			component.interactable = !employee.IsBeingQuestionedForInspection;
		}
	}

	[ContextMenu("Test Initialize")]
	public void TestInitialize()
	{
		Employee employee = new Employee();
		employee.Initialize("COP0001");
		Initialize(employee);
	}

	private void SetBackground()
	{
		PoliticalViewTypes knownPoliticalView = Employee.GetKnownPoliticalView(isCandidate: false);
		if (previousPoliticalViews == knownPoliticalView)
		{
			return;
		}
		if (Employee.Type == ResourceTypes.Officer)
		{
			switch (knownPoliticalView)
			{
			case PoliticalViewTypes.Neutral:
				Background.sprite = EmployeeDatabase.Instance.CopBackgroundUnknow;
				break;
			case PoliticalViewTypes.PoliticalView1:
				Background.sprite = EmployeeDatabase.Instance.CopBackgroundPolitical1;
				break;
			case PoliticalViewTypes.PoliticalView2:
				Background.sprite = EmployeeDatabase.Instance.CopBackgroundPolitical2;
				break;
			}
		}
		else
		{
			switch (knownPoliticalView)
			{
			case PoliticalViewTypes.Neutral:
				Background.sprite = EmployeeDatabase.Instance.DetectiveBackgroundUnknow;
				break;
			case PoliticalViewTypes.PoliticalView1:
				Background.sprite = EmployeeDatabase.Instance.DetectiveBackgroundPolitical1;
				break;
			case PoliticalViewTypes.PoliticalView2:
				Background.sprite = EmployeeDatabase.Instance.DetectiveBackgroundPolitical2;
				break;
			}
		}
		previousPoliticalViews = knownPoliticalView;
	}

	public void SetEnergy(int energy)
	{
		if (energy != previousEnergy)
		{
			EnergyLevel.sprite = EmployeeDatabase.Instance.EnergyLevels[energy];
			NoEnergyGlow.SetActive(energy == 0);
			previousEnergy = energy;
		}
	}

	public void SetBadges(int badges)
	{
		if (badges != previousBadges)
		{
			Badges.sprite = EmployeeDatabase.Instance.Badges[badges];
			Badges.gameObject.SetActive(badges > 0);
			if (badges == 0)
			{
				SnitchIcon.GetComponent<RectTransform>().anchoredPosition = new Vector2(93f, -69f);
			}
			else
			{
				SnitchIcon.GetComponent<RectTransform>().anchoredPosition = new Vector2(93f, -89f);
			}
			previousBadges = badges;
		}
	}

	private void SetTopLeftIcon()
	{
		bool active = false;
		if (Employee.IsFired)
		{
			TopLeftIcon.sprite = EmployeeDatabase.Instance.FiredIcon;
			active = true;
		}
		else if (Employee.IsMovingToOtherShift)
		{
			if (Employee.Shift == Shifts.A)
			{
				TopLeftIcon.sprite = EmployeeDatabase.Instance.ToShiftBIcon;
			}
			else
			{
				TopLeftIcon.sprite = EmployeeDatabase.Instance.ToShiftAIcon;
			}
			active = true;
		}
		else if (Employee.IsWorkingToday)
		{
			if (Employee.IsGoingToAcademy)
			{
				TopLeftIcon.sprite = EmployeeDatabase.Instance.AcademyIcon;
				active = true;
			}
			else if (Employee.IsGoingToBarbecue)
			{
				TopLeftIcon.sprite = EmployeeDatabase.Instance.BarbecueIcon;
				active = true;
			}
			else if (Employee.IsFromOtherShift)
			{
				if (Employee.Shift == Shifts.A)
				{
					TopLeftIcon.sprite = EmployeeDatabase.Instance.ShiftAIcon;
				}
				else
				{
					TopLeftIcon.sprite = EmployeeDatabase.Instance.ShiftBIcon;
				}
				active = true;
			}
		}
		else
		{
			if (Employee.IsGoingToAcademy)
			{
				TopLeftIcon.sprite = EmployeeDatabase.Instance.AcademyIcon;
			}
			else if (Employee.IsGoingToBarbecue)
			{
				TopLeftIcon.sprite = EmployeeDatabase.Instance.BarbecueIcon;
			}
			else
			{
				TopLeftIcon.sprite = EmployeeDatabase.Instance.HomeIcon;
			}
			active = true;
		}
		TopLeftIcon.gameObject.SetActive(active);
	}

	public void ForceShowDeadSoul()
	{
		forcedshowDeadSoul = true;
		SetDeathIcon();
	}

	public void ShowInfo()
	{
		BaseWindowSingleton<EmployeeInfoWindow>.Instance.Show(Employee);
	}

	public void DeclareDead()
	{
		Employee.DeclareDead();
		GetComponent<Selectable>().interactable = false;
	}

	private void Update()
	{
		if (Employee == null)
		{
			return;
		}
		timeSinceUpdate += Time.deltaTime;
		if (!(timeSinceUpdate < 0.2f))
		{
			timeSinceUpdate = 0f;
			SetBackground();
			SetDeathIcon();
			if (Employee.IsSnitch)
			{
				SnitchIcon.SetActive(value: true);
			}
			SetTopLeftIcon();
			if (previousProfessionalism != Employee.Professionalism)
			{
				ProfessionalismText.text = Employee.Professionalism.ToString();
				previousProfessionalism = Employee.Professionalism;
			}
		}
	}

	private void SetDeathIcon()
	{
		if (!Employee.IsDead)
		{
			DeadIcon.SetActive(value: false);
			DeadSoul.SetActive(value: false);
			return;
		}
		GrayOutCard();
		bool flag = !Employee.IsDeclaredDead && (forcedshowDeadSoul || Employee.DayDied < GameManager.State.Day);
		DeadSoul.SetActive(flag);
		DeadIcon.SetActive(!flag);
	}

	public void GrayOutCard()
	{
		if (!grayedOut)
		{
			grayedOut = true;
			Image[] componentsInChildren = GetComponentsInChildren<Image>();
			foreach (Image image in componentsInChildren)
			{
				image.material = GrayscaleMaterial;
			}
		}
	}

	public void TurnNormal()
	{
		if (grayedOut)
		{
			grayedOut = false;
			Image[] componentsInChildren = GetComponentsInChildren<Image>();
			foreach (Image image in componentsInChildren)
			{
				image.material = null;
			}
		}
	}
}
