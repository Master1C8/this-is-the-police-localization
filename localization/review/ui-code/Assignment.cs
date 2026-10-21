using System.Collections.Generic;
using System.Xml.Serialization;
using SVGImporter;
using UnityEngine;

public class Assignment
{
	private float executionTimer;

	private CallData data;

	private SingleRoutePlanner routePlanner;

	public string Id { get; set; }

	public virtual PoliticalViewTypes PoliticalView => data.PoliticalView;

	public virtual string Title => TextDatabase.GetLocalizedText(Id + "_TITLE");

	public virtual string Description => TextDatabase.GetLocalizedText(Id + "_DESC");

	public virtual Sprite Image => null;

	public virtual SVGAsset VectorImage => null;

	public virtual float Time { get; set; }

	[XmlIgnore]
	public Location Location { get; protected set; }

	public virtual Color Color => Color.white;

	public virtual Color TextColor => Color.white;

	public virtual bool IsCritical => false;

	public virtual bool TimedOut => false;

	[XmlIgnore]
	public List<Resource> AllocatedResources { get; private set; }

	[XmlIgnore]
	public bool HasSwat { get; private set; }

	[XmlIgnore]
	public bool HasPaddyWagon { get; private set; }

	public bool CopsAreOfDifferentViews { get; private set; }

	[XmlIgnore]
	public Employee HighestRankingCop { get; private set; }

	public bool OfficersSent { get; private set; }

	public float TravelTimer { get; private set; }

	public float TravelDuration { get; private set; }

	public bool OfficersArrived { get; private set; }

	public bool SuccessfullyArrived { get; private set; }

	public bool IsCallFinished { get; private set; }

	protected bool IsReinforcement { get; set; }

	public virtual bool CanDieOnTheRoad => true;

	public Assignment()
	{
		AllocatedResources = new List<Resource>();
	}

	public float CalculateJobPoints()
	{
		float num = 0f;
		float num2 = 1f;
		foreach (Resource allocatedResource in AllocatedResources)
		{
			num += allocatedResource.GetAdditiveJP(this);
			num2 *= allocatedResource.GetMultiplicativeJP(this);
		}
		return num * num2;
	}

	public virtual void SendOfficers(List<Resource> resources)
	{
		InitializeNavigation();
		AllocatedResources.Clear();
		AllocatedResources.AddRange(resources);
		OfficersSent = true;
		IsCallFinished = false;
		SuccessfullyArrived = false;
		TravelTimer = 0f;
		executionTimer = 0f;
		foreach (Resource resource in resources)
		{
			resource.SendToCall(this);
		}
		HasSwat = resources.Contains(GameManager.State.Swat);
		HasPaddyWagon = resources.Contains(GameManager.State.PaddyWagon);
		OnOfficersSent();
		if (routePlanner != null)
		{
			routePlanner.Start();
		}
	}

	public virtual void RefuseToSendOfficers()
	{
	}

	public void OnOfficerDiedInAccident(Employee employee)
	{
		AllocatedResources.Remove(employee);
		if (AllocatedResources.Count > 2)
		{
			return;
		}
		bool flag = true;
		foreach (Resource allocatedResource in AllocatedResources)
		{
			if (allocatedResource is Employee)
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			OfficersArrived = true;
			OnOfficersArrived();
			if (IsReinforcement && routePlanner != null)
			{
				routePlanner.Finish();
			}
		}
	}

	public void Update(float deltaTime)
	{
		if (OfficersSent && !OfficersArrived)
		{
			TravelTimer += deltaTime;
			if (routePlanner != null)
			{
				routePlanner.OverrideFill(TravelTimer / TravelDuration);
			}
			if (TravelTimer >= TravelDuration)
			{
				TravelTimer = TravelDuration;
				executionTimer += deltaTime;
				if (routePlanner != null)
				{
					routePlanner.Blink();
				}
				if (executionTimer > GameParametersDatabase.Instance.CallExecutionDuration)
				{
					OfficersArrived = true;
					PrepareResources();
					foreach (Resource allocatedResource in AllocatedResources)
					{
						allocatedResource.OnArrivedAtCall();
					}
					OnOfficersArrived();
					if (IsReinforcement && routePlanner != null)
					{
						routePlanner.Finish();
					}
				}
			}
		}
		OnUpdate(deltaTime);
	}

	protected virtual void OnUpdate(float deltaTime)
	{
	}

