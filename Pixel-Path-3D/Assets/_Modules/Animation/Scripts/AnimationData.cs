using System;
using System.Collections.Generic;
using UnityEngine;

public enum AnimationInterpolation { Step, Linear, Smooth }

[Serializable]
public class AnimationObjectPose
{
    public string objectId;
    public Vector3 localPosition;
    public Quaternion localRotation = Quaternion.identity;
    public Vector3 localScale = Vector3.one;
}

[Serializable]
public class AnimationKeyframeData
{
    public float time;
    public List<AnimationObjectPose> poses = new();

    public AnimationObjectPose FindPose(string objectId)
    {
        return poses?.Find(p => p != null && p.objectId == objectId);
    }
}

[Serializable]
public class AnimationClipData
{
    public string clipId = Guid.NewGuid().ToString("N");
    public string name = "New Animation";
    public float duration = 2f;
    public float playbackSpeed = 1f;
    public bool loop = true;
    public AnimationInterpolation interpolation = AnimationInterpolation.Linear;
    public List<AnimationKeyframeData> keyframes = new();

    public void SortKeyframes()
    {
        keyframes ??= new List<AnimationKeyframeData>();
        keyframes.RemoveAll(k => k == null);
        keyframes.Sort((a, b) => a.time.CompareTo(b.time));
    }

    public AnimationKeyframeData FindKeyframe(float time, float tolerance = 0.0001f)
    {
        return keyframes?.Find(k => k != null && Mathf.Abs(k.time - time) <= tolerance);
    }
}

[Serializable]
public class AnimationProjectData
{
    public int formatVersion = 1;
    public List<AnimationClipData> clips = new();
    public string selectedClipId;

    public AnimationClipData FindClip(string id)
    {
        return clips?.Find(c => c != null && c.clipId == id);
    }
}