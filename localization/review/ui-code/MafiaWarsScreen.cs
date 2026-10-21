using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MafiaWarsScreen : MonoBehaviour
{
	[SerializeField]
	private GameObject SandsChipTemplate;

	[SerializeField]
	private Transform SandsEmittPoint;

	[SerializeField]
	private Transform SandsLeaderChipPosition;

	[SerializeField]
	private TextMeshProUGUI SandsPoints;

	[SerializeField]
	[Space(20f)]
	private GameObject VargasChipTemplate;

	[SerializeField]
	private Transform VargasEmittPoint;

	[SerializeField]
	private Transform VargaLeaderChipPosition;

	[SerializeField]
	private TextMeshProUGUI VargasPoints;

	[Space(20f)]
	[SerializeField]
	private GameObject LeaderChipTemplate;

	[SerializeField]
	private Button ContinueButton;

	[SerializeField]
	private Vector3 PositionRandness = new Vector3(1f, 1f, 0f);

	[SerializeField]
	private bool TestMode;

	[SerializeField]
	private DeputyGenericTutorialWindow TutorialWindow;

	public void GoToShift()
	{
		GameLevelManager.LoadLevel("ShiftEnd", checkpoint: false);
	}

	private void Awake()
	{
		ContinueButton.gameObject.SetActive(value: true);
		ContinueButton.interactable = false;
	}

	private IEnumerator Start()
	{
		if (TestMode)
		{
			GameManager.State.Mafia.Wars.OldMafiaPoints = 12;
			GameManager.State.Mafia.Wars.NewMafiaPoints = 5;
		}
		SandsPoints.text = GameManager.State.Mafia.Wars.OldMafiaPoints.ToString();
		VargasPoints.text = GameManager.State.Mafia.Wars.NewMafiaPoints.ToString();
		if (GameManager.State.Day == GameParametersDatabase.Instance.MafiaWarsStartDay)
		{
			yield return new WaitForSeconds(1f);
			yield return StartCoroutine(ShowTutorial());
		}
		yield return new WaitForSeconds(1f);
		StartCoroutine(ThrowOldMafiaChips());
		StartCoroutine(ThrowNewMafiaChips());
		yield return new WaitForSeconds(2f);
		if (GameManager.State.Mafia.Wars.IsLastDayOfWars)
		{
			string title;
			string message;
			string image;
			if (GameManager.State.Mafia.Wars.NewMafiaWon)
			{
				title = TextDatabase.GetLocalizedText("MafiaWarsVargasWonTitle");
				message = TextDatabase.GetLocalizedText("MafiaWarsVargasWonMessage");
				image = "Messages/MafiaWars/VargasWon";
			}
			else
			{
				title = TextDatabase.GetLocalizedText("MafiaWarsSandsWonTitle");
				message = TextDatabase.GetLocalizedText("MafiaWarsSandsWonMessage");
				image = "Messages/MafiaWars/SandsWon";
			}
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(title, null, message, image, null, saveTobacklog: false, delegate
			{
				GoToShift();
			});
		}
		else
		{
			ContinueButton.interactable = true;
		}
	}

	private IEnumerator ShowTutorial()
	{
		string message = string.Empty;
		message = ((!GameManager.State.Mafia.Wars.SupportingNewMafia) ? TextDatabase.GetLocalizedText("MafiaWarsSandsTutorial") : TextDatabase.GetLocalizedText("MafiaWarsVargasTutorial"));
		bool showingTutorials = true;
		TutorialWindow.Show(message, showDarkScreen: true, delegate
		{
			showingTutorials = false;
		});
		yield return new WaitWhile(() => showingTutorials);
	}

	private IEnumerator ThrowOldMafiaChips()
	{
		for (int i = 0; i < GameManager.State.Mafia.Wars.OldMafiaPoints; i++)
		{
			CreateChip(SandsChipTemplate, GetRandomPosition(SandsEmittPoint.position), 0.7f);
			yield return new WaitForSeconds(Random.Range(0.1f, 0.3f));
		}
		yield return new WaitForSeconds(0.5f);
		if (GameManager.State.Mafia.Wars.OldMafiaPoints > GameManager.State.Mafia.Wars.NewMafiaPoints)
		{
			CreateChip(LeaderChipTemplate, SandsLeaderChipPosition.position, 0f);
		}
	}

	private IEnumerator ThrowNewMafiaChips()
	{
		for (int i = 0; i < GameManager.State.Mafia.Wars.NewMafiaPoints; i++)
		{
			CreateChip(VargasChipTemplate, GetRandomPosition(VargasEmittPoint.position), 0.7f);
			yield return new WaitForSeconds(Random.Range(0.1f, 0.3f));
		}
		yield return new WaitForSeconds(0.5f);
		if (GameManager.State.Mafia.Wars.NewMafiaPoints > GameManager.State.Mafia.Wars.OldMafiaPoints)
		{
			CreateChip(LeaderChipTemplate, VargaLeaderChipPosition.position, 0f);
		}
	}

	private void CreateChip(GameObject template, Vector3 position, float speed = 0f)
	{
		GameObject gameObject = Object.Instantiate(template);
		gameObject.transform.SetParent(base.transform);
		gameObject.transform.position = position;
		Rigidbody component = gameObject.GetComponent<Rigidbody>();
		component.velocity = (Random.insideUnitSphere * PositionRandness.x - position) * speed;
		component.angularVelocity = Random.insideUnitSphere * 20f;
	}

	private Vector3 GetRandomPosition(Vector3 position)
	{
		Vector3 insideUnitSphere = Random.insideUnitSphere;
		position.x += insideUnitSphere.x * PositionRandness.x;
		position.y += insideUnitSphere.y * PositionRandness.y;
		position.z += insideUnitSphere.z * PositionRandness.z;
		return position;
	}
}
