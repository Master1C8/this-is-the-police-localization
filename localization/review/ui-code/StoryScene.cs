using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StoryScene : MonoBehaviour
{
	private const float SoundFadeOutDuration = 1f;

	private const float skipLineSpeed = 30f;

	[SerializeField]
	private string SceneId;

	[SerializeField]
	private float StartupDelay;

	[SerializeField]
	private AudioSource Sound;

	[SerializeField]
	private StoryFrame[] Frames;

	[SerializeField]
	private StoryTextField[] TextFields;

	private bool isPaused = true;

	private bool stopped;

	private float delay;

	private bool playedSound;

	private float time;

	private bool wasNotNormalizedTime;

	private float nextSkipTime;

	private int index = -1;

	private StorySceneData currentItem;

	private bool skippedToChoice;

	private List<StorySceneData> items;

	private int choiceItemIndex = -1;

	private StoryFrame choiceFrame;

	private int frameIndex = -1;

	public bool IsFinished => stopped;

	public int ChoiceResult { get; private set; }

	public bool IsShowingChoice { get; private set; }

	public void Play()
	{
		isPaused = false;
		time = 0f;
		delay = 0f;
		index = -1;
		frameIndex = -1;
		currentItem = null;
		IsShowingChoice = false;
		if (Sound.clip == null)
		{
			Debug.LogError("No sound is set for " + SceneId);
		}
		Sound.volume = 1f;
	}

	public void Pause()
	{
		isPaused = true;
		Sound.Pause();
		Time.timeScale = 0f;
	}

	public void Resume()
	{
		isPaused = false;
		Sound.UnPause();
		Time.timeScale = 1f;
	}

	public void Stop(Action callback)
	{
		StartCoroutine(StopCoroutine(callback));
	}

	public void SkipLine()
	{
		if (nextSkipTime >= time)
		{
			return;
		}
		for (int i = index + 1; i < items.Count; i++)
		{
			StorySceneData storySceneData = items[i];
			if (!storySceneData.IsNewFrame)
			{
				nextSkipTime = storySceneData.StartTime;
				return;
			}
		}
		nextSkipTime = Sound.clip.length - 0.01f;
	}

	private IEnumerator StopCoroutine(Action callback)
	{
		if (choiceFrame != null)
		{
			SkipToChoiceFrame();
			while (choiceFrame.ChoiceResult <= 0)
			{
				yield return 0;
			}
			yield return new WaitForSeconds(0.5f);
			ChoiceResult = choiceFrame.ChoiceResult;
		}
		float timer = 1f;
		while (timer > 0f)
		{
			timer -= Time.deltaTime;
			Sound.volume = timer / 1f;
			yield return 0;
		}
		Sound.Stop();
		stopped = true;
		callback();
	}

	private void Awake()
	{
		StoryTextField[] textFields = TextFields;
		foreach (StoryTextField storyTextField in textFields)
		{
			storyTextField.gameObject.SetActive(value: false);
		}
		StoryFrame[] frames = Frames;
		foreach (StoryFrame storyFrame in frames)
		{
			storyFrame.gameObject.SetActive(value: false);
		}
	}

	private void Update()
	{
		if (isPaused || stopped)
		{
			if (Time.timeScale > 1f)
			{
				Time.timeScale = 1f;
			}
			return;
		}
		delay += Time.deltaTime;
		if (delay < StartupDelay)
		{
			return;
		}
		if (!playedSound)
		{
			Sound.Play();
			playedSound = true;
		}
		if (Sound.clip.loadState == AudioDataLoadState.Loading)
		{
			return;
		}
		UpdateTime();
		if (!skippedToChoice)
		{
			PlayStory();
		}
		if (!Sound.isPlaying && items != null && index >= items.Count - 1 && (choiceFrame == null || choiceFrame.ChoiceResult > 0))
		{
			if (choiceFrame != null)
			{
				ChoiceResult = choiceFrame.ChoiceResult;
			}
			stopped = true;
		}
	}

	private void UpdateTime()
	{
		if (nextSkipTime > time)
		{
			Time.timeScale = 30f;
			time += Time.deltaTime;
			if (time >= nextSkipTime)
			{
				time = nextSkipTime;
				Sound.pitch = 1f;
				Time.timeScale = 1f;
			}
			else
			{
				Sound.pitch = 30f;
			}
			Sound.time = time;
			return;
		}
		time += Time.deltaTime;
		time = Mathf.Clamp(time, 0f, Sound.clip.length - 0.01f);
		Sound.pitch = Time.timeScale;
		if (Time.timeScale != 1f)
		{
			wasNotNormalizedTime = true;
			Sound.time = time;
		}
		else if (wasNotNormalizedTime)
		{
			wasNotNormalizedTime = false;
			Sound.time = time;
		}
	}

	private void PlayStory()
	{
		InitializeData();
		HideCurrentTextIfExpired();
		while (index < items.Count - 1 && items[index + 1].StartTime <= time)
		{
			ShowNextItem();
			HideCurrentTextIfExpired();
		}
	}

	private void HideCurrentTextIfExpired()
	{
		if (currentItem != null && !(currentItem.EndTime <= 0f) && currentItem.EndTime <= time)
		{
			HideIfText(currentItem);
		}
	}

	private void SkipToChoiceFrame()
	{
		skippedToChoice = true;
		StoryTextField[] textFields = TextFields;
		foreach (StoryTextField storyTextField in textFields)
		{
			storyTextField.Hide();
		}
		for (int j = 0; j < Frames.Length; j++)
		{
			StoryFrame storyFrame = Frames[j];
			if (storyFrame.HasChoice)
			{
				storyFrame.Show();
				IsShowingChoice = true;
			}
			else
			{
				storyFrame.Hide();
			}
		}
		StorySceneData storySceneData = items[choiceItemIndex];
		time = storySceneData.StartTime;
		Sound.time = storySceneData.StartTime;
	}

	private void InitializeData()
	{
		if (items != null)
		{
			return;
		}
		items = StorySceneDatabase.Instance.GetSceneData(SceneId);
		int num = 0;
		for (int i = 0; i < items.Count; i++)
		{
			if (num >= Frames.Length)
			{
				break;
			}
			StorySceneData storySceneData = items[i];
			if (storySceneData.IsNewFrame)
			{
				StoryFrame storyFrame = Frames[num];
				if (storyFrame.HasChoice)
				{
					choiceItemIndex = i;
					choiceFrame = storyFrame;
					break;
				}
				num++;
			}
		}
	}

	private void ShowNextItem()
	{
		index++;
		if (index >= items.Count)
		{
			return;
		}
		StorySceneData storySceneData = currentItem;
		currentItem = items[index];
		if (currentItem.IsNewFrame)
		{
			HideIfText(storySceneData);
			frameIndex++;
			Frames[frameIndex].Show(GetFrameVisibleDuration(currentItem), items[index].Animation, GetFrameDuration(index));
			if (Frames[frameIndex].HasChoice)
			{
				IsShowingChoice = true;
			}
		}
		else
		{
			if (storySceneData != null && !storySceneData.IsNewFrame && storySceneData.BubbleIndex != currentItem.BubbleIndex)
			{
				TextFields[storySceneData.BubbleIndex - 1].Hide();
			}
			TextFields[currentItem.BubbleIndex - 1].Show(TextDatabase.GetLocalizedText(currentItem.Id + "_TEXT"));
		}
	}

	private void HideIfText(StorySceneData data)
	{
		if (data != null && !data.IsNewFrame)
		{
			TextFields[data.BubbleIndex - 1].Hide();
		}
	}

	private float GetFrameVisibleDuration(StorySceneData current)
	{
		if (current.EndTime > 0f)
		{
			return current.EndTime - time;
		}
		return 0f;
	}

	private float GetFrameDuration(int index)
	{
		float num = time;
		for (int i = index + 1; i < items.Count; i++)
		{
			if (items[i].IsNewFrame)
			{
				return items[i].StartTime - num;
			}
		}
		if (items[index].EndTime > 0f)
		{
			return items[index].EndTime - items[index].StartTime;
		}
		return Sound.clip.length - num;
	}
}
