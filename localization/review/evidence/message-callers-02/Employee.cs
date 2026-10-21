using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

[Serializable]
public class Employee : Resource, IComparable<Employee>, IEquatable<Employee>
{
	private float alcoholismTendency;

	private float alcoholism;

	private int laziness;

	private int energy;

	[NonSerialized]
	private EmployeeData data;

	private float timeToCheckForAccident;

	public string Id { get; set; }

	public override ResourceTypes Type => data.Type;

	public string Name
	{
		get
		{
			if (GameManager.State.IsSandbox)
			{
				NameOverride nameOverride = GameManager.State.Sandbox.GetNameOverride(Id);
				if (nameOverride != null)
				{
					return nameOverride.Name;
				}
			}
			return TextDatabase.GetLocalizedText(Id + "_NAME");
		}
	}

	public string Surname
	{
		get
		{
			if (GameManager.State.IsSandbox)
			{
				NameOverride nameOverride = GameManager.State.Sandbox.GetNameOverride(Id);
				if (nameOverride != null)
				{
					return nameOverride.Surname;
				}
			}
			return TextDatabase.GetLocalizedText(Id + "_SURNAME");
		}
	}

	public string FullName
	{
		get
		{
			if (TextDatabase.Instance.IsEastAsianLanguage)
			{
				if (Race == RaceGroups.Asian)
				{
					return Surname + "." + Name;
				}
				return Name + "." + Surname;
			}
			return Name + " " + Surname;
		}
	}

	public RaceGroups Race => data.Race;

	public AgeGroups Age => data.Age;

	public GenderTypes Gender => data.Gender;

	[XmlIgnore]
	public Sprite Portrait => EmployeeDatabase.Instance.GetEmployeePortrait(Id);

	public int Professionalism { get; set; }

	public int SuccessfulAssignments { get; set; }

	public int FailedAssignments { get; set; }

	public int FailedAssignmentsInARow { get; set; }

	public PoliticalViewTypes PoliticalViews { get; set; }

	public bool PoliticalViewKnown { get; set; }

	public int Badges { get; set; }

	public bool PromotedRecently { get; set; }

	public float AlcoholismTendency
	{
		get
		{
			return alcoholismTendency;
		}
		set
		{
			alcoholismTendency = Mathf.Clamp(value, 0f, 100f);
		}
	}

	public int ZeroAlcoholicTendencyOverrideDays { get; set; }

	public float Alcoholism
	{
		get
		{
			return alcoholism;
		}
		set
		{
			alcoholism = Mathf.Clamp(value, 0f, 100f);
		}
	}

	[XmlIgnore]
	public bool IsDrunk { get; private set; }

	public bool GotDrunkOnSideQuest { get; private set; }

	public int Laziness
	{
		get
		{
			return laziness;
		}
		set
		{
			laziness = Mathf.Clamp(value, 0, 100);
		}
	}

	[XmlIgnore]
	public int FamilyProblemSeverity { get; private set; }

	public int Energy
	{
		get
		{
			return energy;
		}
		set
		{
			energy = Mathf.Clamp(value, 0, 5);
		}
	}

	public bool IsTired => energy <= GameParametersDatabase.Instance.EmployeeTiredEnergyLevel;

	public bool EverStartedTheDay { get; set; }

	public Shifts Shift { get; set; }

	public bool IsFromOtherShift => Shift != GameManager.State.Shift;

	public bool IsMovingToOtherShift { get; set; }

	public bool WorksExtra { get; set; }

	[XmlIgnore]
	public bool IsWorkingToday { get; set; }

	[XmlIgnore]
	public bool SentHome { get; private set; }

	[XmlIgnore]
	public bool IsAbsentWitoutProperReason { get; private set; }

	public int AcademyEndDay { get; set; }

	public bool IsGoingToAcademy => AcademyEndDay > 0 && GameManager.State.Day < AcademyEndDay;

