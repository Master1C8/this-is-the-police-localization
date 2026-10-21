using System.Collections;
using UnityEngine;

public class EmployeeTutorialWindow : GenericTutorialWindow
{
	private const int lastTutorial = 4;

	[SerializeField]
	private EmployeeCard Card;

	[SerializeField]
	private Animator ProfessionalismOverlay;

	[SerializeField]
	private Animator EnergyOverlay;

	private int currentTutorial = 1;

	public override void Open()
	{
		base.Open();
		currentTutorial = 1;
		StartCoroutine(UpdateTutorial());
	}

	public void OnProceed()
	{
		if (currentTutorial == 4)
		{
			Close();
			return;
		}
		currentTutorial++;
		StartCoroutine(UpdateTutorial());
	}

	private IEnumerator UpdateTutorial()
	{
		if (currentTutorial > 1)
		{
			FadeText(fadeIn: false);
			yield return new WaitForSeconds(0.4f);
		}
		Title.text = TextDatabase.GetLocalizedText($"EmployeeCardTutorial{currentTutorial}Title");
		Text.text = TextDatabase.GetLocalizedText($"EmployeeCardTutorial{currentTutorial}");
		if (currentTutorial < 4)
		{
			ButtonText.text = TextDatabase.GetLocalizedText("Proceed");
		}
		else
		{
			ButtonText.text = TextDatabase.GetLocalizedText("Close");
		}
		switch (currentTutorial)
		{
		case 2:
			ProfessionalismOverlay.SetBool("IsVisible", value: true);
			EnergyOverlay.SetBool("IsVisible", value: false);
			break;
		case 3:
			ProfessionalismOverlay.SetBool("IsVisible", value: false);
			EnergyOverlay.SetBool("IsVisible", value: true);
			break;
		default:
			ProfessionalismOverlay.SetBool("IsVisible", value: false);
			EnergyOverlay.SetBool("IsVisible", value: false);
			break;
		}
		FadeText(fadeIn: true);
	}

	private void FadeText(bool fadeIn)
	{
		Title.GetComponent<Animator>().SetBool("IsVisible", fadeIn);
		Text.GetComponent<Animator>().SetBool("IsVisible", fadeIn);
		ButtonText.GetComponent<Animator>().SetBool("IsVisible", fadeIn);
	}
}
