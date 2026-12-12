using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class AnimationKeyframeMarkerUI : MonoBehaviour
{
    [SerializeField] private XRSimpleInteractable interactable;
    [SerializeField] private float selectedScale = 1.3f;

    private AnimationManager manager;
    private AnimationKeyframeData frame;
    private Vector3 normalScale;

    private void Awake()
    {
        if (interactable == null) interactable = GetComponent<XRSimpleInteractable>();
        normalScale = transform.localScale;
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(OnSelect);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnSelect);
        if (manager != null) manager.Changed -= Refresh;
    }


private void OnSelect(SelectEnterEventArgs args)
{
    Debug.Log($"[KeyframeMarker] SELECT received | Time: {frame?.time:0.00}s", this);

    if (manager == null || frame == null)
    {
        Debug.LogWarning("[KeyframeMarker] Missing manager or frame.", this);
        return;
    }
    manager.SelectKeyframe(frame.time);

    Debug.Log($"[KeyframeMarker] Selected: {manager.SelectedKeyframe?.time:0.00}s", this);
}

    public void Setup(AnimationManager animationManager, AnimationKeyframeData keyframe)
    {
        if (manager != null) manager.Changed -= Refresh;

        manager = animationManager;
        frame = keyframe;

        if (manager != null && isActiveAndEnabled) manager.Changed += Refresh;

        Refresh();
    }

    public void Refresh()
    {
        bool selected = manager != null && manager.SelectedKeyframe == frame;
        transform.localScale = normalScale * (selected ? selectedScale : 1f);
    }
}