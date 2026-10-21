using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShootingRange : MonoBehaviour
{
	[SerializeField]
	private ShootingTarget[] Targets;

	[SerializeField]
	private ShootingScore ScoreObject;

	[SerializeField]
	private TextMeshProUGUI ScoreText;

	[SerializeField]
	private ShootingBulletsUI Bullets;

	[SerializeField]
	private ShootingTimer Timer;

	[SerializeField]
	private AudioSource ReloadSound;

	[SerializeField]
	private ShootingResultWindow ResultWindow;

	[SerializeField]
	private ConfirmationWindow ConfirmationWindow;

	private int combo;

	private List<ShootingActions> actions = new List<ShootingActions>();

	private List<ShootingTarget> readyTargets = new List<ShootingTarget>();

	private int scoreSum;

	public bool GameOver => Bullets.Count == 0 || Timer.TimedOut;

	public void OnTargetHit(ShootingTarget target)
	{
		if (GameOver)
		{
			return;
		}
		if (target.IsShooter)
		{
			combo++;
			if (combo == 5)
			{
				actions.RemoveRange(actions.Count - 4, 4);
				actions.Add(ShootingActions.Combo);
				combo = 0;
				AddScore(GameParametersDatabase.Instance.SandboxShootingHitScore, GameParametersDatabase.Instance.SandboxShootingComboScore, target.transform.position);
			}
			else
			{
				actions.Add(ShootingActions.Hit);
				AddScore(GameParametersDatabase.Instance.SandboxShootingHitScore, 0, target.transform.position);
			}
		}
		else
		{
			actions.Add(ShootingActions.KillHostage);
			combo = 0;
			AddScore(GameParametersDatabase.Instance.SandboxShootingKillHostageScore, 0, target.transform.position);
		}
	}

	public void OnTargetMissed(ShootingTarget target)
	{
		if (!GameOver && target.IsShooter)
		{
			actions.Add(ShootingActions.Miss);
			combo = 0;
			AddScore(GameParametersDatabase.Instance.SandboxShootingMissScore, 0, target.transform.position);
		}
	}

	private IEnumerator Start()
	{
		yield return new WaitForSeconds(1f);
		ReloadSound.Play();
		yield return new WaitForSeconds(1f);
		Timer.StartTimer();
		Bullets.Count = GameParametersDatabase.Instance.SandboxShootingBullets;
		while (!GameOver)
		{
			yield return new WaitWhile(() => WindowManager.AnyWindowOpen);
			UpdateTargets();
			ShootingTarget target = readyTargets.PopRandomItem();
			float timeBetweenTragets = ((GameManager.State.Sandbox.ShootingRound > 4) ? 1f : 1.5f);
			if (InputManager.UsingGamepad)
			{
				timeBetweenTragets *= 1.5f;
			}
			if (target != null)
			{
				target.Initialize(Random.Range(0, 100) < 70, timeBetweenTragets);
			}
			yield return new WaitForSeconds(timeBetweenTragets);
		}
		ShowResults();
	}

	private void ShowResults()
	{
		int robertScore = 0;
		List<ShootingActions> list = new List<ShootingActions>();
		int num = GetOpponentTargetScore();
		int num2 = GameParametersDatabase.Instance.SandboxShootingBullets;
		while (num >= 1000)
		{
			list.Add(ShootingActions.Combo);
			robertScore = 1000;
			num -= 1000;
			num2 -= 5;
		}
		int num3 = 0;
		while (num2 > 0 && num > 0)
		{
			if (num3 == 3)
			{
				list.Add(ShootingActions.Miss);
				num -= GameParametersDatabase.Instance.SandboxShootingMissScore;
				robertScore += GameParametersDatabase.Instance.SandboxShootingMissScore;
				num3 = 0;
			}
			else
			{
				list.Add(ShootingActions.Hit);
				num -= GameParametersDatabase.Instance.SandboxShootingHitScore;
				robertScore += GameParametersDatabase.Instance.SandboxShootingHitScore;
				num2--;
				num3++;
			}
		}
		while (num2 > 0)
		{
			if (num2 >= 2)
			{
				num2 -= 2;
				list.Add(ShootingActions.KillHostage);
				list.Add(ShootingActions.Hit);
				robertScore += GameParametersDatabase.Instance.SandboxShootingKillHostageScore;
				robertScore += GameParametersDatabase.Instance.SandboxShootingHitScore;
			}
			else
			{
				list.Add(ShootingActions.Miss);
				list.Add(ShootingActions.Hit);
				robertScore += GameParametersDatabase.Instance.SandboxShootingMissScore;
				robertScore += GameParametersDatabase.Instance.SandboxShootingHitScore;
				num2--;
			}
		}
		ResultWindow.Show(actions, scoreSum, list, robertScore, delegate
		{
			if (scoreSum == robertScore)
			{
				ConfirmationWindow.Show(TextDatabase.GetLocalizedText("SandboxShootingDrawMessage"), delegate(bool agree)
				{
					if (agree)
					{
						GameLevelManager.LoadLevel("ShootingRange", checkpoint: false);
					}
					else
					{
						GameLevelManager.LoadLevel("DayStart", checkpoint: true);
					}
				});
			}
			else
			{
				if (scoreSum < robertScore)
				{
					GameManager.State.Employees.CopSlots -= 2;
				}
				else if (scoreSum > robertScore)
				{
					GameManager.State.Employees.CopSlots += 2;
				}
				GameLevelManager.LoadLevel("DayStart", checkpoint: true);
			}
		});
	}

	private int GetOpponentTargetScore()
	{
		int num = 0;
		switch (GameManager.State.Sandbox.ShootingRound)
		{
		case 1:
		case 2:
			num = Random.Range(600, 901);
			break;
		case 3:
		case 4:
			num = Random.Range(900, 1201);
			break;
		case 5:
		case 6:
			num = Random.Range(900, 1501);
			break;
		default:
			num = Random.Range(1200, 1501);
			break;
		}
		return Mathf.RoundToInt((float)num / 100f) * 100;
	}

	private void UpdateTargets()
	{
		readyTargets.Clear();
		for (int i = 0; i < Targets.Length; i++)
		{
			if (Targets[i].IsCompletelyDown)
			{
				readyTargets.Add(Targets[i]);
			}
		}
	}

	private void AddScore(int score, int comboScore, Vector2 position)
	{
		scoreSum += score;
		scoreSum += comboScore;
		ScoreText.text = scoreSum.ToString();
		ScoreObject.Show(score, comboScore, position);
	}
}
