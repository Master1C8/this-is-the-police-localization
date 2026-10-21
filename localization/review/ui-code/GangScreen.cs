using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GangScreen : BaseWindowSingleton<GangScreen>
{
	private const float frameWidth = 105f;

	private const float frameHeight = 125f;

	private const float spacingH = 65f;

	private const float spacingV = 30f;

	private const float minRandH = -30f;

	private const float maxRandH = 30f;

	private const float minRandV = -15f;

	private const float maxRandV = 15f;

	private const float wireLength = 100f;

	[SerializeField]
	private TextMeshProUGUI GangName;

	[SerializeField]
	private TextMeshProUGUI GangReward;

	[SerializeField]
	private GangFrame FrameTemplate;

	[SerializeField]
	private Transform FramesRoot;

	[SerializeField]
	private GameObject WireTemplate;

	[SerializeField]
	private Transform WiresRoot;

	[SerializeField]
	private GameObject InvestigationClosedObject;

	[SerializeField]
	private GameObject GangEliminatedObject;

	private UIGroupNavigation framesNavigation;

	[NonSerialized]
	private Gang gang;

	private Canvas canvas;

	private bool initializing;

	private int numLevels = 5;

	private List<List<GangFrame>> frames = new List<List<GangFrame>>();

	private List<GangFrame> realFrames = new List<GangFrame>();

	private List<List<GameObject>> wires = new List<List<GameObject>>();

	public Gang Gang => gang;

	protected override void Awake()
	{
		base.Awake();
		framesNavigation = FramesRoot.GetComponent<UIGroupNavigation>();
	}

	public void Show(Gang gang)
	{
		this.gang = gang;
		canvas = GetComponentInParent<Canvas>();
		Open();
		StartCoroutine(Initialize());
	}

	public void ChooseFrame(int memberIndex)
	{
		Button component = realFrames[memberIndex].GetComponent<Button>();
		component.OnPointerClick(new PointerEventData(EventSystem.current));
	}

	public Transform GetLeaderTransform()
	{
		return realFrames[0].GetRoot();
	}

	public void ShowPreviousGang()
	{
		if (initializing)
		{
			return;
		}
		for (int i = 0; i < GameManager.State.Gangs.Count; i++)
		{
			if (!(GameManager.State.Gangs[i].Id == this.gang.Id))
			{
				continue;
			}
			for (int num = i - 1; num >= 0; num--)
			{
				Gang gang = GameManager.State.Gangs[num];
				if (!gang.IsClosed)
				{
					this.gang = gang;
					StartCoroutine(Initialize());
					return;
				}
			}
		}
	}

	public void ShowNextGang()
	{
		if (initializing)
		{
			return;
		}
		for (int i = 0; i < GameManager.State.Gangs.Count; i++)
		{
			if (!(GameManager.State.Gangs[i].Id == this.gang.Id))
			{
				continue;
			}
			for (int j = i + 1; j < GameManager.State.Gangs.Count; j++)
			{
				Gang gang = GameManager.State.Gangs[j];
				if (!gang.IsClosed)
				{
					this.gang = gang;
					StartCoroutine(Initialize());
					return;
				}
			}
		}
	}

	public void OnMemberArrested(GangMember member)
	{
		gang.Close();
		DisableAllFrames();
		GameManager.State.Jack.Earn(member.ArrestReward);
		if (member.IsLeader)
		{
			StartCoroutine(DropFrames(member));
		}
		else
		{
			StartCoroutine(ShowArrestRewardWindow(member));
		}
		if (BaseWindowSingleton<InvestigationsWindow>.Instance.IsOpen)
		{
			BaseWindowSingleton<InvestigationsWindow>.Instance.UpdateGangs();
		}
	}

	protected override void OnOpen()
	{
		if ((gang.Id == GangDatabase.Instance.VargasGangId || gang.Id == GangDatabase.Instance.SandsGangId) && !GameManager.State.Mafia.ShownInvestigationWarning)
		{
			GameManager.State.Mafia.ShownInvestigationWarning = true;
			BaseWindowSingleton<DeputyGenericTutorialWindow>.Instance.Show(TextDatabase.GetLocalizedText("MafiaInvestigationWarning"), showDarkScreen: true, null);
		}
	}

	protected override void OnClose()
	{
		initializing = false;
	}

	private void DisableAllFrames()
	{
		framesNavigation.Deactivate();
		for (int num = numLevels - 1; num >= 0; num--)
		{
			for (int i = 0; i < num + 1; i++)
			{
				frames[num][i].Disable();
			}
		}
	}

	private IEnumerator DropFrames(GangMember member)
	{
		for (int r = numLevels - 1; r >= 0; r--)
		{
			for (int c = 0; c < r + 1; c++)
			{
				frames[r][c].GetComponent<Animator>().SetTrigger("Drop");
				yield return new WaitForSeconds(UnityEngine.Random.Range(0.05f, 0.2f));
			}
		}
		yield return new WaitForSeconds(1f);
		if (!gang.IsEliminated)
		{
			yield break;
		}
		bool showingWindow = true;
		GangEliminatedObject.SetActive(value: true);
		GangMember member2 = default(GangMember);
		BaseWindowSingleton<GangEliminatedWindow>.Instance.Show(member.Gang, delegate
		{
			BaseWindowSingleton<GangMemberArrestRewardWindow>.Instance.Show(member2, delegate
			{
				showingWindow = false;
			});
		});
		yield return new WaitWhile(() => showingWindow);
		yield return new WaitForSeconds(0.5f);
		Close();
	}

	private IEnumerator ShowArrestRewardWindow(GangMember member)
	{
		InvestigationClosedObject.SetActive(value: true);
		yield return new WaitForSeconds(1f);
		BaseWindowSingleton<GangMemberArrestRewardWindow>.Instance.Show(member, Close);
	}

	private IEnumerator Initialize()
	{
		if (initializing)
		{
			yield break;
		}
		initializing = true;
		ClearAll();
		GangName.text = gang.Name;
		GangReward.text = TextFormatter.Money(gang.Reward);
		numLevels = gang.Members.Count;
		GangEliminatedObject.SetActive(value: false);
		GenerateFrames();
		GenerateWires();
		yield return new WaitForSeconds(0.5f);
		if (gang.IsClosed)
		{
			if (gang.IsEliminated)
			{
				GangEliminatedObject.SetActive(value: true);
			}
			else
			{
				InvestigationClosedObject.SetActive(value: true);
				yield return new WaitForSeconds(2f);
				Close();
			}
		}
		else
		{
			framesNavigation.Activate(autoActivate: true);
			framesNavigation.SelectLastItem();
		}
		initializing = false;
	}

	private void GenerateFrames()
	{
		float num = (float)numLevels * 125f + (float)(numLevels - 1) * 30f;
		float num2 = num * 0.5f - 62.5f;
		int num3 = 0;
		for (int i = 0; i < numLevels; i++)
		{
			frames.Add(new List<GangFrame>());
			int num4 = i + 1;
			float num5 = (float)num4 * 105f + (float)(num4 - 1) * 65f;
			float num6 = 52.5f - num5 * 0.5f;
			for (int j = 0; j < num4; j++)
			{
				float num7 = UnityEngine.Random.Range(-30f, 30f);
				num6 += num7;
				GangMember member = ((j != num3) ? new GangMember() : gang.Members[i]);
				GangFrame item = AddFrame(num6, num2 + UnityEngine.Random.Range(-15f, 15f), member);
				frames[i].Add(item);
				num6 += 170f;
				if (j == num3)
				{
					realFrames.Add(item);
				}
			}
			num2 -= 155f;
			num3 += UnityEngine.Random.Range(0, 2);
		}
		FramesRoot.GetComponent<UIGroupNavigation>().ForceFixNavigation();
	}

	private void GenerateWires()
	{
		for (int i = 0; i < numLevels - 1; i++)
		{
			wires.Add(new List<GameObject>());
			for (int j = 0; j < i + 1; j++)
			{
				GameObject item = CreateWire(frames[i][j].BottomPinPosition, frames[i + 1][j].TopPinPosition);
				wires[i].Add(item);
				GameObject item2 = CreateWire(frames[i][j].BottomPinPosition, frames[i + 1][j + 1].TopPinPosition);
				wires[i].Add(item2);
			}
		}
	}

	protected override void Update()
	{
		base.Update();
		UpdateWires();
	}

	private void UpdateWires()
	{
		if (wires.Count == 0)
		{
			return;
		}
		for (int i = 0; i < numLevels - 1; i++)
		{
			for (int j = 0; j < i + 1; j++)
			{
				GameObject wire = wires[i][j * 2];
				SetupWire(wire, frames[i][j].BottomPinPosition, frames[i + 1][j].TopPinPosition);
				GameObject wire2 = wires[i][j * 2 + 1];
				SetupWire(wire2, frames[i][j].BottomPinPosition, frames[i + 1][j + 1].TopPinPosition);
			}
		}
	}

	private GangFrame AddFrame(float x, float y, GangMember member)
	{
		GangFrame gangFrame = UnityEngine.Object.Instantiate(FrameTemplate);
		gangFrame.Initialize(member);
		gangFrame.transform.SetParent(FramesRoot);
		gangFrame.transform.localScale = new Vector3(1f, 1f, 1f);
		if (member.IsLeader)
		{
			y += 30f;
		}
		gangFrame.GetComponent<RectTransform>().anchoredPosition = new Vector3(x, y, 0f);
		return gangFrame;
	}

	private GameObject CreateWire(Vector3 start, Vector3 end)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(WireTemplate.gameObject);
		gameObject.transform.SetParent(WiresRoot);
		SetupWire(gameObject, start, end);
		return gameObject;
	}

	private void SetupWire(GameObject wire, Vector3 start, Vector3 end)
	{
		float num = 1f / canvas.transform.localScale.x;
		wire.transform.position = start;
		wire.transform.LookAt(end);
		float num2 = Vector3.Distance(start, end);
		float z = num / 100f * num2;
		wire.transform.localScale = new Vector3(1f, 1f, z);
	}

	private void ClearAll()
	{
		foreach (Transform item in FramesRoot)
		{
			item.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(item.gameObject);
		}
		frames.Clear();
		realFrames.Clear();
		foreach (Transform item2 in WiresRoot)
		{
			item2.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(item2.gameObject);
		}
		wires.Clear();
		InvestigationClosedObject.SetActive(value: false);
		GangEliminatedObject.SetActive(value: false);
	}
}