	public int BarbecueDay { get; set; }

	public bool IsGoingToBarbecue => BarbecueDay >= GameManager.State.Day;

	public bool IsDead { get; set; }

	public int DayDied { get; set; }

	public int DayDeclaredDead { get; set; }

	public bool IsDeclaredDead => IsDead && DayDeclaredDead >= DayDied;

	public bool HadFuneral { get; set; }

	public int MoneyMade { get; set; }

	public int OutstandingSalary { get; set; }

	public bool IsFired { get; set; }

	[XmlIgnore]
	public bool IsGoingToResign { get; set; }

	public bool IsUnderInvestigation { get; set; }

	public bool IsSnitch { get; set; }

	public int SnitchHireDay { get; set; }

	public bool IsWorkingOnACase { get; set; }

	public int HireDay { get; set; }

	public bool IsBeingQuestionedForInspection { get; internal set; }

	public bool IsAbsentTomorrow
	{
		get
		{
			if (IsGoingToBarbecue || IsBeingQuestionedForInspection)
			{
				return true;
			}
			if (AcademyEndDay > 0 && AcademyEndDay > GameManager.State.Day + 1)
			{
				return true;
			}
			return false;
		}
	}

	public bool CannotBeFiredOrKilled { get; set; }

	public static bool IsMissionEmployee(string id)
	{
		return id == GameParametersDatabase.Instance.InYourFaceCopId || id == GameParametersDatabase.Instance.InYourFaceDetectiveId1 || id == GameParametersDatabase.Instance.InYourFaceDetectiveId2;
	}

	public void Initialize(string id)
	{
		Id = id;
		data = EmployeeDatabase.Instance[Id];
		Professionalism = data.Professionalism;
		Badges = Mathf.Min(data.Badges, 3);
		Alcoholism = data.Alcoholism;
		AlcoholismTendency = data.AlcoholismTendency;
		Energy = data.Energy;
		PoliticalViews = data.PoliticalViews;
		Laziness = data.Laziness;
	}

	public void OnDeserialization()
	{
		data = EmployeeDatabase.Instance[Id];
		if (PoliticalViews == PoliticalViewTypes.Neutral)
		{
			PoliticalViews = data.PoliticalViews;
		}
	}

	public void InitializeNewDay()
	{
		SentHome = false;
		IsAbsentWitoutProperReason = false;
		IsDrunk = false;
		GotDrunkOnSideQuest = false;
		FamilyProblemSeverity = 0;
		if (IsMovingToOtherShift)
		{
			Shift = Shift.NextShift();
			IsMovingToOtherShift = false;
		}
		if (GameManager.State.IsPayday)
		{
			EarnSalary();
		}
	}

	public PoliticalViewTypes GetKnownPoliticalView(bool isCandidate)
	{
		if (PoliticalViewKnown)
		{
			return PoliticalViews;
		}
		if (isCandidate)
		{
			if (GameManager.State.LabourUnion.PoliticalViewServiceBought)
			{
				return PoliticalViews;
			}
		}
		else if (GameManager.State.Employees.Snitch.HaveSnitch && GameManager.State.PoliticalStruggle)
		{
			return PoliticalViews;
		}
		return PoliticalViewTypes.Neutral;
	}

	public void GetDrunkOnSideQuest()
	{
		IsDrunk = true;
		GotDrunkOnSideQuest = true;
	}

	public void Kill()
	{
		IsDead = true;
		DayDied = GameManager.State.Day;
		if (Type == ResourceTypes.Officer)
		{
			GameManager.State.Employees.OfficersDied++;
		}
		else
		{
			GameManager.State.Employees.DetectivesDied++;
		}
		GameManager.State.CityHall.UpdateAssignments();
		if (GameManager.State.Day < GameParametersDatabase.Instance.DeadSoulIntroductionDay && !GameManager.State.IsSandbox)
		{
			DeclareDead();
		}
		MyAnalytics.CustomEvent("CopDied", new Dictionary<string, object>
		{
			{ "id", Id },
			{ "count", 1 }
		});
	}

