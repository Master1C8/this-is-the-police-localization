using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SerialKillerInvestigationScreen : BaseWindowSingleton<SerialKillerInvestigationScreen>
{
	[Space(20f)]
	[SerializeField]
	private TextMeshProUGUI[] Witnesses;

	[SerializeField]
	private TextMeshProUGUI ClueText;

	[SerializeField]
	private Toggle FirstClueOption;

	[Space(20f)]
	[SerializeField]
	private SerialKillerFrame FrameTemplate;

	[SerializeField]
	private Transform CrimeSequenceList;

	[SerializeField]
	private Transform FramesGrid;

	[SerializeField]
	private SerialKillerSequenceSolvedWindow SolvedWindow;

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

	private int currentGroup;

	private bool initialized;

	private bool changingList;

	public override void Open()
	{
		base.Open();
		StartCoroutine(Initialize());
		currentGroup = 0;
	}

	public void SelectedClueChanged(int index)
	{
		ClueText.text = GameManager.State.SerialKiller.ExpertMessages[index];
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

	public void SendFrameToOtherList(SerialKillerFrameSlot slot, bool updateSelection)
	{
		StartCoroutine(ChangeListCoroutine(slot, updateSelection));
	}

	public void UpdateNavigationGroups()
	{
		StartCoroutine(UpdateNavigationGroupsInternal());
	}

	protected override void Update()
	{
		base.Update();
		if (initialized && !GameManager.State.SerialKiller.SuspectFound)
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
				SerialKillerFrameSlot component = CrimeSequenceList.GetChild(i).GetComponent<SerialKillerFrameSlot>();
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
		SerialKillerEvent serialKiller = GameManager.State.SerialKiller;
		for (int i = 0; i < CrimeSequenceList.childCount; i++)
		{
			SerialKillerFrameSlot component = CrimeSequenceList.GetChild(i).GetComponent<SerialKillerFrameSlot>();
			if (component.Frame == null)
			{
				return;
			}
			SerialKillerMurder murder = component.Frame.Murder;
			if (murder.SelectedFrameIndex != murder.RightFrameIndex || murder.FrameOrderInSequence != i + 1)
			{
				return;
			}
		}
		serialKiller.SuspectFound = true;
		SolvedWindow.Show(delegate
		{
			Close();
			BaseWindowSingleton<InvestigationsWindow>.Instance.Close();
			string localizedText = TextDatabase.GetLocalizedText("SerialKillerSolvedTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("SerialKillerSolvedMessage");
			string localizedText3 = TextDatabase.GetLocalizedText("Deputy");
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, localizedText3, localizedText2, "SerialKiller/DeputyMessage", null, saveTobacklog: false, null);
		});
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

	private IEnumerator Initialize()
	{
		SerialKillerEvent serialKiller = GameManager.State.SerialKiller;
		PutBackHint.SetActive(value: false);
		PutOnSequenceHint.SetActive(value: false);
		for (int i = 0; i < 5; i++)
		{
			string expertName = serialKiller.ExpertNames[i];
			Witnesses[i].text = expertName;
			Witnesses[i].transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(expertName));
		}
		FirstClueOption.isOn = true;
		ClueText.text = serialKiller.ExpertMessages[0];
		ClearSlots();
		int slotIndex = 0;
		for (int j = 0; j < serialKiller.Murders.Count; j++)
		{
			yield return new WaitForSeconds(0.3f);
			CreateFrame(serialKiller.Murders[j], FramesGrid.GetChild(slotIndex).GetComponent<SerialKillerFrameSlot>());
			slotIndex++;
		}
		ActivateCurrentGroup();
		initialized = true;
	}

	private void ClearSlots()
	{
		SerialKillerFrameSlot[] componentsInChildren = CrimeSequenceList.GetComponentsInChildren<SerialKillerFrameSlot>();
		foreach (SerialKillerFrameSlot serialKillerFrameSlot in componentsInChildren)
		{
			SerialKillerFrame serialKillerFrame = serialKillerFrameSlot.ClearSlot();
			if (serialKillerFrame != null)
			{
				Object.Destroy(serialKillerFrame.gameObject);
			}
		}
		foreach (Transform item in FramesGrid.transform)
		{
			SerialKillerFrameSlot component = item.GetComponent<SerialKillerFrameSlot>();
			if (component != null)
			{
				SerialKillerFrame serialKillerFrame2 = component.ClearSlot();
				if (serialKillerFrame2 != null)
				{
					Object.Destroy(serialKillerFrame2.gameObject);
				}
			}
		}
	}

	private void CreateFrame(SerialKillerMurder murder, SerialKillerFrameSlot slot)
	{
		SerialKillerFrame component = Object.Instantiate(FrameTemplate.gameObject).GetComponent<SerialKillerFrame>();
		component.InitializeFrame(murder, murder.SelectedFrameIndex, canBeMoved: true, newAnimation: true, canBeZoomedIn: true);
		slot.PutFrameOnThisSlot(component);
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
		for (int i = 1; i < CrimeSequenceList.childCount - 1; i++)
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

	private IEnumerator ChangeListCoroutine(SerialKillerFrameSlot slot, bool updateSelection)
	{
		if (changingList)
		{
			yield break;
		}
		changingList = true;
		if (slot.transform.parent == FramesGrid)
		{
			for (int i = 0; i < CrimeSequenceList.childCount; i++)
			{
				SerialKillerFrameSlot seqSlot = CrimeSequenceList.GetChild(i).GetComponent<SerialKillerFrameSlot>();
				if (seqSlot.Frame == null)
				{
					SerialKillerFrame frame = slot.ClearSlot();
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
				SerialKillerFrameSlot gridSlot = FramesGrid.GetChild(j).GetComponent<SerialKillerFrameSlot>();
				if (gridSlot.Frame == null)
				{
					SerialKillerFrame frame2 = slot.ClearSlot();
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
		changingList = false;
	}

	private void UpdateCurrentGridSelection()
	{
		if (!base.HasFocus)
		{
			return;
		}
		Transform transform = Groups[currentGroup].transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			SerialKillerFrameSlot component = transform.GetChild(i).GetComponent<SerialKillerFrameSlot>();
			if (component != null && component.Frame != null)
			{
				EventSystem.current.SetSelectedGameObject(component.gameObject);
				break;
			}
		}
	}
}
