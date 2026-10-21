using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CrimeReportWindow : BaseWindowSingleton<CrimeReportWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI SpecialReportText;

	[SerializeField]
	private Image CrimeImage;

	[SerializeField]
	private Image SnowOverlay;

	[SerializeField]
	private Image[] Images;

	[SerializeField]
	private Animator ImageListAnimator;

	[SerializeField]
	[Space(20f)]
	private Sprite OffenderCaughtSprite;

	[SerializeField]
	private Sprite OffenderEscapedDaySprite;

	[SerializeField]
	private Sprite OffenderEscapedNightSprite;

	[SerializeField]
	private Sprite CopDeadSprite;

	[SerializeField]
	private Sprite CivilianDeadSprite;

	[SerializeField]
	private Sprite FalseAlarmSprite;

	[SerializeField]
	private Sprite WrongPlaceSprite;

	[SerializeField]
	[Space(20f)]
	private Transform ReportListRoot;

	[SerializeField]
	private CrimeReportItem ReportItemTemplate;

	[SerializeField]
	private Transform ResourcesListRoot;

	[SerializeField]
	private GameObject EmployeeCardTemplate;

	[SerializeField]
	private GameObject SwatCardTemplate;

	[SerializeField]
	private GameObject PaddyWagonCardTemplate;

	[SerializeField]
	private AudioSource EscapeSound;

	[SerializeField]
	private AudioSource DeathSound;

	[SerializeField]
	private AudioSource ArrestSound;

	[SerializeField]
	private AudioSource FalseAlarmSound;

	[SerializeField]
	private AudioSource ProfessionalityUpSound;

	[SerializeField]
	private AudioSource ProfessionalityDownSound;

	[SerializeField]
	private CrimeLootUI LootUI;

	[SerializeField]
	private TextMeshProUGUI CloseButtonText;

	[SerializeField]
	private GenericTutorialWindow TutorialWindow;

	private CrimeResult result;

	[NonSerialized]
	private Assignment assignment;

	[NonSerialized]
	private Crime crime;

	[NonSerialized]
	private InvestigationArrest arrest;

	private CrimeTrap crimeTrap;

	private InvestigationTrap investigationTrap;

	private bool allAnimationsDone;

	private bool shouldSkipAnimation;

	private bool shownTutorial;

	private bool showingTutorial;

	private static int[] ImageVariableHashes = new int[4]
	{
		Animator.StringToHash("Image1"),
		Animator.StringToHash("Image2"),
		Animator.StringToHash("Image3"),
		Animator.StringToHash("Image4")
	};

	private static int FillImageHash = Animator.StringToHash("Fill");

	private List<CrimeReportItem> reportItems = new List<CrimeReportItem>();

	private List<GameObject> cards = new List<GameObject>();

	private List<EmployeeCardReport> reportCards = new List<EmployeeCardReport>();

	private bool changeUp;

	private bool changeDown;

	public void ShowTest()
	{
		Open();
		result = new CrimeResult();
		result.FoundLoot = new Loot("LOOT_HEROIN");
		shouldSkipAnimation = false;
		StartCoroutine(InitializeTest());
	}

	public void Show(Crime crime)
	{
		this.crime = crime;
		assignment = crime;
		result = crime.Result;
		Open();
		shouldSkipAnimation = false;
		StartCoroutine(InitializeCrime());
	}

	public void Show(Investigation investigation)
	{
		assignment = investigation;
		Open();
		shouldSkipAnimation = false;
		InitializeInvestigation();
	}

	public void Show(InvestigationArrest arrest)
	{
		this.arrest = arrest;
		assignment = arrest;
		result = arrest.Result;
		Open();
		shouldSkipAnimation = false;
		StartCoroutine(InitializeArrest());
	}

	public void Show(CrimeTrap crimeTrap)
	{
		assignment = crimeTrap;
		this.crimeTrap = crimeTrap;
		Open();
		shouldSkipAnimation = false;
		StartCoroutine(InitializeTrap());
	}

	public void Show(InvestigationTrap investigationTrap)
	{
		assignment = investigationTrap;
		this.investigationTrap = investigationTrap;
		Open();
		shouldSkipAnimation = false;
		StartCoroutine(InitializeTrap());
	}

	public override void Close()
	{
		if (!allAnimationsDone)
		{
			shouldSkipAnimation = true;
		}
		else if (result != null && result.FoundLoot != null)
		{
			ImageListAnimator.SetBool(FillImageHash, value: true);
			LootUI.Show(result.FoundLoot, delegate
			{
				ContinueClosing();
			});
		}
		else
		{
			ContinueClosing();
		}
	}

	private void ContinueClosing()
	{
		base.Close();
		if (arrest != null && arrest.Investigation.CaseIsClosed && !arrest.IsWrongPlace && !arrest.Investigation.ShownResult)
		{
			InvestigationArrest localArrest = arrest;
			BaseWindowSingleton<CaseClosedWindow>.Instance.Show(localArrest.Investigation, delegate
			{
				localArrest.Investigation.LeadDetective.IsWorkingOnACase = false;
				localArrest.Investigation.RemoveAllNonLeadDetectives();
			});
		}
		result = null;
		crime = null;
		assignment = null;
		arrest = null;
	}

	private IEnumerator InitializeTrap()
	{
		allAnimationsDone = false;
		SetBasicInfo();
		AddResourceCards();
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		if (assignment != null)
		{
			if (assignment.AllocatedResources.Count == 1)
			{
				AddReportItem(TextDatabase.GetLocalizedText("DeadCopReportText"), isGood: false);
			}
			else
			{
				AddReportItem(TextDatabase.GetLocalizedText("DeadCopsReportText"), isGood: false);
			}
			Images[0].sprite = CopDeadSprite;
			ImageListAnimator.SetBool(ImageVariableHashes[0], value: true);
			SetCloseButton();
			allAnimationsDone = true;
		}
	}

	private IEnumerator InitializeCrime()
	{
		allAnimationsDone = false;
		SetBasicInfo();
		if (!crime.IsFalseAlarm)
		{
			AddResourceCards();
		}
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		if (crime == null)
		{
			yield break;
		}
		ShowTutorial();
		while (showingTutorial)
		{
			yield return 0;
		}
		if (crime.IsFalseAlarm)
		{
			AddReportItem(TextDatabase.GetLocalizedText("CrimeFalseAlarmTitle"), isGood: true);
			FalseAlarmSound.Play();
			Images[0].sprite = FalseAlarmSprite;
			ImageListAnimator.SetBool(ImageVariableHashes[0], value: true);
			SetCloseButton();
			allAnimationsDone = true;
			yield break;
		}
		int imageIndex = 0;
		if ((result.Result & CrimeResults.OffenderCaught) == CrimeResults.OffenderCaught)
		{
			AddReportItem(TextDatabase.GetLocalizedText("OffenderCaughtReportText"), isGood: true);
			ArrestSound.Play();
			Images[imageIndex].sprite = OffenderCaughtSprite;
		}
		else
		{
			AddReportItem(TextDatabase.GetLocalizedText("OffenderEscapedReportText"), isGood: false);
			EscapeSound.Play();
			if (GameManager.State.IsDay)
			{
				Images[imageIndex].sprite = OffenderEscapedDaySprite;
			}
			else
			{
				Images[imageIndex].sprite = OffenderEscapedNightSprite;
			}
		}
		ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
		imageIndex++;
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		if (crime == null)
		{
			yield break;
		}
		if (crime.Cops.Count > 0)
		{
			if (result.DeadCops.Count > 0)
			{
				DeathSound.Play();
				if (result.DeadCops.Count == 1)
				{
					AddReportItem(TextDatabase.GetLocalizedText("DeadCopReportText"), isGood: false);
				}
				else
				{
					AddReportItem(TextDatabase.GetLocalizedText("DeadCopsReportText"), isGood: false);
				}
				Images[imageIndex].sprite = CopDeadSprite;
				ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
				imageIndex++;
			}
			else if (crime.Cops.Count == 1)
			{
				AddReportItem(TextDatabase.GetLocalizedText("UnharmedCopReport"), isGood: true);
			}
			else
			{
				AddReportItem(TextDatabase.GetLocalizedText("UnharmedCopsReport"), isGood: true);
			}
		}
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		if (crime == null)
		{
			yield break;
		}
		if ((result.Result & CrimeResults.CiviliansUnharmed) != CrimeResults.CiviliansUnharmed)
		{
			DeathSound.Play();
			AddReportItem(TextDatabase.GetLocalizedText("DeadCivilianReportText"), isGood: false);
			Images[imageIndex].sprite = CivilianDeadSprite;
			ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
			imageIndex++;
		}
		else if (crime != null && crime.CivilianCanDie)
		{
			AddReportItem(TextDatabase.GetLocalizedText("UnharmedCivilianReportText"), isGood: true);
		}
		if (crime != null && crime.CivilianCanDie)
		{
			yield return StartCoroutine(WaitForSecondsOrSkip(1f));
			if (crime == null)
			{
				yield break;
			}
		}
		if (PlayProfessionalismAnimation())
		{
			yield return StartCoroutine(WaitForSecondsOrSkip(1f));
			if (crime == null)
			{
				yield break;
			}
		}
		Loot loot = crime.Result.FoundLoot;
		if (loot != null)
		{
			AddReportItem(TextDatabase.GetLocalizedText("LootFound") + " " + loot.Name, isGood: true);
			Images[imageIndex].sprite = loot.Image;
			ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
			imageIndex++;
		}
		SetCloseButton();
		allAnimationsDone = true;
	}

	private IEnumerator InitializeTest()
	{
		ClearAll();
		allAnimationsDone = false;
		ResourcesListRoot.gameObject.SetActive(value: true);
		int index = 0;
		foreach (Employee resource in GameManager.State.Employees.CurrentShift)
		{
			AddCopCard(resource);
			index++;
			if (index > 5)
			{
				break;
			}
		}
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		int imageIndex = 0;
		AddReportItem(TextDatabase.GetLocalizedText("OffenderCaughtReportText"), isGood: true);
		ArrestSound.Play();
		Images[imageIndex].sprite = OffenderCaughtSprite;
		ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
		imageIndex++;
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		DeathSound.Play();
		if (result.DeadCops.Count == 1)
		{
			AddReportItem(TextDatabase.GetLocalizedText("DeadCopReportText"), isGood: false);
		}
		else
		{
			AddReportItem(TextDatabase.GetLocalizedText("DeadCopsReportText"), isGood: false);
		}
		Images[imageIndex].sprite = CopDeadSprite;
		ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
		imageIndex++;
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		DeathSound.Play();
		AddReportItem(TextDatabase.GetLocalizedText("DeadCivilianReportText"), isGood: false);
		Images[imageIndex].sprite = CivilianDeadSprite;
		ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
		imageIndex++;
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		AddReportItem(TextDatabase.GetLocalizedText("LootFound") + " test", isGood: true);
		Images[imageIndex].sprite = LootDatabase.GetImage("LOOT_HEROIN");
		ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
		imageIndex++;
		allAnimationsDone = true;
		SetCloseButton();
	}

	private void SetCloseButton()
	{
		if (crime != null && crime.Result.FoundLoot != null)
		{
			CloseButtonText.text = TextDatabase.GetLocalizedText("Proceed");
		}
		else
		{
			CloseButtonText.text = TextDatabase.GetLocalizedText("Close");
		}
	}

	private void ShowTutorial()
	{
		if (GameSettings.Current.Tutorial.IsEnabled && GameManager.State.Day == 2 && !shownTutorial && !GameManager.State.IsSandbox)
		{
			shownTutorial = true;
			showingTutorial = true;
			TutorialWindow.Show(delegate
			{
				showingTutorial = false;
			});
		}
	}

	private IEnumerator WaitForSecondsOrSkip(float timeToWait)
	{
		while (!shouldSkipAnimation)
		{
			yield return 0;
			timeToWait -= Time.deltaTime;
			if (timeToWait <= 0f)
			{
				break;
			}
		}
	}

	private IEnumerator InitializeArrest()
	{
		allAnimationsDone = false;
		SetBasicInfo();
		if (!arrest.IsWrongPlace)
		{
			AddResourceCards();
		}
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		if (arrest == null)
		{
			yield break;
		}
		if (arrest.IsWrongPlace)
		{
			AddReportItem(TextDatabase.GetLocalizedText("ArrestWrongPlaceTitle"), isGood: false);
			Images[0].sprite = WrongPlaceSprite;
			ImageListAnimator.SetBool(ImageVariableHashes[0], value: true);
			allAnimationsDone = true;
			SetCloseButton();
			yield break;
		}
		int imageIndex = 0;
		if ((result.Result & CrimeResults.OffenderCaught) == CrimeResults.OffenderCaught)
		{
			AddReportItem(TextDatabase.GetLocalizedText("OffenderCaughtReportText"), isGood: true);
			Images[imageIndex].sprite = OffenderCaughtSprite;
		}
		else
		{
			AddReportItem(TextDatabase.GetLocalizedText("OffenderEscapedReportText"), isGood: false);
			if (GameManager.State.IsDay)
			{
				Images[imageIndex].sprite = OffenderEscapedDaySprite;
			}
			else
			{
				Images[imageIndex].sprite = OffenderEscapedNightSprite;
			}
		}
		ImageListAnimator.SetBool(ImageVariableHashes[imageIndex], value: true);
		imageIndex++;
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		if (arrest != null)
		{
			PlayProfessionalismAnimation();
			allAnimationsDone = true;
			SetCloseButton();
		}
	}

	private void InitializeInvestigation()
	{
		allAnimationsDone = true;
		SetBasicInfo();
		SetCloseButton();
		AddReportItem(TextDatabase.GetLocalizedText("InvestigationNoDetectives"), isGood: false);
	}

	private void SetBasicInfo()
	{
		ClearAll();
		Title.text = assignment.Title + ": " + assignment.Location.Name;
		if (Title.text.Length > 30)
		{
			Title.text = assignment.Title;
		}
		SetImage();
		if (result != null && !string.IsNullOrEmpty(result.SpecialReport))
		{
			SpecialReportText.gameObject.SetActive(value: true);
			SpecialReportText.text = result.SpecialReport;
		}
		CloseButtonText.text = TextDatabase.GetLocalizedText("Skip");
	}

	private void SetImage()
	{
		if (SnowOverlay != null)
		{
			SnowOverlay.gameObject.SetActive(value: false);
		}
		if (arrest != null)
		{
			CrimeImage.sprite = arrest.Investigation.Image;
		}
		else if (assignment is StaticInvestigation)
		{
			CrimeImage.sprite = (assignment as StaticInvestigation).Image;
		}
		else if (crimeTrap != null)
		{
			CrimeImage.sprite = crimeTrap.Image;
			ShowSnow();
		}
		else if (investigationTrap != null)
		{
			CrimeImage.sprite = investigationTrap.Image;
			ShowSnow();
		}
		else
		{
			CrimeImage.sprite = assignment.Location.Image;
			ShowSnow();
		}
	}

	private void ShowSnow()
	{
		if (SnowOverlay != null && GameManager.State.IsSnowing)
		{
			SnowOverlay.gameObject.SetActive(value: true);
			SnowOverlay.sprite = LocationDatabase.GetRandomSnowOverlay();
		}
	}

	private void ClearAll()
	{
		ReportListRoot.parent.gameObject.SetActive(value: false);
		foreach (CrimeReportItem reportItem in reportItems)
		{
			UnityEngine.Object.Destroy(reportItem.gameObject);
		}
		reportItems.Clear();
		foreach (GameObject card in cards)
		{
			UnityEngine.Object.Destroy(card);
		}
		cards.Clear();
		ResourcesListRoot.gameObject.SetActive(value: false);
		reportCards.Clear();
		SpecialReportText.gameObject.SetActive(value: false);
		changeUp = (changeDown = false);
	}

	private void AddReportItem(string text, bool isGood)
	{
		ReportListRoot.parent.gameObject.SetActive(value: true);
		CrimeReportItem component = UnityEngine.Object.Instantiate(ReportItemTemplate.gameObject).GetComponent<CrimeReportItem>();
		component.transform.SetParent(ReportListRoot);
		component.transform.localScale = new Vector3(1f, 1f, 1f);
		component.Initialize(text, isGood);
		component.Show();
		reportItems.Add(component);
	}

	private void AddResourceCards()
	{
		ResourcesListRoot.gameObject.SetActive(assignment.SuccessfullyArrived);
		if (!assignment.SuccessfullyArrived)
		{
			return;
		}
		foreach (Resource allocatedResource in assignment.AllocatedResources)
		{
			if (allocatedResource is Employee)
			{
				AddCopCard(allocatedResource as Employee);
			}
		}
		if (assignment.HasPaddyWagon)
		{
			AddPaddyWagonCard();
		}
		if (assignment.HasSwat)
		{
			AddSwatCard();
		}
	}

	private void AddCopCard(Employee cop)
	{
		EmployeeCard component = UnityEngine.Object.Instantiate(EmployeeCardTemplate).GetComponent<EmployeeCard>();
		component.transform.SetParent(ResourcesListRoot);
		component.transform.localScale = Vector3.one;
		component.Initialize(cop);
		cards.Add(component.gameObject);
		EmployeeCardReport component2 = component.GetComponent<EmployeeCardReport>();
		if (result != null && result.ProfessionalismChanges.TryGetValue(cop.Id, out var value))
		{
			component2.InitializeProfessionalism(value.Original, value.Change);
			if (value.Change > 0)
			{
				changeUp = true;
			}
			if (value.Change < 0)
			{
				changeUp = true;
			}
			reportCards.Add(component2);
		}
	}

	private void AddSwatCard()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(SwatCardTemplate);
		gameObject.transform.SetParent(ResourcesListRoot);
		gameObject.transform.localScale = Vector3.one;
		cards.Add(gameObject);
	}

	private void AddPaddyWagonCard()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(PaddyWagonCardTemplate);
		gameObject.transform.SetParent(ResourcesListRoot);
		gameObject.transform.localScale = Vector3.one;
		cards.Add(gameObject);
	}

	private bool PlayProfessionalismAnimation()
	{
		foreach (EmployeeCardReport reportCard in reportCards)
		{
			reportCard.PlayProfessionalismAnimation();
		}
		if (changeUp)
		{
			ProfessionalityUpSound.Play();
		}
		else if (changeDown)
		{
			ProfessionalityDownSound.Play();
		}
		return changeUp || changeDown;
	}
}