	public void DeclareDead()
	{
		DayDeclaredDead = GameManager.State.Day;
	}

	public void Promote()
	{
		Badges++;
		Professionalism += GameParametersDatabase.Instance.PromotionProfessionalismBonus;
		PromotedRecently = true;
		Alcoholism = 0f;
		switch (Badges)
		{
		case 2:
			ZeroAlcoholicTendencyOverrideDays = GameParametersDatabase.Instance.Promotion2BadgesNoTendencyDays;
			break;
		case 3:
			AlcoholismTendency = 0f;
			break;
		}
	}

	public bool GetReadyForWork()
	{
		if (IsDead)
		{
			Energy = 5;
			return true;
		}
		ChangePoliticalView();
		GoBackInstantly();
		EverStartedTheDay = true;
		if (GameManager.State.Day <= 2)
		{
			return true;
		}
		if (PromotedRecently)
		{
			PromotedRecently = false;
			Alcoholism = 0f;
			Energy = 5;
		}
		if (IsGoingToAcademy || IsGoingToBarbecue || IsBeingQuestionedForInspection)
		{
			return false;
		}
		if (UnityEngine.Random.Range(0f, 100f) < (float)Laziness)
		{
			float num = UnityEngine.Random.Range(0f, 100f);
			if (num < (float)GameParametersDatabase.Instance.ExcuseSeverity1ChancePercent)
			{
				FamilyProblemSeverity = 1;
			}
			else if (num < (float)(GameParametersDatabase.Instance.ExcuseSeverity1ChancePercent + GameParametersDatabase.Instance.ExcuseSeverity2ChancePercent))
			{
				FamilyProblemSeverity = 2;
			}
			else
			{
				FamilyProblemSeverity = 3;
			}
		}
		if (Badges == 3)
		{
			return true;
		}
		if (GameManager.State.LabourUnion.ShouldGoToInterrogation(this))
		{
			return false;
		}
		float num2 = AlcoholismTendency;
		if (GameManager.State.Day > GameParametersDatabase.Instance.BarWithFreeDrinksStartDay)
		{
			num2 *= (float)GameParametersDatabase.Instance.BarWithFreeDrinksMultiplier;
		}
		if (ZeroAlcoholicTendencyOverrideDays > 0)
		{
			num2 = 0f;
			ZeroAlcoholicTendencyOverrideDays--;
		}
		if (Energy <= 3)
		{
			Alcoholism += num2;
		}
		if (UnityEngine.Random.Range(0f, 99.99f) < Alcoholism)
		{
			if (UnityEngine.Random.Range(0f, 100f) < 50f)
			{
				IsAbsentWitoutProperReason = true;
				FineForBeingAbsent();
				return false;
			}
			IsDrunk = true;
		}
		return true;
	}

	public void SendHome()
	{
		IsWorkingToday = false;
		SentHome = true;
		IsAbsentWitoutProperReason = false;
		if (FamilyProblemSeverity > 0)
		{
			switch (Badges)
			{
			case 0:
				Laziness += GameParametersDatabase.Instance.LazinessIncreaseBadge0;
				break;
			case 1:
				Laziness += GameParametersDatabase.Instance.LazinessIncreaseBadge1;
				break;
			case 2:
				Laziness += GameParametersDatabase.Instance.LazinessIncreaseBadge2;
				break;
			case 3:
				Laziness += GameParametersDatabase.Instance.LazinessIncreaseBadge3;
				break;
			default:
				Debug.LogError("Invalid badge count = " + Badges);
				break;
			}
		}
	}