	protected void Initialize(CallData data)
	{
		this.data = data;
		Id = data.Id;
		Location = new Location(LocationDatabase.Instance[data.LocationId]);
		Time = GameUtilities.DataTimeToGameTime(data.Time);
	}

	protected virtual void OnOfficersSent()
	{
	}

	protected virtual void OnOfficersArrived()
	{
	}

	protected void FinishCall(bool successfullyArrived, bool goBackInstantly)
	{
		IsCallFinished = true;
		SuccessfullyArrived = successfullyArrived;
		if (SuccessfullyArrived && HasSwat)
		{
			GameManager.State.Swat.UseCountToday++;
		}
		bool flag = false;
		foreach (Resource allocatedResource in AllocatedResources)
		{
			if (!(allocatedResource is Employee { IsDead: not false }))
			{
				if (goBackInstantly)
				{
					allocatedResource.GoBackInstantly();
				}
				else
				{
					allocatedResource.GoBack();
				}
				if (allocatedResource.IsGoingBack)
				{
					flag = true;
				}
			}
		}
		if (!successfullyArrived)
		{
			AllocatedResources.Clear();
		}
		if (routePlanner != null)
		{
			if (flag)
			{
				routePlanner.GoBack();
			}
			else
			{
				routePlanner.Finish();
			}
		}
		MapCardList.Instance.UpdateCards();
	}

	protected T GetResultByScore<T>(List<T> results, int[] scores, float score)
	{
		T val = results[results.Count - 1];
		for (int i = 0; i < scores.Length && i < results.Count; i++)
		{
			if (score >= (float)scores[i])
			{
				val = results[i];
				break;
			}
		}
		float num = Random.Range(0f, 100f);
		List<T> list = new List<T>(results);
		list.Remove(val);
		if (num > 100f - (float)list.Count)
		{
			for (int j = 0; j < list.Count; j++)
			{
				if (num > 100f - (float)j - 1f)
				{
					val = list[j];
					Debug.Log("fluke ;)");
					break;
				}
			}
		}
		return val;
	}

	protected List<Employee> GetSortedEmployeeList(bool onlyFromThisShift)
	{
		List<Employee> list = new List<Employee>();
		foreach (Resource allocatedResource in AllocatedResources)
		{
			if (allocatedResource is Employee { IsDead: false } employee && (!onlyFromThisShift || employee.IsWorkingToday))
			{
				list.Add(employee);
			}
		}
		list.Sort();
		return list;
	}

	protected List<Employee> KillAFewCops(int howManyNotToKill)
	{
		List<Employee> list = new List<Employee>();
		List<Employee> sortedEmployeeList = GetSortedEmployeeList(onlyFromThisShift: true);
		if (sortedEmployeeList.Count <= howManyNotToKill)
		{
			return list;
		}
		int num = Random.Range(1, sortedEmployeeList.Count - howManyNotToKill + 1);
		for (int i = 0; i < num; i++)
		{
			Employee employee = sortedEmployeeList[i];
			if (!employee.CannotBeFiredOrKilled && !Employee.IsMissionEmployee(employee.Id))
			{
				employee.Kill();
				list.Add(employee);
			}
		}
		return list;
	}

	private void PrepareResources()
	{
		HighestRankingCop = null;
		CopsAreOfDifferentViews = false;
		PoliticalViewTypes politicalViewTypes = PoliticalViewTypes.Neutral;
		for (int i = 0; i < AllocatedResources.Count; i++)
		{
			Resource resource = AllocatedResources[i];
			if (resource is Employee { IsDead: false } employee)
			{
				if (HighestRankingCop == null || employee.CompareTo(HighestRankingCop) > 0)
				{
					HighestRankingCop = employee;
				}
				if (politicalViewTypes == PoliticalViewTypes.Neutral)
				{
					politicalViewTypes = employee.PoliticalViews;
				}
				else if (employee.PoliticalViews != politicalViewTypes)
				{
					CopsAreOfDifferentViews = true;
				}
			}
		}
	}

	private void InitializeNavigation()
	{
		if (Location == null)
		{
			TravelDuration = GameParametersDatabase.Instance.CallTravelDuration2;
			return;
		}
		routePlanner = MapRoutePlanner.GetRoutePlanner(this);
		routePlanner.SetGoal(Location.Position);
		TravelDuration = routePlanner.TravelDuration;
	}
}
