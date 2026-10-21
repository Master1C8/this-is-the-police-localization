using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SandboxRankingItem : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Number;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Days;

	[SerializeField]
	private TextMeshProUGUI Money;

	[SerializeField]
	private TextMeshProUGUI Assignments;

	[SerializeField]
	private TextMeshProUGUI IllegalActivities;

	[SerializeField]
	private Image Background;

	[SerializeField]
	private TMP_FontAsset PlayerFont;

	[SerializeField]
	private Color PlayerColor;

	public void Initialize(int rank, string name, int days, int money, int assignments, int illegalActivities, bool isPlayer)
	{
		Number.text = rank.ToString();
		Name.text = name;
		Days.text = days.ToString();
		Money.text = TextFormatter.Money(money);
		Assignments.text = assignments.ToString();
		IllegalActivities.text = illegalActivities.ToString();
		if (isPlayer)
		{
			SetPlayerVisuals();
		}
	}

	private void SetPlayerVisuals()
	{
		Number.font = PlayerFont;
		Number.color = Color.white;
		Name.font = PlayerFont;
		Name.color = Color.white;
		Days.font = PlayerFont;
		Days.color = Color.white;
		Money.font = PlayerFont;
		Money.color = Color.white;
		Assignments.font = PlayerFont;
		Assignments.color = Color.white;
		IllegalActivities.font = PlayerFont;
		IllegalActivities.color = Color.white;
		Background.color = PlayerColor;
	}

	private void Reset()
	{
		Background = GetComponent<Image>();
	}
}