	public void DenyGoingHome()
	{
		if (IsDrunk || Energy <= GameParametersDatabase.Instance.EmployeeTiredExcuseEnergyLevel)
		{
			GameManager.State.Employees.TeamLoyalty += GameParametersDatabase.Instance.NoDayOffTLPenalty;
			return;
		}
		switch (FamilyProblemSeverity)
		{
		case 1:
			GameManager.State.Employees.TeamLoyalty += GameParametersDatabase.Instance.ExcuseSeverity1TLPenalty;
			break;
		case 2:
			GameManager.State.Employees.TeamLoyalty += GameParametersDatabase.Instance.ExcuseSeverity2TLPenalty;
			break;
		case 3:
			GameManager.State.Employees.TeamLoyalty += GameParametersDatabase.Instance.ExcuseSeverity3TLPenalty;
			break;
		default:
			Debug.LogError("FamilyProblemSeverity = " + FamilyProblemSeverity);
			break;
		}
		switch (Badges)
		{
		case 0:
			Laziness += GameParametersDatabase.Instance.LazinessDecreaseBadge0;
			break;
		case 1:
			Laziness += GameParametersDatabase.Instance.LazinessDecreaseBadge1;
			break;
		case 2:
			Laziness += GameParametersDatabase.Instance.LazinessDecreaseBadge2;
			break;
		case 3:
			Laziness += GameParametersDatabase.Instance.LazinessDecreaseBadge3;
			break;
		default:
			Debug.LogError("Invalid badge count = " + Badges);
			break;
		}
	}

	public void Rest()
	{
		if (EverStartedTheDay)
		{
			Energy++;
			Alcoholism -= AlcoholismTendency;
		}
	}

	public void ConsumeEnergy()
	{
		if (Age == AgeGroups.Young)
		{
			Energy--;
		}
		else
		{
			Energy -= 2;
		}
	}

	public void EarnMoney()
	{
		if (IsFromOtherShift)
		{
			EarnOvertime();
		}
	}

	public override float GetAdditiveJP(Assignment call)
	{
		if (!IsWorkingToday || IsDead)
		{
			return 0f;
		}
		if (call.PoliticalView != PoliticalViewTypes.Neutral && call.PoliticalView != PoliticalViews)
		{
			return 0f;
		}
		float num = Professionalism;
		if (call.CopsAreOfDifferentViews && GameManager.State.PoliticalStruggle)
		{
			num *= (100f + GameParametersDatabase.Instance.DifferentPoliticalViewsPenaltyPercent) / 100f;
		}
		if (Type == ResourceTypes.Detective && call is StaticInvestigation staticInvestigation && staticInvestigation.LeadDetective == this)
		{
			num *= 1f + GameParametersDatabase.Instance.LeadDetectiveBonusPercent / 100f;
		}
		if (IsDrunk)
		{
			num *= 1f + GameParametersDatabase.Instance.DrunkJPPenaltyPercent / 100f;
		}
		if (IsTired)
		{
			num *= 1f + GameParametersDatabase.Instance.TiredJPPenaltyPercent / 100f;
		}
		if (GameManager.State.Employees.IsTeamLoyaltyLow)
		{
			num *= 1f + (float)GameParametersDatabase.Instance.TLLowJPPenaltyPercent / 100f;
		}
		return num;
	}

	public override float GetMultiplicativeJP(Assignment call)
	{
		if (!IsWorkingToday || IsDead)
		{
			return 1f;
		}
		if (call.HighestRankingCop == this)
		{
			return 1f + (float)Badges * (GameParametersDatabase.Instance.BadgeJPBonusPercent * 0.01f);
		}
		return 1f;
	}

	public override void SendToCall(Assignment call)
	{
		base.SendToCall(call);
		timeToCheckForAccident = UnityEngine.Random.Range(0.1f, 0.9f);
	}

	public override void Update(float deltaTime)
	{
		base.Update(deltaTime);
		if (!IsDead && base.Call != null && !base.IsGoingBack && timeToCheckForAccident > 0f && TravelTimer >= timeToCheckForAccident)
		{
			timeToCheckForAccident = 0f;
			CheckForAccident();
		}
	}

