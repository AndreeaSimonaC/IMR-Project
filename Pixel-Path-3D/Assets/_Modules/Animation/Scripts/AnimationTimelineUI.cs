using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AnimationTimelineUI : MonoBehaviour
{
    [Header("Logic")]
    [SerializeField] private AnimationManager manager;

    [Header("Texts")]
    [SerializeField] private TMP_Text timelineTimeText;
    [SerializeField] private TMP_Text durationText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text loopText;

    [Header("Clips List")]
    [SerializeField] private Transform clipsListRoot;
    [SerializeField] private AnimationClipItemUI clipItemPrefab;
    [SerializeField] private Transform clipStartPoint;
    [SerializeField] private int visibleClips = 3;
    [SerializeField] private Vector3 clipStepLocal = new Vector3(0f, -0.12f, 0f);

    [Header("Timeline Track")]
    [SerializeField] private Transform markerRoot;
    [SerializeField] private Transform markerPrefab;
    [SerializeField] private Transform barStart;
    [SerializeField] private Transform barEnd;
    [SerializeField] private Transform playheadRoot;

    [Header("Settings Indicators (Optional)")]
    [SerializeField] private GameObject stepSelected;
    [SerializeField] private GameObject linearSelected;
    [SerializeField] private GameObject smoothSelected;
    [SerializeField] private GameObject loopOnIndicator;
    [SerializeField] private GameObject loopOffIndicator;
    [SerializeField] private GameObject stepDefault;
    [SerializeField] private GameObject linearDefault;
    [SerializeField] private GameObject smoothDefault;
    private readonly List<AnimationClipItemUI> clipInstances = new();
    private readonly List<Transform> markerInstances = new();
    private int clipPage;
    private int lastClipCount = -1;
    private int lastMarkerSignature;
    private string lastClipId;
    private bool markersInitialized;
    private Vector3 playheadOffset;
    private void Awake()
    {
        if (playheadRoot == null || barStart == null || barEnd == null) return;
        playheadOffset = playheadRoot.position - barStart.position;
    }
    private void OnEnable()
    {
        if (manager != null) manager.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (manager != null) manager.Changed -= Refresh;
    }

    public void NextClipsPage()
    {
        if (manager == null) return;
        int pageSize = Mathf.Max(1, visibleClips);
        int maxPage = Mathf.Max(0, (manager.Clips.Count - 1) / pageSize);

        clipPage = Mathf.Min(clipPage + 1, maxPage);
        RebuildClips();
    }

    public void PreviousClipsPage()
    {
        clipPage = Mathf.Max(0, clipPage - 1);
        RebuildClips();
    }

    public void Refresh()
    {
        if (manager == null) return;

        AnimationClipData clip = manager.CurrentClip;
        string clipId = clip?.clipId;

        if (timelineTimeText != null) timelineTimeText.text = clip == null ? "0.00s / 0.00s" : $"{manager.CurrentTime:0.00}s / {clip.duration:0.00}s";
        if (durationText != null) durationText.text = clip == null ? "--" : $"{clip.duration:0.00}s";
        if (speedText != null) speedText.text = clip == null ? "--" : $"{clip.playbackSpeed:0.##}x";
        if (loopText != null) loopText.text = clip != null && clip.loop ? "ON" : "OFF";
        if (manager.Clips.Count != lastClipCount)
        {
            RebuildClips();
            lastClipCount = manager.Clips.Count;
        }

        bool clipChanged = clipId != lastClipId;
        int signature = GetMarkerSignature(clip);

        if (!markersInitialized || clipChanged || signature != lastMarkerSignature)
        {
            RebuildMarkers();
            lastMarkerSignature = signature;
            markersInitialized = true;
        }

        lastClipId = clipId;

        UpdatePlayhead();
        UpdateSettingsIndicators();
    }

    private void RebuildClips()
    {
        foreach (AnimationClipItemUI item in clipInstances)
        {
            if (item != null)
            {
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
        }

        clipInstances.Clear();

        if (manager == null || clipsListRoot == null || clipItemPrefab == null) return;

        int pageSize = Mathf.Max(1, visibleClips);
        int total = manager.Clips.Count;
        int maxPage = Mathf.Max(0, (total - 1) / pageSize);

        clipPage = Mathf.Clamp(clipPage, 0, maxPage);

        int start = clipPage * pageSize;
        int end = Mathf.Min(start + pageSize, total);

        for (int i = start; i < end; i++)
        {
            AnimationClipItemUI item = Instantiate(clipItemPrefab, clipsListRoot, false);
            int slot = i - start;

            if (clipStartPoint != null)
            {
                item.transform.localPosition = clipStartPoint.localPosition + clipStepLocal * slot;
                item.transform.localRotation = clipStartPoint.localRotation;
                item.transform.localScale = clipStartPoint.localScale;
            }
            else
            {
                item.transform.localPosition = clipStepLocal * slot;
            }

            item.gameObject.SetActive(true);
            AnimationClipData clip = manager.Clips[i];
            item.Setup(manager, clip, manager.CurrentClip?.clipId == clip.clipId);

            clipInstances.Add(item);
        }
    }

    private int GetMarkerSignature(AnimationClipData clip)
    {
        if (clip == null) return 0;

        unchecked
        {
            int hash = 17;
            hash = hash * 31 + clip.duration.GetHashCode();
            if (clip.keyframes == null) return hash;
            hash = hash * 31 + clip.keyframes.Count;
            foreach (AnimationKeyframeData frame in clip.keyframes)
            {
                if (frame != null) hash = hash * 31 + frame.time.GetHashCode();
            }
            return hash;
        }
    }

    private void RebuildMarkers()
    {
        foreach (Transform marker in markerInstances)
        {
            if (marker != null)
            {
                marker.gameObject.SetActive(false);
                Destroy(marker.gameObject);
            }
        }

        markerInstances.Clear();

        AnimationClipData clip = manager?.CurrentClip;

        if (clip == null || clip.keyframes == null || markerPrefab == null || markerRoot == null || barStart == null || barEnd == null) return;

        foreach (AnimationKeyframeData frame in clip.keyframes)
        {
            if (frame == null) continue;

            Transform marker = Instantiate(markerPrefab, markerRoot, false);
            marker.gameObject.SetActive(true);

            float normalizedTime = Mathf.Clamp01(frame.time / Mathf.Max(0.01f, clip.duration));

            marker.position = Vector3.Lerp(barStart.position, barEnd.position, normalizedTime);
            AnimationKeyframeMarkerUI markerUI = marker.GetComponent<AnimationKeyframeMarkerUI>();

            if (markerUI != null)
            {
                markerUI.Setup(manager, frame);
                Debug.Log($"[TimelineUI] Marker created at {frame.time:0.00}s | XR script OK", marker);
            }
            else
            {
                Debug.LogError("[TimelineUI] Missing AnimationKeyframeMarkerUI!", marker);
            }

            markerInstances.Add(marker);
        }
    }

    private void UpdatePlayhead()
    {
        if (playheadRoot == null || barStart == null || barEnd == null) return;

        AnimationClipData clip = manager.CurrentClip;
        if (clip == null) return;

        float normalizedTime = Mathf.Clamp01(manager.CurrentTime / Mathf.Max(0.01f, clip.duration));
        playheadRoot.position = Vector3.Lerp(barStart.position, barEnd.position, normalizedTime) + playheadOffset;
    }

    private void UpdateSettingsIndicators()
    {
        AnimationClipData clip = manager.CurrentClip;

        bool step = clip != null && clip.interpolation == AnimationInterpolation.Step;
        bool linear = clip != null && clip.interpolation == AnimationInterpolation.Linear;
        bool smooth = clip != null && clip.interpolation == AnimationInterpolation.Smooth;

        if (stepSelected != null) stepSelected.SetActive(step);
        if (linearSelected != null) linearSelected.SetActive(linear);
        if (smoothSelected != null) smoothSelected.SetActive(smooth);

        if (stepDefault != null) stepDefault.SetActive(!step);
        if (linearDefault != null) linearDefault.SetActive(!linear);
        if (smoothDefault != null) smoothDefault.SetActive(!smooth);

        if (loopOnIndicator != null) loopOnIndicator.SetActive(clip != null && clip.loop);
        if (loopOffIndicator != null) loopOffIndicator.SetActive(clip == null || !clip.loop);
    }
}