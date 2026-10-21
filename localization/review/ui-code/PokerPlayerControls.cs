using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PokerPlayerControls : MonoBehaviour
{
	[SerializeField]
	private GameObject ControlsRoot;

	[SerializeField]
	private Button CheckButton;

	[SerializeField]
	private Button CallButton;

	[SerializeField]
	private TextMeshProUGUI CallButtonText;

	[SerializeField]
	private Button BetButton;

	[SerializeField]
	private TextMeshProUGUI BetButtonText;

	[SerializeField]
	private Button FoldButton;

	[SerializeField]
	private Button QuitButton;

	[SerializeField]
	private PokerBetControls BetControls;

	private PokerGameManager gameManager;

	private PokerPlayerHuman player;

	private bool wasBetting;

	public void Initialize(PokerGameManager game)
	{
		gameManager = game;
		player = game.Game.HumanPlayer;
	}

	public void Check()
	{
		player.Check();
	}

	public void Call()
	{
		if (gameManager.Game.CurrentBet - player.CurrentBet <= player.Money)
		{
			player.Call();
		}
		else
		{
			player.AllIn();
		}
	}

	public void Bet()
	{
		bool raising = gameManager.Game.CurrentBet > player.CurrentBet;
		ControlsRoot.SetActive(value: false);
		BetControls.Open(raising, gameManager.Game.MinimumBet, player.Money - (gameManager.Game.CurrentBet - player.CurrentBet), gameManager.Game.MinimumBet, delegate(int amount)
		{
			ControlsRoot.SetActive(value: true);
			if (amount > 0)
			{
				if (raising)
				{
					player.Raise(amount);
				}
				else
				{
					player.Bet(amount);
				}
			}
		});
	}

	public void Fold()
	{
		player.Fold();
	}

	public void Quit()
	{
		if (player.HasLost)
		{
			gameManager.Quit();
			return;
		}
		string message = ((!GameManager.State.IsSandbox) ? TextDatabase.GetLocalizedText("PokerQuitMessage") : TextDatabase.GetLocalizedText("SandboxPokerQuitMessage"));
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(message, delegate(bool result)
		{
			if (result)
			{
				gameManager.Quit();
			}
		});
	}

	private void Awake()
	{
		DisableControls();
	}

	private void Update()
	{
		if (!(gameManager == null) && player.IsBetting != wasBetting)
		{
			if (player.IsBetting)
			{
				EnableControls();
			}
			else
			{
				DisableControls();
			}
			wasBetting = player.IsBetting;
		}
	}

	private void EnableControls()
	{
		int num = gameManager.Game.CurrentBet - player.CurrentBet;
		if (num == 0)
		{
			CallButton.gameObject.SetActive(value: false);
			CheckButton.gameObject.SetActive(value: true);
			CheckButton.interactable = true;
		}
		else
		{
			CheckButton.gameObject.SetActive(value: false);
			CallButton.gameObject.SetActive(value: true);
			CallButton.interactable = player.Money > 0;
			if (player.Money >= num)
			{
				CallButtonText.text = TextDatabase.GetLocalizedText("PokerCall") + " (" + TextFormatter.Money(num) + ")";
			}
			else
			{
				CallButtonText.text = TextDatabase.GetLocalizedText("PokerAllIn") + " (" + TextFormatter.Money(player.Money) + ")";
			}
		}
		BetButtonText.text = ((num <= 0) ? TextDatabase.GetLocalizedText("PokerBet") : TextDatabase.GetLocalizedText("PokerRaise"));
		BetButton.interactable = player.Money >= num + gameManager.Game.MinimumBet;
		FoldButton.interactable = true;
	}

	private void DisableControls()
	{
		CallButton.gameObject.SetActive(value: false);
		CheckButton.gameObject.SetActive(value: true);
		CheckButton.interactable = false;
		BetButton.interactable = false;
		FoldButton.interactable = false;
		QuitButton.interactable = true;
	}
}