	private void EarnSalary()
	{
		int salaryMultiplier = GetSalaryMultiplier();
		switch (Badges)
		{
		case 0:
			MoneyMade += GameParametersDatabase.Instance.CopSalary0Badges * salaryMultiplier;
			break;
		case 1:
			MoneyMade += GameParametersDatabase.Instance.CopSalary1Badges * salaryMultiplier;
			break;
		case 2:
			MoneyMade += GameParametersDatabase.Instance.CopSalary2Badges * salaryMultiplier;
			break;
		case 3:
			MoneyMade += GameParametersDatabase.Instance.CopSalary3Badges * salaryMultiplier;
			break;
		}
		if (MoneyMade > 0)
		{
			OutstandingSalary = MoneyMade;
		}
		MoneyMade = 0;
	}

	private void EarnOvertime()
	{
		int salaryMultiplier = GetSalaryMultiplier();
		switch (Badges)
		{
		case 0:
			MoneyMade += GameParametersDatabase.Instance.CopOvertime0Badges * salaryMultiplier;
			break;
		case 1:
			MoneyMade += GameParametersDatabase.Instance.CopOvertime1Badges * salaryMultiplier;
			break;
		case 2:
			MoneyMade += GameParametersDatabase.Instance.CopOvertime2Badges * salaryMultiplier;
			break;
		case 3:
			MoneyMade += GameParametersDatabase.Instance.CopOvertime3Badges * salaryMultiplier;
			break;
		}
	}

	private int GetSalaryMultiplier()
	{
		int result = 1;
		if (IsDead && !IsDeclaredDead)
		{
			result = 1 << (GameManager.State.Day - DayDied) / 7;
		}
		return result;
	}

	private void FineForBeingAbsent()
	{
		if (IsFromOtherShift)
		{
			MoneyMade += GameParametersDatabase.Instance.CopAbsentOvertimePenalty;
		}
		else
		{
			MoneyMade += GameParametersDatabase.Instance.CopAbsentSalaryPenalty;
		}
	}

	private void ChangePoliticalView()
	{
		if (UnityEngine.Random.Range(0f, 100f) < (float)GameParametersDatabase.Instance.PoliticalViewChangeChance)
		{
			PoliticalViews = PoliticalViews.GetOpposingView();
		}
	}

	private void CheckForAccident()
	{
		float num = 0f;
		if (Energy == 0)
		{
			num += GameParametersDatabase.Instance.CarAccidentChanceWhenNoEnergy;
		}
		if (IsDrunk)
		{
			num += GameParametersDatabase.Instance.CarAccidentChanceWhenDrunk;
		}
		if (GameManager.State.BadGasoline)
		{
			num += GameParametersDatabase.Instance.CarAccidentChanceBadGasoline;
		}
		if (!base.Call.CanDieOnTheRoad)
		{
			num = 0f;
		}
		if (CannotBeFiredOrKilled || IsMissionEmployee(Id))
		{
			num = 0f;
		}
		if (UnityEngine.Random.Range(float.Epsilon, 100f) < num)
		{
			Kill();
			base.Call.OnOfficerDiedInAccident(this);
			BaseWindowSingleton<EmployeeDiedWindow>.Instance.ShowAccident(this);
		}
	}

	public bool Equals(Employee other)
	{
		return other.Id == Id;
	}

	public int CompareTo(Employee other)
	{
		if (other == null)
		{
			return 1;
		}
		if (Type != other.Type)
		{
			if (Type == ResourceTypes.Officer)
			{
				return 1;
			}
			return -1;
		}
		if (Professionalism != other.Professionalism)
		{
			return Professionalism.CompareTo(other.Professionalism);
		}
		if (Badges != other.Badges)
		{
			return Badges.CompareTo(other.Badges);
		}
		return 0;
	}
}
