using TMPro;
using UnityEngine;

public class CrimeReportItem : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI TextMesh;

	[SerializeField]
	private Color BadTextColor = Color.red;

	[SerializeField]
	private Color GoodTextColor = Color.green;

	private bool isGood;

	public void Initialize(string text, bool isGood)
	{
		TextMesh.text = text;
		this.isGood = isGood;
		TextMesh.color = ((!isGood) ? BadTextColor : GoodTextColor);
	}

	public void Show()
	{
		GetComponent<Animator>().SetBool("Show", value: true);
		if (!isGood)
		{
			InputManager.Vibrate(0f, 1f, 0.5f);
		}
	}
}
