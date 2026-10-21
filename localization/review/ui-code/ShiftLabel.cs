using TMPro;
using UnityEngine;

public class ShiftLabel : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private TextMeshProUGUI Date;

	private void Awake()
	{
		UpdateText();
	}

	public void UpdateText()
	{
		Text.text = GameManager.State.Shift.GetText();
		Date.text = GameUtilities.DateToStringShort(GameManager.State.Date);
	}
}
