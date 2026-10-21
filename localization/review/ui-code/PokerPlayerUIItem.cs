using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PokerPlayerUIItem : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI PlayerName;

	[SerializeField]
	private GameObject CardsRoot;

	[SerializeField]
	private PokerMiniCard[] Cards;

	[SerializeField]
	private TextMeshProUGUI HandName;

	[SerializeField]
	private GameObject BetRoot;

	[SerializeField]
	private TextMeshProUGUI BetText;

	[SerializeField]
	private TextMeshProUGUI BetAmount;

	[SerializeField]
	private GameObject CheckedRoot;

	[SerializeField]
	private GameObject CalledRoot;

	[SerializeField]
	private GameObject FoldedRoot;

	[SerializeField]
	private GameObject AllInRoot;

	[SerializeField]
	private GameObject WonRoot;

	[SerializeField]
	private TextMeshProUGUI WonAmount;

	[SerializeField]
	private TextMeshProUGUI Money;

	private PokerPlayer player;

	private List<GameObject> items = new List<GameObject>();

	private int previousMoney = -1;

	private PokerActions? lastAction;

	private List<PokerCard> playerCards = new List<PokerCard>();

	public void Initialize(PokerPlayer player)
	{
		this.player = player;
		player.OnAction += delegate
		{
			lastAction = PokerActions.None;
		};
		PlayerName.text = player.Name;
		UpdateMoney();
		foreach (GameObject item in items)
		{
			item.SetActive(value: false);
		}
	}

	private void Awake()
	{
		items.Add(CardsRoot);
		items.Add(BetRoot);
		items.Add(CheckedRoot);
		items.Add(CalledRoot);
		items.Add(FoldedRoot);
		items.Add(AllInRoot);
		items.Add(WonRoot);
	}

	private void Update()
	{
		UpdateMoney();
		UpdateAction();
	}

	private void UpdateMoney()
	{
		if (player.Money != previousMoney)
		{
			previousMoney = player.Money;
			Money.text = TextFormatter.Money(player.Money);
		}
	}

	private void UpdateAction()
	{
		if (player is PokerPlayerHuman && player.LastAction != PokerActions.Win && player.LastAction != PokerActions.Fold)
		{
			ShowCards();
			return;
		}
		if (lastAction.HasValue)
		{
			PokerActions? pokerActions = lastAction;
			if (pokerActions.GetValueOrDefault() == player.LastAction && pokerActions.HasValue)
			{
				return;
			}
		}
		GameObject gameObject = null;
		switch (player.LastAction)
		{
		case PokerActions.Check:
			gameObject = CheckedRoot;
			break;
		case PokerActions.Call:
			gameObject = CalledRoot;
			break;
		case PokerActions.Fold:
			gameObject = FoldedRoot;
			break;
		case PokerActions.AllIn:
			gameObject = AllInRoot;
			break;
		case PokerActions.Bet:
			gameObject = BetRoot;
			ShowBet(raising: false);
			break;
		case PokerActions.Raise:
			gameObject = BetRoot;
			ShowBet(raising: true);
			break;
		case PokerActions.Win:
			gameObject = WonRoot;
			WonAmount.text = TextFormatter.Money(player.LastWinAmount);
			break;
		case PokerActions.ShowHand:
			gameObject = CardsRoot;
			ShowCards();
			break;
		}
		if (gameObject != null)
		{
			gameObject.SetActive(value: true);
			Animator component = gameObject.GetComponent<Animator>();
			if (component != null)
			{
				component.SetTrigger("Enter");
			}
		}
		foreach (GameObject item in items)
		{
			if (item != gameObject)
			{
				item.SetActive(value: false);
			}
		}
		lastAction = player.LastAction;
	}

	private void ShowBet(bool raising)
	{
		BetText.text = ((!raising) ? TextDatabase.GetLocalizedText("PokerBet") : TextDatabase.GetLocalizedText("PokerRaise"));
		BetAmount.text = TextFormatter.Money(player.LastBetAmount);
	}

	private void ShowCards()
	{
		if (player == null || player.Hand.BestHand == null || player.Hand.BestHand.Cards.Count == 0)
		{
			CardsRoot.SetActive(value: false);
			return;
		}
		foreach (GameObject item in items)
		{
			if (item != CardsRoot)
			{
				item.SetActive(value: false);
			}
		}
		CardsRoot.SetActive(value: true);
		if (playerCards.AreEqual(player.Hand.BestHand.Cards))
		{
			return;
		}
		playerCards.Clear();
		playerCards.AddRange(player.Hand.BestHand.Cards);
		for (int i = 0; i < Cards.Length; i++)
		{
			if (i < playerCards.Count)
			{
				Cards[i].gameObject.SetActive(value: true);
				Cards[i].Initialize(playerCards[i]);
			}
			else
			{
				Cards[i].gameObject.SetActive(value: false);
			}
		}
		HandName.text = player.Hand.BestHand.Type.GetText();
	}
}
