using System;
using SVGImporter;
using TMPro;
using UnityEngine;

public class EmployeeDiedWindow : BaseWindowSingleton<EmployeeDiedWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private SVGImage Image;

	[SerializeField]
	private EmployeeCard Card;

	[SerializeField]
	private AudioSource EffectAudioSource;

	private Action closeCallBack;

	public void Show(string title, string message, string imagePath, Employee employee, string audio = null, Action callback = null)
	{
		closeCallBack = callback;
		Open();
		Card.Initialize(employee);
		Title.text = title;
		Message.text = message;
		Image.vectorGraphics = Resources.Load<SVGAsset>(imagePath);
		if (!string.IsNullOrEmpty(audio))
		{
			Resources.Load<AudioClip>(audio).Play(EffectAudioSource);
		}
	}

	public void ShowFuneral(Employee employee)
	{
		string localizedText = TextDatabase.GetLocalizedText("FuneralMessageTitle");
		string empty = string.Empty;
		empty = ((employee.Gender != GenderTypes.Male) ? TextDatabase.GetLocalizedText("FuneralMessageWoman") : TextDatabase.GetLocalizedText("FuneralMessageMan"));
		string imagePath = "Messages/Funeral";
		if (GameManager.State.IsSnowing)
		{
			imagePath = "Messages/FuneralSnow";
		}
		Show(localizedText, empty, imagePath, employee, "Sounds/Funeral");
	}

	public void ShowAccident(Employee employee)
	{
		if (base.IsOpen)
		{
			Action previousCall = closeCallBack;
			closeCallBack = delegate
			{
				closeCallBack = previousCall;
				InitializeAccident(employee);
			};
		}
		else
		{
			InitializeAccident(employee);
		}
	}

	private void InitializeAccident(Employee employee)
	{
		Open();
		Card.Initialize(employee);
		Title.text = TextDatabase.GetLocalizedText("AccidentTitle");
		string text = "Messages/Accidents/Crash";
		text = ((employee.Race != RaceGroups.African) ? (text + "White") : (text + "Black"));
		text = ((employee.Type != ResourceTypes.Officer) ? (text + "Detective") : (text + "Cop"));
		text = ((!GameManager.State.IsDay) ? (text + "Night") : (text + "Day"));
		if (GameManager.State.IsSnowing)
		{
			text += "Snow";
		}
		Image.vectorGraphics = Resources.Load<SVGAsset>(text);
		string empty = string.Empty;
		empty = (employee.IsDrunk ? ((employee.Gender != GenderTypes.Male) ? TextDatabase.GetLocalizedText("AccidentMessageDrunkFemale") : TextDatabase.GetLocalizedText("AccidentMessageDrunkMale")) : ((employee.Energy == 0) ? ((employee.Gender != GenderTypes.Male) ? TextDatabase.GetLocalizedText("AccidentMessageTiredFemale") : TextDatabase.GetLocalizedText("AccidentMessageTiredMale")) : ((employee.Gender != GenderTypes.Male) ? TextDatabase.GetLocalizedText("AccidentMessageGenericFemale") : TextDatabase.GetLocalizedText("AccidentMessageGenericMale"))));
		Message.text = string.Format(empty, "<b>" + employee.FullName + "</b>");
		Resources.Load<AudioClip>("Sounds/Car Crash").Play(EffectAudioSource);
		InputManager.Vibrate(1f, 0f, 1f);
	}

	protected override void OnClose()
	{
		base.OnClose();
		Action action = closeCallBack;
		if (action != null)
		{
			closeCallBack = null;
			action();
		}
	}
}
