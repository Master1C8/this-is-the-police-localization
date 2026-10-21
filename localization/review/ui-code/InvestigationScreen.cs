using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InvestigationScreen : BaseWindowSingleton<InvestigationScreen>
{
	[Space(20f)]
	[SerializeField]
	private Image MainImage;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	[Space(20f)]
	private GameObject GangInfoRoot;

	[SerializeField]
	private Image GangLogo;

	[SerializeField]
	private Image GangMemberPortrait;

	[Space(20f)]
	[SerializeField]
	private TextMeshProUGUI[] Witnesses;

	[SerializeField]
	private TextMeshProUGUI ClueText;

	[SerializeField]
	private Toggle FirstClueOption;

	[SerializeField]
	[Space(20f)]
	private InvestigationFrame FrameTemplate;

	[SerializeField]
	private Transform FrameSlotTemplate;

	[SerializeField]
	private Transform CrimeSequenceList;

	[SerializeField]
	private Transform FramesGrid;

	[SerializeField]
	private SequenceSolvedWindow SolvedWindow;

	[SerializeField]
	private UIGroupNavigation[] Groups;

	[SerializeField]
	private GameObject PutOnSequenceHint;

	[SerializeField]
	private GameObject PutBackHint;

	[SerializeField]
	private GameObject ClearAllHint;

	[SerializeField]
	private AudioSource FramePickSound;

	[SerializeField]
	private AudioSource FramePutSound;

	[SerializeField]
	private ConsultantHint Consultant;

	[NonSerialized]
	private Investigation investigation;

	private Action closeCallback;

	private int currentGroup;

	private bool initialized;

	private bool changingLists;

	public Investigation Investigation => investigation;

	public void Show(Investigation investigation, Action callback = null)
	{
		closeCallback = callback;
		initialized = false;
		this.investigation = investigation;
		Open();
		StartCoroutine(Initialize());
		currentGroup = 0;
	}

	public void SelectedClueChanged(int index)
	{
		if (investigation != null)
		{
			ClueText.text = investigation.Clues[index];
		}
	}

	public void ActivateCurrentGroup()
	{
		Groups[currentGroup].Activate();
		UpdateHints();
	}

	public void DeactivateCurrentGroup()
	{
		Groups[currentGroup].Deactivate();
	}

	public void SendFrameToOtherList(InvestigationFrameSlot slot, bool updateSelection)
	{
		StartCoroutine(ChangeListCoroutine(slot, updateSelection));
	}

	public void UpdateNavigationGroups()
	{
		StartCoroutine(UpdateNavigationGroupsInternal());
	}

	private IEnumerator UpdateNavigationGroupsInternal()
	{
		yield return 0;
		CrimeSequenceList.GetComponent<UIGroupNavigation>().ForceFixNavigation();
		CrimeSequenceList.GetComponent<UIGroupNavigation>().FixSelection();
		FramesGrid.GetComponent<UIGroupNavigation>().ForceFixNavigation();
		FramesGrid.GetComponent<UIGroupNavigation>().FixSelection();
		UpdateHints();
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Update()
	{
		base.Update();
		if (investigation != null && initialized && !investigation.SequenceIsSolved)
		{
			UpdateInput();
			UpdateSolution();
		}
	}

	private void UpdateInput()
	{
		if (InputManager.GetButtonDown("Next"))
		{
			DeactivateCurrentGroup();
			currentGroup++;
			if (currentGroup > Groups.Length - 1)
			{
				currentGroup = 0;
			}
			ActivateCurrentGroup();
		}
		else if (InputManager.GetButtonDown("Previous"))
		{
			DeactivateCurrentGroup();
			currentGroup--;
			if (currentGroup < 0)
			{
				currentGroup = Groups.Length - 1;
			}
			ActivateCurrentGroup();
		}
		else
		{
			if (!InputManager.GetButtonDown("Action1"))
			{
				return;
			}
			for (int i = 0; i < CrimeSequenceList.childCount; i++)
			{
				InvestigationFrameSlot component = CrimeSequenceList.GetChild(i).GetComponent<InvestigationFrameSlot>();
				if (component.Frame != null)
				{
					SendFrameToOtherList(component, updateSelection: false);
				}
			}
			UpdateCurrentGridSelection();
		}
	}

	private void UpdateSolution()
	{
		int num = 0;
		for (int i = 0; i < CrimeSequenceList.childCount; i++)
		{
			if (num >= investigation.FramesOnTheWall.Count)
			{
				break;
			}
			InvestigationFrameSlot component = CrimeSequenceList.GetChild(i).GetComponent<InvestigationFrameSlot>();
			if (!(component == null))
			{
				if (component.Frame != null)
				{
					investigation.FramesOnTheWall[num] = component.Frame.FrameId;
				}
				else
				{
					investigation.FramesOnTheWall[num] = 0;
				}
				num++;
			}
		}
		if (investigation.CheckSolution())
		{
			SolvedWindow.Show(investigation, delegate
			{
				Close();
				BaseWindowSingleton<InvestigationsWindow>.Instance.Close();
			});
		}
	}

	protected override void OnClose()
	{
		if (closeCallback != null)
		{
			closeCallback();
		}
		closeCallback = null;
	}

	private IEnumerator Initialize()
	{
		PutBackHint.SetActive(value: false);
		PutOnSequenceHint.SetActive(value: false);
		MainImage.sprite = investigation.Image;
		MainImage.sprite.texture.mipMapBias = -0.5f;
		Title.text = investigation.Title;
		Description.text = investigation.Description;
		GangInfoRoot.SetActive(investigation.IsInvestigatingGangMember);
		if (investigation.IsInvestigatingGangMember)
		{
			GangLogo.sprite = investigation.Gang.Logo;
			GangMemberPortrait.sprite = investigation.InvestigatingGangMember.Portrait;
		}
		for (int i = 0; i < Witnesses.Length; i++)
		{
			bool visible = i < investigation.NumClues;
			Witnesses[i].transform.parent.gameObject.SetActive(visible);
			if (visible)
			{
				string witnessName = investigation.WitnessNames[i];
				Witnesses[i].text = witnessName;
			}
		}
		FirstClueOption.isOn = true;
		ClueText.text = investigation.Clues[0];
		ClearSequence();
		CreateBeginFrame(CrimeSequenceList);
		for (int j = 0; j < investigation.FramesOnTheWall.Count; j++)
		{
			InvestigationFrameSlot slot = CreateFrameSlot();
			if (investigation.FramesOnTheWall[j] != 0)
			{
				CreateFrame(investigation.FramesOnTheWall[j], isNew: false, slot);
			}
		}
		CreateEndFrame(CrimeSequenceList);
		ClearGrid();
		Consultant.Initialize(investigation);
		int slotIndex = 0;
		for (int k = 0; k < investigation.FramesFound.Count; k++)
		{
			int frameId = investigation.FramesFound[k];
			if (!investigation.FramesOnTheWall.Contains(frameId))
			{
				bool isNew = k >= investigation.FramesFound.Count - investigation.NewFramesCount;
				if (isNew)
				{
					yield return new WaitForSeconds(0.3f);
				}
				CreateFrame(frameId, isNew, FramesGrid.GetChild(slotIndex).GetComponent<InvestigationFrameSlot>());
				slotIndex++;
			}
		}
		ActivateCurrentGroup();
		investigation.NewFramesCount = 0;
		initialized = true;
	}

	private void ClearSequence()
	{
		foreach (Transform item in CrimeSequenceList.transform)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
	}

	private void ClearGrid()
	{
		foreach (Transform item in FramesGrid.transform)
		{
			InvestigationFrameSlot component = item.GetComponent<InvestigationFrameSlot>();
			if (component != null)
			{
				InvestigationFrame investigationFrame = component.ClearSlot();
				if (investigationFrame != null)
				{
					UnityEngine.Object.Destroy(investigationFrame.gameObject);
				}
			}
		}
	}

	private void CreateBeginFrame(Transform list)
	{
		if (!(investigation is RGInvestigation))
		{
			InvestigationFrame investigationFrame = UnityEngine.Object.Instantiate(FrameTemplate);
			investigationFrame.InitializeBeginFrame(investigation);
			investigationFrame.transform.SetParent(list);
			investigationFrame.transform.localScale = new Vector3(1f, 1f, 1f);
		}
	}

	private InvestigationFrameSlot CreateFrameSlot()
	{
		InvestigationFrameSlot component = UnityEngine.Object.Instantiate(FrameSlotTemplate).GetComponent<InvestigationFrameSlot>();
		component.transform.SetParent(CrimeSequenceList);
		component.transform.localScale = new Vector3(1f, 1f, 1f);
		return component;
	}

	private void CreateFrame(int frameId, bool isNew, InvestigationFrameSlot slot)
	{
		InvestigationFrame component = UnityEngine.Object.Instantiate(FrameTemplate).GetComponent<InvestigationFrame>();
		component.InitializeFrame(investigation, frameId, isNew);
		slot.PutFrameOnThisSlot(component);
	}

	private void CreateEndFrame(Transform list)
	{
		if (!(investigation is RGInvestigation))
		{
			InvestigationFrame component = UnityEngine.Object.Instantiate(FrameTemplate).GetComponent<InvestigationFrame>();
			component.InitializeEndFrame(investigation);
			component.transform.SetParent(list);
			component.transform.localScale = new Vector3(1f, 1f, 1f);
		}
	}

	private void UpdateHints()
	{
		bool flag = false;
		bool flag2 = false;
		if (EventSystem.current.currentSelectedGameObject != null)
		{
			Selectable component = EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>();
			if (component != null && component.interactable)
			{
				if (EventSystem.current.currentSelectedGameObject.transform.parent == FramesGrid)
				{
					flag = true;
				}
				if (EventSystem.current.currentSelectedGameObject.transform.parent == CrimeSequenceList)
				{
					flag2 = true;
				}
			}
		}
		PutOnSequenceHint.SetActive(currentGroup == 0 && flag);
		PutBackHint.SetActive(currentGroup == 1 && flag2);
		bool active = false;
		for (int i = 0; i < CrimeSequenceList.childCount; i++)
		{
			InvestigationFrameSlot component2 = CrimeSequenceList.GetChild(i).GetComponent<InvestigationFrameSlot>();
			if (component2 != null && component2.Frame != null)
			{
				active = true;
				break;
			}
		}
		ClearAllHint.SetActive(active);
	}

	private IEnumerator ChangeListCoroutine(InvestigationFrameSlot slot, bool updateSelection)
	{
		if (changingLists && updateSelection)
		{
			yield break;
		}
		changingLists = true;
		if (slot.transform.parent == FramesGrid)
		{
			for (int i = 0; i < CrimeSequenceList.childCount; i++)
			{
				InvestigationFrameSlot seqSlot = CrimeSequenceList.GetChild(i).GetComponent<InvestigationFrameSlot>();
				if (seqSlot != null && seqSlot.Frame == null)
				{
					InvestigationFrame frame = slot.ClearSlot();
					seqSlot.PutFrameOnThisSlot(frame);
					FramePickSound.Play();
					break;
				}
			}
			if (updateSelection)
			{
				yield return 0;
				UpdateCurrentGridSelection();
			}
		}
		else
		{
			for (int j = 0; j < FramesGrid.childCount; j++)
			{
				InvestigationFrameSlot gridSlot = FramesGrid.GetChild(j).GetComponent<InvestigationFrameSlot>();
				if (gridSlot.Frame == null)
				{
					InvestigationFrame frame2 = slot.ClearSlot();
					gridSlot.PutFrameOnThisSlot(frame2);
					FramePutSound.Play();
					break;
				}
			}
			if (updateSelection)
			{
				yield return 0;
				UpdateCurrentGridSelection();
			}
		}
		changingLists = false;
	}

	private void UpdateCurrentGridSelection()
	{
		EventSystem.current.SetSelectedGameObject(null);
		if (!base.HasFocus)
		{
			return;
		}
		bool flag = false;
		Transform transform = Groups[currentGroup].transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			InvestigationFrameSlot component = transform.GetChild(i).GetComponent<InvestigationFrameSlot>();
			if (!(component == null) && component.Frame != null)
			{
				if (!flag)
				{
					flag = true;
					EventSystem.current.SetSelectedGameObject(component.gameObject);
				}
				else
				{
					component.Deselect();
				}
			}
		}
		if (EventSystem.current.currentSelectedGameObject == null && transform == CrimeSequenceList)
		{
			EventSystem.current.SetSelectedGameObject(transform.GetChild(0).gameObject);
		}
	}
}
