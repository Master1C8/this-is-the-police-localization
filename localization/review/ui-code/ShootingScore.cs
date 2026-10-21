using TMPro;
using UnityEngine;

public class ShootingScore : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private GameObject ComboObject;

	[SerializeField]
	private TextMeshProUGUI ComboText;

	[SerializeField]
	private Color NegativeColor = Color.red;

	[SerializeField]
	private Color PositiveColor = Color.green;

	private static int ShowHash = Animator.StringToHash("Show");

	public void Show(int score, int combo, Vector2 position)
	{
		Text.text = ((score <= 0) ? string.Empty : "+") + score;
		Text.color = ((score <= 0) ? NegativeColor : PositiveColor);
		ComboObject.SetActive(combo > 0);
		ComboText.gameObject.SetActive(combo > 0);
		if (combo > 0)
		{
			ComboText.text = "+" + score;
			ComboText.color = PositiveColor;
		}
		Animator.SetTrigger(ShowHash);
		base.transform.position = position;
	}

	private void Reset()
	{
		Animator = GetComponent<Animator>();
	}
}
