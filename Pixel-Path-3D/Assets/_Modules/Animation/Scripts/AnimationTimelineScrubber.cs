using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRSimpleInteractable))]
public class AnimationTimelineScrubber : MonoBehaviour
{
    private enum TimelineMode { Scrub, Add, Duplicate }

    [Header("References")]
    [SerializeField] private AnimationManager manager;
    [SerializeField] private Transform barStart;
    [SerializeField] private Transform barEnd;
    [SerializeField] private Collider barCollider;

    [Header("Optional Indicators")]
    [SerializeField] private GameObject addIndicator;
    [SerializeField] private GameObject duplicateIndicator;

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;

    private XRSimpleInteractable interactable;
    private TimelineMode mode = TimelineMode.Scrub;
    private string armedClipId;

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        if (barCollider == null) barCollider = GetComponent<Collider>();
        if (manager == null) Debug.LogError("[Timeline] AnimationManager missing.", this);
        if (barStart == null || barEnd == null) Debug.LogError("[Timeline] BarStart or BarEnd missing.", this);
        if (barCollider == null) Debug.LogError("[Timeline] Bar Collider missing.", this);

        UpdateIndicators();
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(OnSelect);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnSelect);
        CancelMode();
    }

    public void ArmAdd()
    {
        if (!HasClip()) return;

        if (mode == TimelineMode.Add)
        {
            CancelMode();
            return;
        }

        mode = TimelineMode.Add;
        armedClipId = manager.CurrentClip.clipId;
        UpdateIndicators();

        Log("ADD mode activated. Touch the bar.");
    }

    public void ArmDuplicate()
    {
        if (!HasClip()) return;
        if (mode == TimelineMode.Duplicate)
        {
            CancelMode();
            return;
        }

        if (manager.SelectedKeyframe == null ||
            !manager.CurrentClip.keyframes.Contains(manager.SelectedKeyframe))
        {
            Debug.LogWarning("[Timeline] Select a keyframe first.", this);
            return;
        }

        mode = TimelineMode.Duplicate;
        armedClipId = manager.CurrentClip.clipId;
        UpdateIndicators();

        Log($"DUPLICATE mode activated | Source: {manager.SelectedKeyframe.time:0.00}s");
    }

    public void CancelMode()
    {
        bool wasArmed = mode != TimelineMode.Scrub;

        mode = TimelineMode.Scrub;
        armedClipId = null;
        UpdateIndicators();

        if (wasArmed) Log("Action cancelled / Mode reset to SCRUB");
    }

    private bool HasClip()
    {
        if (manager != null && manager.CurrentClip != null) return true;
        Debug.LogWarning("[Timeline] No active animation clip.", this);
        return false;
    }

    private void OnSelect(SelectEnterEventArgs args)
    {
        Log($"Bar Select Entered | Mode: {mode}");
        if (!HasClip()) return;
        if (barStart == null || barEnd == null || barCollider == null)
        {
            Debug.LogError("[Timeline] Missing bar references.", this);
            return;
        }

        if (mode != TimelineMode.Scrub && manager.CurrentClip.clipId != armedClipId)
        {
            Debug.LogWarning("[Timeline] Clip changed. Action cancelled.", this);
            CancelMode();
            return;
        }

        Vector3 point;
        string inputMethod;

        if (args.interactorObject is XRRayInteractor ray && ray.TryGetCurrent3DRaycastHit(out RaycastHit hit) && hit.collider == barCollider)
        {
            point = hit.point;
            inputMethod = "XR Ray";
        }
        else
        {
            Transform attach = args.interactorObject.GetAttachTransform(args.interactableObject);
            if (attach == null)
            {
                Debug.LogWarning("[Timeline] No interactor attach transform.", this);
                return;
            }
            point = barCollider.ClosestPoint(attach.position);
            inputMethod = "XR Direct / Poke / Fallback";
        }

        Vector3 direction = barEnd.position - barStart.position;

        if (direction.sqrMagnitude < 0.000001f)
        {
            Debug.LogError("[Timeline] BarStart and BarEnd are too close.", this);
            return;
        }

        float normalized = Mathf.Clamp01(Vector3.Dot(point - barStart.position, direction) / direction.sqrMagnitude);
        float time = normalized * manager.CurrentClip.duration;
        Log($"Bar hit | {inputMethod} | Time: {time:0.00}s");

        switch (mode)
        {
            case TimelineMode.Add:
            {
                int before = manager.CurrentClip.keyframes.Count;

                manager.Scrub(time);
                manager.AddKeyframe();

                int after = manager.CurrentClip.keyframes.Count;
                if (after > before) Log($"KEYFRAME ADDED | Time: {time:0.00}s | Total: {after}");
                else Log($"KEYFRAME UPDATED or NOT ADDED | Total: {after}");

                CancelMode();
                break;
            }

            case TimelineMode.Duplicate:
                DuplicateAt(time);
                break;

            default:
                manager.Scrub(time);
                Log($"SCRUB | Time: {manager.CurrentTime:0.00}s");
                break;
        }
    }

    private void DuplicateAt(float time)
    {
        if (!HasClip() || manager.SelectedKeyframe == null)
        {
            Debug.LogWarning("[Timeline] No selected keyframe.", this);
            CancelMode();
            return;
        }

        if (!manager.CurrentClip.keyframes.Contains(manager.SelectedKeyframe))
        {
            Debug.LogWarning("[Timeline] Selected keyframe is no longer valid.", this);
            CancelMode();
            return;
        }

        if (manager.CurrentClip.FindKeyframe(time) != null)
        {
            Debug.LogWarning("[Timeline] A keyframe already exists at this time.", this);
            return;
        }

        int before = manager.CurrentClip.keyframes.Count;
        manager.DuplicateSelectedAt(time);
        int after = manager.CurrentClip.keyframes.Count;
        if (after > before)
        {
            Log($"KEYFRAME DUPLICATED | Time: {time:0.00}s | Total: {after}");
            CancelMode();
        }
        else Debug.LogWarning("[Timeline] Duplicate failed.", this);
    }

    private void UpdateIndicators()
    {
        if (addIndicator != null) addIndicator.SetActive(mode == TimelineMode.Add);
        if (duplicateIndicator != null) duplicateIndicator.SetActive(mode == TimelineMode.Duplicate);
    }

    private void Log(string message)
    {
        if (logDebug) Debug.Log($"[Timeline] {message}", this);
    }
}