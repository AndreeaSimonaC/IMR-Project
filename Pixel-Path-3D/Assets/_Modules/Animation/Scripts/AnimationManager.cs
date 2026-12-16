using System;
using System.Collections.Generic;
using UnityEngine;

public class AnimationManager : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private List<AnimationTarget> targets = new();

    [Header("Animation Data")]
    [SerializeField] private AnimationProjectData project = new();

    public event Action Changed;

    public AnimationClipData CurrentClip { get; private set; }
    public float CurrentTime { get; private set; }
    public bool IsPlaying { get; private set; }
    public AnimationKeyframeData SelectedKeyframe { get; private set; }
    public IReadOnlyList<AnimationClipData> Clips => project.clips;

    private readonly Dictionary<AnimationTarget, AnimationObjectPose> initialPoses = new();
    private const float TimeTolerance = 0.0001f;
    private const float KeyframeStep = 0.1f;

    private void Awake()
    {
        EnsureProject();
        CurrentClip = project.FindClip(project.selectedClipId);
        if (CurrentClip == null && project.clips.Count > 0) CurrentClip = project.clips[0];
        project.selectedClipId = CurrentClip?.clipId;
        foreach (AnimationTarget target in targets) RememberInitialPose(target);
    }

    private void Update()
    {
        if (!IsPlaying || CurrentClip == null) return;

        float duration = Mathf.Max(0.25f, CurrentClip.duration);
        float speed = Mathf.Max(0.01f, CurrentClip.playbackSpeed);

        CurrentTime += Time.deltaTime * speed;

        if (CurrentTime >= duration)
        {
            if (CurrentClip.loop) CurrentTime %= duration;
            else
            {
                CurrentTime = duration;
                IsPlaying = false;
            }
        }

        ApplyAt(CurrentTime);
        Changed?.Invoke();
    }

    private void EnsureProject()
    {
        project ??= new AnimationProjectData();
        project.clips ??= new List<AnimationClipData>();
        project.clips.RemoveAll(c => c == null);

        foreach (AnimationClipData clip in project.clips)
        {
            clip.keyframes ??= new List<AnimationKeyframeData>();
            clip.SortKeyframes();
            clip.duration = Mathf.Clamp(clip.duration, 0.25f, 60f);
            clip.playbackSpeed = Mathf.Max(0.01f, clip.playbackSpeed);
        }
    }

    public void RegisterTarget(AnimationTarget target)
    {
        if (target == null || string.IsNullOrEmpty(target.ObjectId)) return;

        foreach (AnimationTarget existing in targets)
        {
            if (existing != null && existing != target && existing.ObjectId == target.ObjectId)
            {
                Debug.LogWarning($"[Animation] Duplicate target ID: {target.ObjectId}", target);
                return;
            }
        }
        if (!targets.Contains(target)) targets.Add(target);

        RememberInitialPose(target);
    }

    public void UnregisterTarget(AnimationTarget target)
    {
        if (target == null) return;
        targets.Remove(target);
        initialPoses.Remove(target);
    }

    public void ClearTargets()
    {
        targets.Clear();
        initialPoses.Clear();
    }

    private void RememberInitialPose(AnimationTarget target)
    {
        if (target == null || initialPoses.ContainsKey(target)) return;
        Transform t = target.transform;
        initialPoses[target] = new AnimationObjectPose { objectId = target.ObjectId, localPosition = t.localPosition, localRotation = t.localRotation, localScale = t.localScale };
    }

    private void RestoreInitialPoses()
    {
        foreach (var pair in initialPoses)
        {
            if (pair.Key == null) continue;
            ApplyPose(pair.Key.transform, pair.Value);
        }
    }

    public void CreateClip()
    {
        EnsureProject();

        int number = 1;
        string name;

        do { name = $"Animation {number++}"; }
        while (project.clips.Exists(c => c.name == name));

        AnimationClipData clip = new AnimationClipData { name = name };

        project.clips.Add(clip);
        SelectClip(clip.clipId);
    }

    public void SelectClip(string id)
    {
        AnimationClipData clip = project.FindClip(id);
        if (clip == null) return;

        IsPlaying = false;
        RestoreInitialPoses();

        CurrentClip = clip;
        SelectedKeyframe = null;
        project.selectedClipId = clip.clipId;
        CurrentTime = 0f;

        ApplyAt(CurrentTime);
        Changed?.Invoke();
    }

    public void RenameClip(string name)
    {
        if (CurrentClip == null || string.IsNullOrWhiteSpace(name)) return;

        CurrentClip.name = name.Trim();
        Changed?.Invoke();
    }

    public void DuplicateClip()
    {
        if (CurrentClip == null) return;

        AnimationClipData duplicate = JsonUtility.FromJson<AnimationClipData>(JsonUtility.ToJson(CurrentClip));

        duplicate.clipId = Guid.NewGuid().ToString("N");
        duplicate.name = CurrentClip.name + " Copy";

        project.clips.Add(duplicate);
        SelectClip(duplicate.clipId);
    }

    public void DeleteClip()
    {
        if (CurrentClip == null) return;

        int index = project.clips.IndexOf(CurrentClip);
        project.clips.Remove(CurrentClip);

        IsPlaying = false;
        CurrentTime = 0f;
        CurrentClip = null;
        project.selectedClipId = null;

        RestoreInitialPoses();

        if (project.clips.Count > 0)
        {
            int next = Mathf.Clamp(index, 0, project.clips.Count - 1);
            SelectClip(project.clips[next].clipId);
        }
        else Changed?.Invoke();
    }

    public void SelectKeyframe(float time)
    {
        if (CurrentClip == null) return;

        SelectedKeyframe = CurrentClip.FindKeyframe(time);
        if (SelectedKeyframe == null) return;

        Scrub(SelectedKeyframe.time);
    }

    public void AddKeyframe()
    {
        if (CurrentClip == null) return;
        CurrentClip.keyframes ??= new List<AnimationKeyframeData>();
        AnimationKeyframeData frame = CaptureFrame(CurrentTime);
if (frame.poses.Count == 0)
    Debug.LogWarning("[Animation] Keyframe has no animatable objects.", this);
        CurrentClip.keyframes.RemoveAll(k => k != null && Mathf.Abs(k.time - CurrentTime) <= TimeTolerance);
        CurrentClip.keyframes.Add(frame);
        SelectedKeyframe = frame;
        CurrentClip.SortKeyframes();

        if (frame.poses.Count == 0) Debug.LogWarning("[Animation] Keyframe created without animation targets.", this);

        Changed?.Invoke();
    }
    public void AddKeyframeAt(float time)
    {
        if (CurrentClip == null)
        {
            Debug.LogWarning("[Animation] No active clip.", this);
            return;
        }

        IsPlaying = false;
        CurrentTime = Mathf.Clamp(time, 0f, CurrentClip.duration);
        AddKeyframe();
    }
    public void DuplicateSelectedAt(float time)
    {
        if (CurrentClip == null || SelectedKeyframe == null) return;
        time = Mathf.Clamp(time, 0f, CurrentClip.duration);
        if (CurrentClip.FindKeyframe(time) != null)
        {
            Debug.LogWarning("[Animation] Keyframe already exists at this time.");
            return;
        }

        AnimationKeyframeData copy = JsonUtility.FromJson<AnimationKeyframeData>(JsonUtility.ToJson(SelectedKeyframe));

        copy.time = time;
        CurrentClip.keyframes.Add(copy);
        CurrentClip.SortKeyframes();

        SelectedKeyframe = copy;
        Scrub(time);
    }

    public void DuplicateKeyframe()
    {
        if (CurrentClip == null || CurrentClip.keyframes.Count == 0) return;

        AnimationKeyframeData source = ClosestFrame();
        if (source == null) return;

        float newTime = -1f;

        for (int i = 1; i <= 600; i++)
        {
            float candidate = Mathf.Round((source.time + i * KeyframeStep) * 1000f) / 1000f;
            if (candidate > CurrentClip.duration + TimeTolerance) break;
            if (CurrentClip.FindKeyframe(candidate) == null)
            {
                newTime = candidate;
                break;
            }
        }

        if (newTime < 0f)
        {
            for (int i = 1; i <= 600; i++)
            {
                float candidate = Mathf.Round((source.time - i * KeyframeStep) * 1000f) / 1000f;
                if (candidate < 0f) break;
                if (CurrentClip.FindKeyframe(candidate) == null)
                {
                    newTime = candidate;
                    break;
                }
            }
        }

        if (newTime < 0f)
        {
            Debug.LogWarning("[Animation] No available position for duplicate keyframe.", this);
            return;
        }

        AnimationKeyframeData duplicate = JsonUtility.FromJson<AnimationKeyframeData>(JsonUtility.ToJson(source));

        duplicate.time = newTime;
        CurrentClip.keyframes.Add(duplicate);
        CurrentClip.SortKeyframes();
        SelectedKeyframe = duplicate;
        Scrub(newTime);
    }



    public void DeleteKeyframe()
    {
        if (CurrentClip == null || SelectedKeyframe == null) return;
        float deletedTime = SelectedKeyframe.time;
        if (!CurrentClip.keyframes.Remove(SelectedKeyframe)) return;
        SelectedKeyframe = null;
        if (CurrentClip.keyframes.Count > 0)
        {
            AnimationKeyframeData closest = CurrentClip.keyframes[0];

            foreach (AnimationKeyframeData frame in CurrentClip.keyframes)
            {
                if (Mathf.Abs(frame.time - deletedTime) < Mathf.Abs(closest.time - deletedTime)) closest = frame;
            }
            SelectedKeyframe = closest;
            CurrentTime = closest.time;
        }

        RestoreInitialPoses();
        ApplyAt(CurrentTime);
        Changed?.Invoke();

        Debug.Log($"[Animation] Keyframe deleted | Remaining: {CurrentClip.keyframes.Count}", this);
    }



    public void NextKeyframe() { StepKeyframe(1); }
    public void PreviousKeyframe() { StepKeyframe(-1); }
    private void StepKeyframe(int direction)
    {
        if (CurrentClip == null || CurrentClip.keyframes.Count == 0) return;

        CurrentClip.SortKeyframes();
        AnimationKeyframeData target = null;

        if (direction > 0)
        {
            foreach (AnimationKeyframeData frame in CurrentClip.keyframes)
            {
                if (frame.time > CurrentTime + TimeTolerance)
                {
                    target = frame;
                    break;
                }
            }
            target ??= CurrentClip.keyframes[CurrentClip.keyframes.Count - 1];
        }
        else
        {
            for (int i = CurrentClip.keyframes.Count - 1; i >= 0; i--)
            {
                if (CurrentClip.keyframes[i].time < CurrentTime - TimeTolerance)
                {
                    target = CurrentClip.keyframes[i];
                    break;
                }
            }
            target ??= CurrentClip.keyframes[0];
        }
        SelectKeyframe(target.time);
    }


    private AnimationKeyframeData ClosestFrame()
    {
        if (CurrentClip == null || CurrentClip.keyframes.Count == 0) return null;

        AnimationKeyframeData closest = CurrentClip.keyframes[0];

        foreach (AnimationKeyframeData frame in CurrentClip.keyframes)
        {
            if (Mathf.Abs(frame.time - CurrentTime) < Mathf.Abs(closest.time - CurrentTime)) closest = frame;
        }

        return closest;
    }

    public void Play()
    {
        if (CurrentClip == null) return;
        if (CurrentTime >= CurrentClip.duration) CurrentTime = 0f;

        IsPlaying = true;
        Changed?.Invoke();
    }

    public void Pause()
    {
        IsPlaying = false;
        Changed?.Invoke();
    }

    public void Stop()
    {
        IsPlaying = false;
        CurrentTime = 0f;

        RestoreInitialPoses();
        ApplyAt(CurrentTime);
        Changed?.Invoke();
    }

    public void Scrub(float seconds)
    {
        if (CurrentClip == null) return;

        IsPlaying = false;
        CurrentTime = Mathf.Clamp(seconds, 0f, CurrentClip.duration);

        RestoreInitialPoses();
        ApplyAt(CurrentTime);
        Changed?.Invoke();
    }

    public void IncreaseDuration()
    {
        if (CurrentClip != null) SetDuration(CurrentClip.duration + 0.25f);
    }

    public void DecreaseDuration()
    {
        if (CurrentClip != null) SetDuration(CurrentClip.duration - 0.25f);
    }

    public void SetDuration(float seconds)
    {
        if (CurrentClip == null) return;
        float minDuration = 0.25f;
        if (CurrentClip.keyframes != null)
        {
            foreach (AnimationKeyframeData frame in CurrentClip.keyframes)
            {
                if (frame != null) minDuration = Mathf.Max(minDuration, frame.time);
            }
        }
        CurrentClip.duration = Mathf.Clamp(Mathf.Max(seconds, minDuration), 0.25f, 60f);
        Scrub(Mathf.Min(CurrentTime, CurrentClip.duration));
    }

    public void CycleSpeed()
    {
        if (CurrentClip == null) return;
        float speed = CurrentClip.playbackSpeed;
        CurrentClip.playbackSpeed = speed < 0.75f ? 1f : speed < 1.5f ? 2f : 0.5f;
        Changed?.Invoke();
    }

    public void SetStep() { SetInterpolation(AnimationInterpolation.Step); }
    public void SetLinear() { SetInterpolation(AnimationInterpolation.Linear); }
    public void SetSmooth() { SetInterpolation(AnimationInterpolation.Smooth); }

    private void SetInterpolation(AnimationInterpolation interpolation)
    {
        if (CurrentClip == null) return;

        CurrentClip.interpolation = interpolation;
        Debug.Log($"[Animation Settings] Interpolation: {interpolation}", this);
        ApplyAt(CurrentTime);
        Changed?.Invoke();
    }

    public void ToggleLoop()
    {
        if (CurrentClip == null) return;

        CurrentClip.loop = !CurrentClip.loop;
        Debug.Log($"[Animation Settings] Loop: {CurrentClip.loop}", this);
        Changed?.Invoke();
    }

    public AnimationProjectData ExportData()
    {
        return JsonUtility.FromJson<AnimationProjectData>(JsonUtility.ToJson(project));
    }

    public void ImportData(AnimationProjectData data)
    {
        IsPlaying = false;
        SelectedKeyframe = null;
        project = data == null ? new AnimationProjectData() : JsonUtility.FromJson<AnimationProjectData>(JsonUtility.ToJson(data));
        EnsureProject();
        CurrentClip = project.FindClip(project.selectedClipId);
        if (CurrentClip == null && project.clips.Count > 0) CurrentClip = project.clips[0];
        project.selectedClipId = CurrentClip?.clipId;
        CurrentTime = 0f;
        RestoreInitialPoses();
        ApplyAt(CurrentTime);
        Changed?.Invoke();
    }
    private AnimationKeyframeData CaptureFrame(float seconds)
    {
        AnimationKeyframeData frame = new AnimationKeyframeData { time = seconds };
        foreach (AnimationTarget target in targets)
        {
            if (target == null || string.IsNullOrEmpty(target.ObjectId)) continue;
            Transform t = target.transform;
            frame.poses.Add(new AnimationObjectPose { objectId = target.ObjectId, localPosition = t.localPosition, localRotation = t.localRotation, localScale = t.localScale });
        }

        return frame;
    }

    private void ApplyAt(float time)
    {
        if (CurrentClip == null || CurrentClip.keyframes == null || CurrentClip.keyframes.Count == 0) return;

        CurrentClip.SortKeyframes();

        foreach (AnimationTarget target in targets)
        {
            if (target == null || string.IsNullOrEmpty(target.ObjectId)) continue;

            AnimationObjectPose before = null;
            AnimationObjectPose after = null;
            float beforeTime = 0f;
            float afterTime = 0f;

            foreach (AnimationKeyframeData frame in CurrentClip.keyframes)
            {
                AnimationObjectPose pose = frame.FindPose(target.ObjectId);
                if (pose == null) continue;

                if (frame.time <= time && (before == null || frame.time >= beforeTime))
                {
                    before = pose;
                    beforeTime = frame.time;
                }

                if (frame.time >= time && (after == null || frame.time <= afterTime))
                {
                    after = pose;
                    afterTime = frame.time;
                }
            }

            if (before == null && after == null) continue;

            if (before == null)
            {
                ApplyPose(target.transform, after);
                continue;
            }

            if (after == null)
            {
                ApplyPose(target.transform, before);
                continue;
            }

            float blend = Mathf.Approximately(beforeTime, afterTime) ? 0f : Mathf.InverseLerp(beforeTime, afterTime, time);
            switch (CurrentClip.interpolation)
            {
                case AnimationInterpolation.Step:
                    blend = 0f;
                    break;

                case AnimationInterpolation.Smooth:
                    blend = blend * blend * (3f - 2f * blend);
                    break;
            }

            Transform t = target.transform;

            t.localPosition = Vector3.Lerp(before.localPosition, after.localPosition, blend);
            t.localRotation = Quaternion.Slerp(before.localRotation, after.localRotation, blend);
            t.localScale = Vector3.Lerp(before.localScale, after.localScale, blend);
        }
    }

    private static void ApplyPose(Transform target, AnimationObjectPose pose)
    {
        if (target == null || pose == null) return;

        target.localPosition = pose.localPosition;
        target.localRotation = pose.localRotation;
        target.localScale = pose.localScale;
    }

    public bool TryGetInitialPose(string objectId, out AnimationObjectPose pose)
    {
        foreach (var pair in initialPoses)
        {
            if (pair.Key == null || pair.Key.ObjectId != objectId) continue;

            pose = pair.Value;
            return true;
        }

        pose = null;
        return false;
    }
    public void RefreshInitialPose(AnimationTarget target)
    {
        if (target == null || string.IsNullOrEmpty(target.ObjectId)) return;

        Transform t = target.transform;
        initialPoses[target] = new AnimationObjectPose
        {
            objectId = target.ObjectId,
            localPosition = t.localPosition,
            localRotation = t.localRotation,
            localScale = t.localScale
        };
    }
}