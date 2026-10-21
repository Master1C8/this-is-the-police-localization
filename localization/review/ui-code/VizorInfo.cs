using TMPro;
using UnityEngine;

public class VizorInfo : MonoBehaviour
{
	[SerializeField]
	private VizorRating CityHal;

	[SerializeField]
	private VizorRating Mafia;

	[SerializeField]
	private VizorRating PoliceStation;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private GameObject MafiaRoot;

	public void Initialize()
	{
		base.gameObject.SetActive(value: true);
		MafiaRoot.SetActive(!GameManager.State.Mafia.IsEliminated);
		CityHal.Initialize();
		Mafia.Initialize();
		PoliceStation.Initialize();
		Message.text = TextDatabase.GetLocalizedText("VizorMessage" + Random.Range(1, 10));
	}
}
