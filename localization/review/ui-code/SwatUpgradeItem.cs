using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SwatUpgradeItem : ListUIItem
{
	[SerializeField]
	private SwatUpdateTypes UpgradeType;

	[SerializeField]
	private int Level = 1;

	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private Image ColoredBar;

	private Animator animator;

	private Button button;

	private Color color;

	private bool isAvailable;

	protected override void OnClick()
	{
		UpgradeType.Execute();
		animator.SetBool("IsSelected", value: true);
		BaseWindowSingleton<SwatUpgradeWindow>.Instance.OnUpgradeSelected();
	}

	protected override void Awake()
	{
		base.Awake();
		animator = GetComponent<Animator>();
		button = GetComponent<Button>();
		color = ColoredBar.color;
	}

	private void OnEnable()
	{
		Text.text = UpgradeType.GetDescription(Level);
		if (UpgradeType == SwatUpdateTypes.Effectiveness)
		{
			isAvailable = GameManager.State.Swat.EffectivenessLevel >= Level - 1;
		}
		else
		{
			isAvailable = GameManager.State.Swat.EnduranceLevel >= Level - 1;
		}
		animator.SetBool("IsAvailable", isAvailable);
		animator.SetBool("IsSelected", value: false);
		if (UpgradeType == SwatUpdateTypes.Effectiveness)
		{
			button.interactable = GameManager.State.Swat.EffectivenessLevel == Level - 1;
		}
		else
		{
			button.interactable = GameManager.State.Swat.EnduranceLevel == Level - 1;
		}
	}

	private void LateUpdate()
	{
		if (isAvailable)
		{
			ColoredBar.color = color;
		}
	}
}
