using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DispatchWindow : BaseWindow
{
	[Space(20f)]
	[SerializeField]
	private Image Image;

	[SerializeField]
	private SVGImage SVGImage;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Address;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private TextMeshProUGUI Requirements;

	[SerializeField]
	private Button SendButton;

	[Space(20f)]
	[SerializeField]
	protected ResourceSlot[] Slots;

	[SerializeField]
	private UIGroupNavigation CardsList;

	private bool cardListActivated;

	public Assignment Assignment { get; private set; }

	public ResourceSlot SwatSlot => GetFirstSlot(ResourceTypes.Swat);

	public ResourceSlot PaddyWagonSlot => GetFirstSlot(ResourceTypes.PaddyWagon);

	public bool Sent { get; private set; }

	public virtual bool UsesDetectiveCardList => false;

	protected virtual bool CanSend => true;

	public static DispatchWindow CurrentDispatch { get; private set; }

	public void Show(Assignment assignment)
	{
		Assignment = assignment;
		if (CardsList == null)
		{
			CardsList = MapCardList.Instance.NavigationGroup;
		}
		else
		{
			cardListActivated = true;
		}
		Sent = false;
		Open();
		Initialize();
	}

	public bool AddResource(ResourceCard card)
	{
		for (int i = 0; i < Slots.Length; i++)
		{
			ResourceSlot resourceSlot = Slots[i];
			if (resourceSlot.gameObject.activeSelf && resourceSlot.SlotEnabled && !(resourceSlot.Card != null) && resourceSlot.SlotType == card.SlotType)
			{
				resourceSlot.PutCard(card);
				card.Deselect();
				return true;
			}
		}
		return false;
	}

	public void RemoveResource(ResourceCard card)
	{
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].Card == card)
			{
				if (UsesDetectiveCardList)
				{
					RemoveDetectiveCard(i);
				}
				else
				{
					MapCardList.Instance.PutBack(Slots[i].ClearCard(), withAnimation: true);
				}
				break;
			}
		}
	}

	public override void Open()
	{
		CurrentDispatch = this;
		base.Open();
	}

	public override void Close()
	{
		SendResources();
		CurrentDispatch = null;
		base.Close();
	}

	public void Send()
	{
		if (OnSendPressed())
		{
			Sent = true;
			Close();
			MapSoundManager.OnCopsDeparted();
		}
	}

	public void PutBackAllCards()
	{
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].Card != null)
			{
				if (UsesDetectiveCardList)
				{
					RemoveDetectiveCard(i);
				}
				else
				{
					MapCardList.Instance.PutBack(Slots[i].ClearCard(), withAnimation: true);
				}
			}
		}
		if (base.CompletelyOpen)
		{
			this.InvokeAction(ActivateCardList, 0.5f);
		}
	}

	protected virtual bool OnSendPressed()
	{
		return true;
	}

	protected List<Resource> GetSelectedResources()
	{
		List<Resource> list = new List<Resource>();
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].SlotEnabled && Slots[i].Card != null)
			{
				list.Add(Slots[i].Card.Resource);
			}
		}
		return list;
	}

	public void ActivateCardList()
	{
		CardsList.ForceActivate();
		cardListActivated = true;
	}

	public void DeactivateCardList()
	{
		CardsList.Deactivate();
		cardListActivated = false;
	}

	private void Initialize()
	{
		OnInitialize(Assignment);
		SendButton.interactable = false;
		SetImage();
		if (Title != null)
		{
			Title.text = Assignment.Title;
		}
		if (Address != null)
		{
			Address.text = Assignment.Location.Name;
		}
		if (Description != null)
		{
			Description.text = Assignment.Description;
		}
		if (Requirements != null)
		{
			Requirements.text = GenerateRequirementText();
		}
	}

	private void SetImage()
	{
		if (SVGImage != null && Assignment.VectorImage != null)
		{
			if (Image != null)
			{
				Image.gameObject.SetActive(value: false);
			}
			SVGImage.vectorGraphics = Assignment.VectorImage;
		}
		else if (Image != null)
		{
			if (SVGImage != null)
			{
				SVGImage.vectorGraphics = null;
			}
			Image.gameObject.SetActive(value: true);
			if (Assignment.Image != null)
			{
				Image.sprite = Assignment.Image;
			}
			else
			{
				Image.sprite = Assignment.Location.Image;
			}
		}
	}

	protected virtual string GenerateRequirementText()
	{
		int num = 0;
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].SlotEnabled && (Slots[i].SlotType == ResourceTypes.Officer || Slots[i].SlotType == ResourceTypes.Detective) && Slots[i].IsMandatory)
			{
				num++;
			}
		}
		List<string> list = new List<string>();
		string item = string.Format(TextDatabase.GetLocalizedText("DispatchRequirementOfficer"), num);
		list.Add(item);
		if (SwatSlot != null && SwatSlot.SlotEnabled && SwatSlot.IsMandatory)
		{
			string localizedText = TextDatabase.GetLocalizedText("DispatchRequirementSwat");
			list.Add(localizedText);
		}
		if (PaddyWagonSlot != null && PaddyWagonSlot.SlotEnabled && PaddyWagonSlot.IsMandatory)
		{
			string localizedText2 = TextDatabase.GetLocalizedText("DispatchRequirementPaddyWagon");
			list.Add(localizedText2);
		}
		string text = list[0];
		if (list.Count > 2)
		{
			string text2 = text;
			text = text2 + ", " + list[1] + " " + TextDatabase.GetLocalizedText("DispatchRequirementAnd") + " " + list[2];
		}
		else if (list.Count > 1)
		{
			string text2 = text;
			text = text2 + " " + TextDatabase.GetLocalizedText("DispatchRequirementAnd") + " " + list[1];
		}
		return text + ".";
	}

	protected virtual void OnInitialize(Assignment assignment)
	{
	}

	protected override void Update()
	{
		base.Update();
		if (Assignment == null)
		{
			return;
		}
		if (!CanSend)
		{
			SendButton.interactable = false;
			return;
		}
		if (cardListActivated && base.HasFocus && (!CardsList.IsActivated || UIGroupNavigation.CurrentActiveGroup != CardsList))
		{
			CardsList.ForceActivate();
		}
		bool flag = true;
		bool flag2 = false;
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].SlotEnabled && Slots[i].gameObject.activeSelf)
			{
				if (Slots[i].IsMandatory && Slots[i].Card == null)
				{
					flag = false;
					break;
				}
				if ((Slots[i].SlotType == ResourceTypes.Detective || Slots[i].SlotType == ResourceTypes.Officer) && Slots[i].Card != null)
				{
					flag2 = true;
				}
			}
		}
		SendButton.interactable = flag && flag2;
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		if (WindowManager.TopMostWindow == this)
		{
			ActivateCardList();
		}
	}

	protected override void OnClose()
	{
		if (Assignment != null)
		{
			PutBackAllCards();
			Assignment = null;
		}
	}

	private void SendResources()
	{
		if (Sent)
		{
			Assignment.SendOfficers(GetSelectedResources());
		}
		else
		{
			Assignment.RefuseToSendOfficers();
		}
	}

	private ResourceSlot GetFirstSlot(ResourceTypes type)
	{
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].SlotType == type)
			{
				return Slots[i];
			}
		}
		return null;
	}

	private void RemoveDetectiveCard(int index)
	{
		if (base.CompletelyOpen)
		{
			DetectiveCardList.Current.PutBack(Slots[index].ClearCard(), withAnimation: true);
			return;
		}
		GameObject gameObject = Slots[index].ClearCard().gameObject;
		gameObject.SetActive(value: false);
		Object.Destroy(gameObject);
	}
}
