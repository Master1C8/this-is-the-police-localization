using System;
using UnityEngine;

public static class CityHallRequestTypesExtenstions
{
	public static void ExecuteRequest(this CityHallRequestTypes request)
	{
		switch (request)
		{
		case CityHallRequestTypes.NewOfficer:
			GameManager.State.Employees.CopSlots++;
			break;
		case CityHallRequestTypes.NewDetective:
			GameManager.State.Employees.DetectivesSlots++;
			break;
		case CityHallRequestTypes.SwatUpgrade:
			throw new ApplicationException("Should upgrade SWAT buy explicitly using the methods on Swat object.");
		case CityHallRequestTypes.SalaryIncrease:
			GameManager.State.Jack.Salary += Mathf.RoundToInt(0.1f * (float)GameManager.State.Jack.Salary);
			if (GameManager.State.Jack.MaxSalary < GameManager.State.Jack.Salary)
			{
				GameManager.State.Jack.MaxSalary = GameManager.State.Jack.Salary;
			}
			break;
		default:
			throw new ApplicationException("Invalid City Hall request: " + request);
		}
	}

	public static string GetTitle(this CityHallRequestTypes request)
	{
		return request switch
		{
			CityHallRequestTypes.NewOfficer => TextDatabase.GetLocalizedText("CityHallRequestVacancyOfficerTitle"), 
			CityHallRequestTypes.NewDetective => TextDatabase.GetLocalizedText("CityHallRequestVacancyDetectiveTitle"), 
			CityHallRequestTypes.SwatUpgrade => TextDatabase.GetLocalizedText("CityHallRequestSwatTitle"), 
			CityHallRequestTypes.SalaryIncrease => TextDatabase.GetLocalizedText("CityHallRequestSalaryTitle"), 
			_ => throw new ApplicationException("Invalid City Hall request: " + request), 
		};
	}

	public static string GetDescription(this CityHallRequestTypes request)
	{
		return request switch
		{
			CityHallRequestTypes.NewOfficer => TextDatabase.GetLocalizedText("CityHallRequestVacancyOfficerDescription"), 
			CityHallRequestTypes.NewDetective => TextDatabase.GetLocalizedText("CityHallRequestVacancyDetectiveDescription"), 
			CityHallRequestTypes.SwatUpgrade => TextDatabase.GetLocalizedText("CityHallRequestSwatDescription"), 
			CityHallRequestTypes.SalaryIncrease => TextDatabase.GetLocalizedText("CityHallRequestSalaryDescription"), 
			_ => throw new ApplicationException("Invalid City Hall request: " + request), 
		};
	}

	public static string GetApproveMessage(this CityHallRequestTypes request)
	{
		return request switch
		{
			CityHallRequestTypes.NewOfficer => TextDatabase.GetLocalizedText("CityHallRequestVacancyOfficerApproved"), 
			CityHallRequestTypes.NewDetective => TextDatabase.GetLocalizedText("CityHallRequestVacancyDetectiveApproved"), 
			CityHallRequestTypes.SwatUpgrade => TextDatabase.GetLocalizedText("CityHallRequestSwatApproved"), 
			CityHallRequestTypes.SalaryIncrease => TextDatabase.GetLocalizedText("CityHallRequestSalaryApproved"), 
			_ => throw new ApplicationException("Invalid City Hall request: " + request), 
		};
	}
}
