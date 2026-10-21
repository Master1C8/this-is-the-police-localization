using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DrBoydGameScreen : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Level;

	[SerializeField]
	private TextMeshProUGUI Virus;

	[SerializeField]
	private TextMeshProUGUI Score;

	[SerializeField]
	private Color[] Colors;

	[SerializeField]
	private DrBoydDoctor Doctor;

	[SerializeField]
	private DrBoydTube Tube;

	[SerializeField]
	private GameObject LevelCleared;

	[SerializeField]
	private GameObject GameOver;

	[SerializeField]
	private AudioSource AudioSource;

	[SerializeField]
	private AudioClip MoveSound;

	[SerializeField]
	private RectTransform PlayArea;

	[SerializeField]
	private GameObject MouseHint;

	[SerializeField]
	private GameObject GamepadHint;

	private List<Pill> pills = new List<Pill>();

	private bool failed;

	private int lastViruses = -1;

	private int lastScore = -1;

	private float timeSinceLastMove;

	private float timeSinceLastMouseAction;

	private Canvas canvas;

	private Vector3[] playAreaCorners = new Vector3[4];

	public static DrBoydGameScreen Instance { get; private set; }

	public Color GetColor(DrBoydPieceTypes type)
	{
		return Colors[(int)type];
	}

	private IEnumerator Start()
	{
		Tube.InitializeLevel(4, 4);
		yield return new WaitForSeconds(1f);
		yield return StartCoroutine(GameCoroutine(1));
		Tube.ClearAllPieces();
		if (failed)
		{
			StartCoroutine(GameOverCoroutine());
			yield break;
		}
		LevelCleared.SetActive(value: true);
		yield return new WaitForSeconds(3f);
		LevelCleared.SetActive(failed);
		Tube.InitializeLevel(20, 10);
		yield return new WaitForSeconds(1f);
		yield return StartCoroutine(GameCoroutine(2));
		StartCoroutine(GameOverCoroutine());
	}

	private IEnumerator GameOverCoroutine()
	{
		Tube.ClearAllPieces();
		GameOver.SetActive(value: true);
		yield return new WaitForSeconds(1f);
		GameLevelManager.LoadLevel("DayStart", checkpoint: true);
	}

	private IEnumerator GameCoroutine(int level)
	{
		Level.text = $"{level:00}";
		while (Tube.NumViruses > 0 && !failed)
		{
			ThrowPill();
			yield return new WaitWhile(() => Doctor.IsThrowing && Tube.NumViruses > 0);
			if (level == 1)
			{
				yield return new WaitWhile(() => pills.Count > 0 && Tube.NumViruses > 0);
				continue;
			}
			for (float waitTime = 0f; waitTime < 0.5f; waitTime += Time.deltaTime)
			{
				if (failed)
				{
					break;
				}
				yield return 0;
			}
		}
	}

	private void ThrowPill()
	{
		if (failed)
		{
			return;
		}
		if (!Tube.HasPlaceForNewPill())
		{
			failed = true;
			return;
		}
		Doctor.Throw(delegate
		{
			if (!LevelCleared.activeSelf)
			{
				if (Tube.HasPlaceForNewPill())
				{
					Pill item = new Pill(Tube, Doctor.LeftPieceType, Doctor.RightPieceType);
					pills.Add(item);
				}
				else
				{
					failed = true;
				}
			}
		});
	}

	private void Awake()
	{
		Instance = this;
		LevelCleared.SetActive(failed);
		GameOver.SetActive(failed);
	}

	private void Update()
	{
		if (!DrBoyd.Instance.IsPaused)
		{
			pills.RemoveAll((Pill pill) => pill == null || pill.IsDestroyed || pill.IsStuck);
			if (pills.Count > 0)
			{
				DoInput(pills[0]);
			}
			Tube.UpdateTube(Time.deltaTime);
			if (Tube.NumViruses != lastViruses)
			{
				lastViruses = Tube.NumViruses;
				Virus.text = $"{Tube.NumViruses:00}";
			}
			if (lastScore != Tube.Score)
			{
				lastScore = Tube.Score;
				Score.text = $"{Tube.Score}";
			}
		}
	}

	private void DoInput(Pill pill)
	{
		if (failed)
		{
			return;
		}
		MouseHint.SetActive(InputManager.CurrentDevice == InputDevices.MouseAndKeyboard);
		GamepadHint.SetActive(InputManager.UsingGamepad);
		if (InputManager.CurrentDevice == InputDevices.MouseAndKeyboard)
		{
			DoMouseInput(pill);
		}
		timeSinceLastMove += Time.deltaTime;
		if (!(timeSinceLastMove < 0.1f))
		{
			float axisRaw = InputManager.GetAxisRaw("Vertical");
			float axisRaw2 = InputManager.GetAxisRaw("Horizontal");
			Vector2 axis2DDown = InputManager.GetAxis2DDown();
			bool flag = false;
			if (axis2DDown.x > 0.25f || axisRaw2 > 0.25f)
			{
				flag = pill.GoRight();
				timeSinceLastMove = 0f;
			}
			else if (axis2DDown.x < -0.25f || axisRaw2 < -0.25f)
			{
				flag = pill.GoLeft();
				timeSinceLastMove = 0f;
			}
			else if (axisRaw < -0.25f)
			{
				flag = pill.GoDown();
				timeSinceLastMove = 0f;
			}
			else if (axis2DDown.y > 0.25f || InputManager.GetButtonDown("Submit"))
			{
				flag = pill.Rotate();
				timeSinceLastMove = 0f;
			}
			if (flag)
			{
				MoveSound.Play(AudioSource);
			}
		}
	}

	private void DoMouseInput(Pill pill)
	{
		timeSinceLastMouseAction += Time.unscaledDeltaTime;
		bool flag = false;
		Vector3 worldPosition = GetWorldPosition(InputManager.MousePosition);
		int column = GetColumn(worldPosition);
		if (IsInPlayArea(worldPosition))
		{
			if (pill.Piece1.Col > column)
			{
				flag = pill.GoLeft();
			}
			if (pill.Piece1.Col < column)
			{
				flag = pill.GoRight();
			}
		}
		if (InputManager.GetMouseButtonDown(1) && timeSinceLastMouseAction > 0.1f)
		{
			flag = pill.Rotate();
			timeSinceLastMouseAction = 0f;
		}
		if (InputManager.GetMouseButton(0) && timeSinceLastMouseAction > 0.1f)
		{
			flag = pill.GoDown();
			timeSinceLastMouseAction = 0f;
		}
		if (flag)
		{
			MoveSound.Play(AudioSource);
		}
	}

	private Vector3 GetWorldPosition(Vector3 screenPosition)
	{
		if (canvas == null)
		{
			canvas = base.transform.GetComponentInParent<Canvas>();
		}
		Vector3 result = canvas.worldCamera.ScreenToWorldPoint(screenPosition);
		result.z = 0f;
		return result;
	}

	private bool IsInPlayArea(Vector3 position)
	{
		PlayArea.GetWorldCorners(playAreaCorners);
		float num = playAreaCorners[2].x - playAreaCorners[0].x;
		float num2 = playAreaCorners[2].y - playAreaCorners[0].y;
		if (position.x < playAreaCorners[0].x - num * 0.3f)
		{
			return false;
		}
		if (position.y < playAreaCorners[0].y - num2 * 0.3f)
		{
			return false;
		}
		if (position.x > playAreaCorners[2].x + num * 0.3f)
		{
			return false;
		}
		if (position.y > playAreaCorners[2].y + num2 * 0.3f)
		{
			return false;
		}
		return true;
	}

	private int GetColumn(Vector2 worldPosition)
	{
		PlayArea.GetWorldCorners(playAreaCorners);
		float num = Mathf.Clamp(worldPosition.x, playAreaCorners[0].x, playAreaCorners[2].x) - playAreaCorners[0].x;
		float num2 = playAreaCorners[2].x - playAreaCorners[0].x;
		float num3 = num2 / 8f;
		return Mathf.FloorToInt(num / num3);
	}

	private void OnDestroy()
	{
		Instance = null;
	}
}
