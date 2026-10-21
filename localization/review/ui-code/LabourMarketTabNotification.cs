using TMPro;
using UnityEngine;

public class LabourMarketTabNotification : MonoBehaviour
{
	[SerializeField]
	private GameObject Notification;

	[SerializeField]
	private TextMeshProUGUI NotificationNumber;

	private int previousNumHires;

	private void OnEnable()
	{
		UpdateNotification();
	}

	private void Update()
	{
		UpdateNotification();
	}

	private void UpdateNotification()
	{
		int numPossibleHires = GameManager.State.Employees.Candidates.NumPossibleHires;
		bool flag = numPossibleHires > 0;
		Notification.SetActive(flag);
		if (flag && numPossibleHires != previousNumHires)
		{
			previousNumHires = numPossibleHires;
			NotificationNumber.text = numPossibleHires.ToString();
		}
	}
}
