using System.Collections;
using UnityEngine;

public class PokerGameManager : MonoBehaviour
{
	[SerializeField]
	private PokerPlayerUIItem[] PlayerItems;

	[SerializeField]
	private PokerCardObject[] CommunityCards;

	[SerializeField]
	private PokerCardObject[] HoleCards;

	[SerializeField]
	private PokerPotUIItem Pot;

	[SerializeField]
	private PokerPlayerControls PlayerControls;

	[SerializeField]
	private Animator Player2Animator;

	[SerializeField]
	private Animator Player4Animator;

	[SerializeField]
	private Animator BossAnimator;

	[SerializeField]
	private GenericTutorialWindow MessageWindow;

	private bool folded;

	private bool askedToLeave;

	public PokerGame Game { get; private set; }

	private IEnumerator Start()
	{
		HideAllCards(instantly: true);
		int limit = GameManager.State.LabourUnion.PokerLimit;
		if (GameManager.State.IsSandbox)
		{
			limit = GameParametersDatabase.Instance.SandboxPokerLimit;
		}
		else if (limit == 0)
		{
			limit = GameParametersDatabase.Instance.PokerLimit1;
		}
		Game = new PokerGame(limit, GameParametersDatabase.Instance.PokerMinimumBet);
		Pot.Initialize(Game);
		PlayerControls.Initialize(this);
		InitializedPlayerItems();
		while (true)
		{
			yield return StartCoroutine(WaitForSecondsOrPause(1f));
			Game.ResetTheDeck();
			UpdatePlayers();
			if (Game.NumPlayersLeft < 2)
			{
				break;
			}
			if (Game.HumanPlayer.HasLost)
			{
				yield return StartCoroutine(ASkToQuit());
			}
			yield return StartCoroutine(GameCoroutine());
			yield return StartCoroutine(WaitForSecondsOrPause(1f));
			HideAllCards(instantly: false);
		}
		yield return StartCoroutine(WaitForSecondsOrPause(1f));
		Quit();
	}

	private IEnumerator GameCoroutine()
	{
		Game.BetAnteForAllPlayers();
		yield return StartCoroutine(WaitForSecondsOrPause(1f));
		Game.DealHoleCards();
		yield return StartCoroutine(ShowPlayerHoleCards());
		bool dealtNewCards = true;
		do
		{
			if (Game.NumPlayersThatCanBet >= 2)
			{
				while (Game.DoBettingForNextPlayer())
				{
					yield return new WaitWhile(() => Game.BettingPlayer != null && Game.BettingPlayer.IsBetting);
					CheckForPlayerFold();
					yield return StartCoroutine(WaitForSecondsOrPause(1f));
				}
			}
			if (Game.NumPlayersLeft < 2)
			{
				Game.SplitWinnings();
				yield break;
			}
			dealtNewCards = Game.DealCommunityCards();
			if (dealtNewCards)
			{
				yield return StartCoroutine(UpdateCommunityCards());
				yield return StartCoroutine(WaitForSecondsOrPause(1f));
			}
		}
		while (dealtNewCards);
		Game.ShowHands();
		yield return StartCoroutine(WaitForSecondsOrPause(2f));
		Game.SplitWinnings();
	}

	public void Quit()
	{
		if (GameManager.State.IsSandbox)
		{
			if (Game.HumanPlayer.HasLost)
			{
				if (Game.NumPlayersLeft < 2)
				{
					MessageWindow.Show(TextDatabase.GetLocalizedText("PokerMessageTitle"), TextDatabase.GetLocalizedText("SandboxPokerLostMessage2"), TextDatabase.GetLocalizedText("Proceed"), delegate
					{
						GameManager.State.Employees.CopSlots++;
						GameLevelManager.LoadLevel("Map", checkpoint: false);
					});
				}
				else
				{
					GameManager.State.Employees.CopSlots--;
					GameLevelManager.LoadLevel("Map", checkpoint: false);
				}
			}
			else
			{
				MessageWindow.Show(TextDatabase.GetLocalizedText("PokerMessageTitle"), TextDatabase.GetLocalizedText("SandboxPokerWinMessage"), TextDatabase.GetLocalizedText("Proceed"), delegate
				{
					GameManager.State.Employees.CopSlots++;
					GameLevelManager.LoadLevel("Map", checkpoint: false);
				});
			}
		}
		else
		{
			GameManager.State.Jack.Earn(Game.HumanPlayer.Money);
			GameLevelManager.LoadLevel("DayStart", checkpoint: true);
		}
	}

