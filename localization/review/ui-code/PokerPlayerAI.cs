using UnityEngine;

public class PokerPlayerAI : PokerPlayer
{
	private const int highPotValue = 4000;

	private const int averageBetValue = 1000;

	private const int highBetValue = 2000;

	private int lastCommunityCount = -1;

	private int lastPotAmount;

	private int numPlaysThisRound;

	public override string Name => TextDatabase.GetLocalizedText("PokerPlayerName" + (int)Identity);

	public PokerAIPlayers Identity { get; private set; }

	public int HighPotValue => Mathf.RoundToInt(4000f * Random.Range(0.8f, 1.2f));

	public int AverageBetValue => Mathf.RoundToInt(1000f * Random.Range(0.8f, 1.2f));

	public int HighBetValue => Mathf.RoundToInt(2000f * Random.Range(0.8f, 1.2f));

	private bool NewRound => base.Game.CommunityCards.Count != lastCommunityCount;

	public PokerPlayerAI(PokerGame game, int money, PokerAIPlayers identity)
		: base(game, money)
	{
		Identity = identity;
	}

	public override void ClearHand()
	{
		base.ClearHand();
		lastCommunityCount = -1;
		lastPotAmount = base.Game.Pot.Amount;
		numPlaysThisRound = 0;
	}

	protected override void DoBetting()
	{
		if (NewRound)
		{
			numPlaysThisRound = 0;
		}
		else
		{
			numPlaysThisRound++;
		}
		switch (Identity)
		{
		case PokerAIPlayers.Player2:
			DoScaryPants();
			break;
		case PokerAIPlayers.Boss:
			DoBoss();
			break;
		case PokerAIPlayers.Player4:
			DoStupid();
			break;
		}
		lastPotAmount = base.Game.Pot.Amount;
		lastCommunityCount = base.Game.CommunityCards.Count;
	}

	private void DoScaryPants()
	{
		foreach (PokerPlayer player in base.Game.Players)
		{
			if (player != this && (player.LastAction == PokerActions.Bet || player.LastAction == PokerActions.Raise || player.LastAction == PokerActions.AllIn))
			{
				if (player.LastBetAmount > AverageBetValue)
				{
					Fold();
					return;
				}
				if (base.Game.Pot.Amount > HighPotValue)
				{
					Fold();
					return;
				}
			}
		}
		if (base.Game.Pot.Amount - lastPotAmount > HighBetValue)
		{
			Fold();
		}
		else if (Random.Range(0, 100) > 90)
		{
			Fold();
		}
		else if (Random.Range(0, 100) > 50)
		{
			Play();
		}
		else
		{
			PlayNoBets();
		}
	}

	private void DoStupid()
	{
		if (Random.Range(0, 100) > 90)
		{
			Fold();
		}
		else
		{
			Play();
		}
	}

	private void DoBoss()
	{
		int num = base.Hand.HoleCards[0].RankNumber + base.Hand.HoleCards[1].RankNumber;
		bool flag = base.Hand.HoleCards[0].Suit == base.Hand.HoleCards[1].Suit;
		PokerHandTypes type = base.Hand.BestHand.Type;
		if (base.Game.CommunityCards.Count == 0)
		{
			if (num >= 22 && Random.Range(0, 100) > 30)
			{
				DoReRaise(1);
			}
			else if (num >= 18 && Random.Range(0, 100) > 30)
			{
				DoRaise(1);
			}
			else if (!flag && type == PokerHandTypes.NoPair)
			{
				PlaySafe();
			}
			else
			{
				Play();
			}
		}
		else if (type >= PokerHandTypes.ThreeOfAKind)
		{
			DoReRaise(3);
		}
		else if (type >= PokerHandTypes.TwoPairs && Random.Range(0, 100) > 30)
		{
			DoReRaise(2);
		}
		else if (num >= 22 && Random.Range(0, 100) > 50)
		{
			DoReRaise(1);
		}
		else if (num >= 18)
		{
			if (base.Game.Pot.Amount > HighPotValue)
			{
				if (type >= PokerHandTypes.OnePair)
				{
					Play();
				}
				else
				{
					PlaySafe();
				}
			}
			else
			{
				Play();
			}
		}
		else if (!flag || base.Game.Pot.Amount > HighPotValue)
		{
			PlaySafe();
		}
		else
		{
			Play();
		}
	}

	private void PlaySafe()
	{
		if (base.CanCheck)
		{
			Check();
		}
		else
		{
			Fold();
		}
	}

	private void PlayNoBets()
	{
		if (base.CanCheck)
		{
			Check();
		}
		else if (base.CanCall)
		{
			Call();
		}
		else if (base.Money > 0)
		{
			AllIn();
		}
	}

	private void Play()
	{
		if (numPlaysThisRound == 0 && base.Game.Pot.Amount - lastPotAmount <= AverageBetValue && base.Game.Pot.Amount <= HighPotValue && Random.Range(0, 100) > 50)
		{
			DoRaise(1);
		}
		else if (base.CanCheck)
		{
			Check();
		}
		else if (base.CanCall)
		{
			Call();
		}
		else if (base.Money > 0)
		{
			AllIn();
		}
	}

	private void DoRaise(int value)
	{
		int num = base.Game.CurrentBet - base.CurrentBet;
		int betAmount = GetBetAmount(value);
		betAmount = Mathf.Min(betAmount, base.Money - num);
		if (betAmount <= num)
		{
			PlayNoBets();
		}
		else if (numPlaysThisRound == 0)
		{
			if (base.CurrentBet < base.Game.CurrentBet)
			{
				Raise(betAmount);
			}
			else
			{
				Bet(betAmount);
			}
		}
		else
		{
			Play();
		}
	}

	private void DoReRaise(int value)
	{
		int num = base.Game.CurrentBet - base.CurrentBet;
		int betAmount = GetBetAmount(value);
		betAmount = Mathf.Min(betAmount, base.Money - num);
		if (betAmount <= num)
		{
			PlayNoBets();
		}
		else if (numPlaysThisRound <= 1)
		{
			if (base.CurrentBet < base.Game.CurrentBet)
			{
				Raise(betAmount);
			}
			else
			{
				Bet(betAmount);
			}
		}
		else
		{
			Play();
		}
	}

	private int GetBetAmount(int value)
	{
		return value switch
		{
			1 => Random.Range(1, 10) * base.Game.MinimumBet, 
			2 => Random.Range(10, 20) * base.Game.MinimumBet, 
			_ => Random.Range(20, 30) * base.Game.MinimumBet, 
		};
	}
}
