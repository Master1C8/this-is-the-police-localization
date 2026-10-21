using TMPro;
using UnityEngine;

public class ReasonToFireItem : MonoBehaviour
{
	[SerializeField]
	private GameObject Tick;

	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private ReasonsToFire Reason;

	public bool IsTicked { get; private set; }

	public void Initialize(Employee employee)
	{
		IsTicked = Reason.IsTrueFor(employee);
		Tick.SetActive(IsTicked);
		Text.text = Reason.GetText(employee);
		Text.fontStyle = (IsTicked ? FontStyles.Bold : FontStyles.Normal);
	}
}