	private void InitializedPlayerItems()
	{
		for (int i = 0; i < Game.Players.Count; i++)
		{
			PlayerItems[i].Initialize(Game.Players[i]);
		}
	}

	private void HideAllCards(bool instantly)
	{
		PokerCardObject[] communityCards = CommunityCards;
		foreach (PokerCardObject pokerCardObject in communityCards)
		{
			pokerCardObject.Exit(instantly);
			pokerCardObject.Flip(instantly);
		}
		PokerCardObject[] holeCards = HoleCards;
		foreach (PokerCardObject pokerCardObject2 in holeCards)
		{
			pokerCardObject2.Exit(instantly);
			pokerCardObject2.Flip(instantly);
		}
	}

	private IEnumerator ShowPlayerHoleCards()
	{
		if (!Game.HumanPlayer.HasLost)
		{
			for (int i = 0; i < 2; i++)
			{
				HoleCards[i].Initialize(Game.HumanPlayer.Hand.HoleCards[i]);
			}
			HoleCards[0].Enter(instantly: false);
			yield return new WaitForSeconds(0.15f);
			HoleCards[1].Enter(instantly: false);
			yield return new WaitForSeconds(0.5f);
			HoleCards[0].FlipBack(instantly: false);
			yield return new WaitForSeconds(0.15f);
			HoleCards[1].FlipBack(instantly: false);
			yield return new WaitForSeconds(0.3f);
			folded = false;
		}
	}

	private void CheckForPlayerFold()
	{
		if (!folded && Game.HumanPlayer.HasFolded)
		{
			folded = true;
			HoleCards[0].Flip(instantly: false);
			HoleCards[1].Flip(instantly: false);
		}
	}

	private IEnumerator UpdateCommunityCards()
	{
		for (int i = 0; i < Game.CommunityCards.Count; i++)
		{
			if (!CommunityCards[i].IsVisible)
			{
				CommunityCards[i].Initialize(Game.CommunityCards[i]);
				CommunityCards[i].FlipBack(instantly: true);
				CommunityCards[i].Enter(instantly: false);
				yield return new WaitForSeconds(0.3f);
			}
		}
	}

	private void UpdatePlayers()
	{
		PokerPlayer pokerPlayer = Game.Players.Find((PokerPlayer p) => p is PokerPlayerAI && (p as PokerPlayerAI).Identity == PokerAIPlayers.Player2);
		if (pokerPlayer.HasLost)
		{
			Player2Animator.SetTrigger("Exit");
		}
		PokerPlayer pokerPlayer2 = Game.Players.Find((PokerPlayer p) => p is PokerPlayerAI && (p as PokerPlayerAI).Identity == PokerAIPlayers.Player4);
		if (pokerPlayer2.HasLost)
		{
			Player4Animator.SetTrigger("Exit");
		}
		PokerPlayer pokerPlayer3 = Game.Players.Find((PokerPlayer p) => p is PokerPlayerAI && (p as PokerPlayerAI).Identity == PokerAIPlayers.Boss);
		if (pokerPlayer3.HasLost)
		{
			BossAnimator.SetTrigger("Exit");
		}
	}

	private IEnumerator ASkToQuit()
	{
		if (askedToLeave)
		{
			yield break;
		}
		yield return StartCoroutine(WaitForSecondsOrPause(1f));
		askedToLeave = true;
		bool isAsking = true;
		string message = ((!GameManager.State.IsSandbox) ? TextDatabase.GetLocalizedText("PokerLostMessage") : TextDatabase.GetLocalizedText("SandboxPokerLostMessage1"));
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(message, delegate(bool result)
		{
			if (result)
			{
				Quit();
			}
			isAsking = false;
		});
		yield return new WaitWhile(() => isAsking);
	}

	private IEnumerator WaitForSecondsOrPause(float seconds = 1f)
	{
		yield return new WaitForSeconds(seconds);
		yield return new WaitWhile(() => BaseWindowSingleton<PauseMenu>.Instance != null && BaseWindowSingleton<PauseMenu>.Instance.IsOpen);
	}
}
