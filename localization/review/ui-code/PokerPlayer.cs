using System;

public class PokerPlayer
{
	public virtual string Name { get; private set; }

	public int Money { get; private set; }

	public bool IsAllIn { get; private set; }

	public PlayerPokerHand Hand { get; private set; }

	public bool HasLost { get; set; }

	public bool HasFolded { get; private set; }

	public int CurrentBet { get; private set; }

	protected bool CanCheck => Game.CurrentBet == CurrentBet;

	protected bool CanCall => Money >= Game.CurrentBet - CurrentBet;

	public PokerActions LastAction { get; private set; }

	public int LastBetAmount { get; private set; }

	public int LastWinAmount { get; private set; }

	public bool IsBetting { get; private set; }

	protected PokerGame Game { get; private set; }

	public event Action OnAction;

	public PokerPlayer(PokerGame game, int money)
	{
		Game = game;
		Money = money;
		Hand = new PlayerPokerHand(game);
	}

	public virtual void ClearHand()
	{
		Hand.Clear();
		HasFolded = false;
		LastAction = PokerActions.None;
		CurrentBet = 0;
		LastWinAmount = 0;
		if (Money < Game.MinimumBet)
		{
			HasLost = true;
		}
	}

	public void StartBetting()
	{
		IsBetting = true;
		DoBetting();
		this.OnAction();
	}

	protected virtual void DoBetting()
	{
	}

	public void PutMoneyInPot(int amount)
	{
		CurrentBet += amount;
		Money -= amount;
		if (Money == 0)
		{
			IsAllIn = true;
			LastAction = PokerActions.AllIn;
		}
		Game.PutInPot(amount, this);
	}

	public void Bet(int amount)
	{
		LastAction = PokerActions.Bet;
		LastBetAmount = amount;
		PutMoneyInPot(amount);
		IsBetting = false;
	}

	public void Raise(int amount)
	{
		int num = Game.CurrentBet - CurrentBet;
		LastBetAmount = amount;
		LastAction = PokerActions.Raise;
		PutMoneyInPot(num + amount);
		IsBetting = false;
	}

	public void AllIn()
	{
		PutMoneyInPot(Money);
		IsBetting = false;
	}

	public void BetAnte()
	{
		PutMoneyInPot(Game.MinimumBet);
	}

	public void Check()
	{
		LastAction = PokerActions.Check;
		IsBetting = false;
	}

	public void Call()
	{
		int amount = Game.CurrentBet - CurrentBet;
		LastAction = PokerActions.Call;
		PutMoneyInPot(amount);
		IsBetting = false;
	}

	public void Fold()
	{
		HasFolded = true;
		LastAction = PokerActions.Fold;
		IsBetting = false;
	}

	public void ShowHand()
	{
		LastAction = PokerActions.ShowHand;
	}

	public void Win(int amount)
	{
		Money += amount;
		LastAction = PokerActions.Win;
		LastWinAmount += amount;
		IsAllIn = false;
	}
}
