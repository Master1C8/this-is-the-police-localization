using TMPro;
using UnityEngine;

public class ProfessionalismAnimation : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshProUGUI ProfessionalismText;

	[SerializeField]
	private TextMeshProUGUI ProfessionalismChangeText;

	[SerializeField]
	private Color PositiveColor = Color.yellow;

	[SerializeField]
	private Color NegativeColor = Color.red;

	private int originalProfessionalism;

	private int professionalismChange;

	public void InitializeAnimation(int originalProfessionalism, int professionalismChange)
	{
		this.originalProfessionalism = originalProfessionalism;
		this.professionalismChange = professionalismChange;
		ProfessionalismText.text = originalProfessionalism.ToString();
		SetProfessionalismTexts();
	}

	public void PlayAnimation()
	{
		if (professionalismChange != 0)
		{
			ProfessionalismChangeText.gameObject.SetActive(value: true);
			Animator.enabled = true;
			Animator.SetBool("Play", value: true);
		}
	}

	public void OnChangeProfessionalism()
	{
		ProfessionalismText.text = (originalProfessionalism + professionalismChange).ToString();
	}

	private void SetProfessionalismTexts()
	{
		string text = string.Empty;
		if (professionalismChange > 0)
		{
			text += "+";
			ProfessionalismChangeText.color = PositiveColor;
		}
		else
		{
			ProfessionalismChangeText.color = NegativeColor;
		}
		text += professionalismChange;
		ProfessionalismChangeText.text = text;
		ProfessionalismText.text = originalProfessionalism.ToString();
	}

	private void Reset()
	{
		Animator = GetComponent<Animator>();
	}

	private void Awake()
	{
		Animator.enabled = false;
		ProfessionalismChangeText.gameObject.SetActive(value: false);
	}
}
