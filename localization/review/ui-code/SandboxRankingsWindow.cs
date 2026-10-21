using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class SandboxRankingsWindow : MonoBehaviour
{
	[SerializeField]
	private bool IsLeaderboadScreen;

	[SerializeField]
	private GameObject RankingsRoot;

	[SerializeField]
	private SandboxRankingItem[] Items;

	[SerializeField]
	private GameObject LoadingIndicator;

	[SerializeField]
	private GameObject ErrorMessagePanel;

	[SerializeField]
	private TextMeshProUGUI ErrorMessageText;

	private Action retryCallback;

	private bool exiting;

	public void Retry()
	{
		ErrorMessagePanel.SetActive(value: false);
		Action action = retryCallback;
		retryCallback = null;
		action?.Invoke();
	}

	public void GoBackToMainMenu()
	{
		if (!exiting)
		{
			exiting = true;
			GameLevelManager.LoadLevel("MainMenu", checkpoint: false);
		}
	}

	private IEnumerator Start()
	{
		ClearRankings();
		yield return new WaitForSeconds(0.1f);
		UploadScores(delegate
		{
			GetScores(delegate(LeaderboardItem[] entries)
			{
				FillRankings(entries);
			});
		});
	}

	private void ClearRankings()
	{
		SandboxRankingItem[] items = Items;
		foreach (SandboxRankingItem sandboxRankingItem in items)
		{
			sandboxRankingItem.gameObject.SetActive(value: false);
		}
		LoadingIndicator.SetActive(value: true);
		ErrorMessagePanel.SetActive(value: false);
	}

	private void FillRankings(LeaderboardItem[] entries)
	{
		LoadingIndicator.SetActive(value: false);
		ErrorMessagePanel.SetActive(value: false);
		for (int i = 0; i < entries.Length; i++)
		{
			SandboxRankingItem sandboxRankingItem = Items[i];
			sandboxRankingItem.gameObject.SetActive(value: true);
			LeaderboardItem leaderboardItem = entries[i];
			if (leaderboardItem.Details != null && leaderboardItem.Details.Length == 3)
			{
				sandboxRankingItem.Initialize(leaderboardItem.Rank, leaderboardItem.UserName, leaderboardItem.Score, leaderboardItem.Details[0], leaderboardItem.Details[1], leaderboardItem.Details[2], leaderboardItem.IsPlayer);
			}
			else
			{
				sandboxRankingItem.Initialize(leaderboardItem.Rank, leaderboardItem.UserName, leaderboardItem.Score, 0, 0, 0, leaderboardItem.IsPlayer);
			}
		}
	}

	private void UploadScores(Action callback)
	{
		if (IsLeaderboadScreen)
		{
			callback();
			return;
		}
		LoadingIndicator.SetActive(value: true);
		LeaderboardsManager.UploadScore(Leaderboards.SandboxDaysSurvived, GameManager.State.Day, new int[3]
		{
			GameManager.State.Jack.Money,
			GameManager.State.CrimesSolved,
			GameManager.State.LabourUnion.NumIllegalActivities
		}, delegate(bool success)
		{
			if (success)
			{
				callback();
			}
			else
			{
				ShowErrorMessage(TextDatabase.GetLocalizedText("SendScoreErrorMessage"), delegate
				{
					UploadScores(callback);
				});
			}
		});
	}

	private void GetScores(Action<LeaderboardItem[]> callback)
	{
		LoadingIndicator.SetActive(value: true);
		LeaderboardsManager.GetScores(Leaderboards.SandboxDaysSurvived, Items.Length, delegate(LeaderboardItem[] entries)
		{
			if (entries != null)
			{
				callback(entries);
			}
			else
			{
				ShowErrorMessage(TextDatabase.GetLocalizedText("GetScoresErrorMessage"), delegate
				{
					GetScores(callback);
				});
			}
		});
	}

	private void ShowErrorMessage(string message, Action retryCallback)
	{
		LoadingIndicator.SetActive(value: false);
		ErrorMessagePanel.SetActive(value: true);
		ErrorMessageText.text = message;
		this.retryCallback = retryCallback;
	}
}
