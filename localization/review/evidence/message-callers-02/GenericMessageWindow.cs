using System;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GenericMessageWindow : BaseWindowSingleton<GenericMessageWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private Image Image;

	[SerializeField]
	private SVGImage VectorImage;

	[SerializeField]
	private TextMeshProUGUI From;

	[SerializeField]
	private GameObject FromOverlayObject;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI CloseButtonText;

	[SerializeField]
	private Transform ResourcesListRoot;

	[SerializeField]
	private GameObject ResourcesScrollObject;

	[SerializeField]
	private GameObject EmployeeCardTemplate;

	[SerializeField]
	private AudioSource EffectAudioSource;

	private Action callback;

	private string title;

	private string from;

	private string message;

	private string imagePath;

	private string audioPath;

	private List<Employee> employees = new List<Employee>();

	private List<GameObject> cards = new List<GameObject>();

	public int Show(string title, string from, string message, IEnumerable<string> ids, string imagePath, string audioPath, bool saveTobacklog, Action callback, string closeText = null)
	{
		return Show(title, from, message + GetSerializedIds(ids), imagePath, audioPath, saveTobacklog, callback, closeText);
	}

	public int Show(string title, string from, string message, string imagePath, string audioPath, bool saveTobacklog, Action callback, string closeText = null)
	{
		if (this.callback != null)
		{
			Action call = this.callback;
			this.callback = delegate
			{
				call();
				Show(title, from, message, imagePath, audioPath, saveTobacklog, callback);
			};
			return 0;
		}
		this.callback = callback;
		this.title = title;
		this.from = from;
		this.imagePath = imagePath;
		this.audioPath = audioPath;
		ProcessMessage(message);
		Open();
		Title.text = this.title;
		if (!string.IsNullOrEmpty(from))
		{
			FromOverlayObject.SetActive(value: true);
			From.text = this.from;
		}
		else
		{
			FromOverlayObject.SetActive(value: false);
		}
		Message.text = this.message;
		CloseButtonText.text = ((!string.IsNullOrEmpty(closeText)) ? closeText : TextDatabase.GetLocalizedText("Close"));
		this.message = message;
		SetImage(imagePath);
		if (!string.IsNullOrEmpty(audioPath))
		{
			Resources.Load<AudioClip>(audioPath).Play(EffectAudioSource);
		}
		AddCards();
		if (saveTobacklog)
		{
			return SaveTobacklogIfNeeded();
		}
		return 0;
	}

	private void SetImage(string imagePath)
	{
		Sprite sprite = Resources.Load<Sprite>(imagePath);
		if (sprite != null)
		{
			Image.sprite = sprite;
			Image.gameObject.SetActive(value: true);
			VectorImage.gameObject.SetActive(value: false);
		}
		else
		{
			VectorImage.vectorGraphics = Resources.Load<SVGAsset>(imagePath);
			Image.gameObject.SetActive(value: false);
			VectorImage.gameObject.SetActive(value: true);
		}
	}

	private static string GetSerializedIds(IEnumerable<string> ids)
	{
		string text = string.Empty;
		foreach (string id in ids)
		{
			text = text + "[" + id + "]";
		}
		return text;
	}

	private void ProcessMessage(string m)
	{
		message = m;
		employees.Clear();
		while (true)
		{
			int num = message.IndexOf('[');
			int num2 = message.IndexOf(']');
			if (num != -1 && num2 != -1)
			{
				string id = message.Substring(num + 1, num2 - num - 1);
				Employee employee = GameManager.State.Employees[id];
				if (employee == null)
				{
					employee = new Employee();
					employee.Initialize(id);
				}
				employees.Add(employee);
				message = message.Remove(num, num2 - num + 1).Trim();
				continue;
			}
			break;
		}
	}

	private void AddCards()
	{
		if (employees.Count == 0)
		{
			ResourcesScrollObject.SetActive(value: false);
			return;
		}
		ResourcesScrollObject.SetActive(value: true);
		foreach (Employee employee in employees)
		{
			AddCopCard(employee);
		}
	}

	private void AddCopCard(Employee cop)
	{
		EmployeeCard component = UnityEngine.Object.Instantiate(EmployeeCardTemplate).GetComponent<EmployeeCard>();
		component.transform.SetParent(ResourcesListRoot);
		component.transform.localScale = Vector3.one;
		component.Initialize(cop);
		cards.Add(component.gameObject);
	}

	protected override void OnClose()
	{
		foreach (GameObject card in cards)
		{
			UnityEngine.Object.Destroy(card);
		}
		cards.Clear();
		Action action = callback;
		if (action != null)
		{
			callback = null;
			action();
		}
	}

	private int SaveTobacklogIfNeeded()
	{
		BacklogMessage backlogMessage = new BacklogMessage();
		backlogMessage.Day = GameManager.State.Day;
		backlogMessage.Title = title;
		backlogMessage.Sender = from;
		backlogMessage.Text = message;
		backlogMessage.ImagePath = imagePath;
		backlogMessage.AudioPath = audioPath;
		return GameManager.State.Backlog.AddMessage(backlogMessage);
	}
}
