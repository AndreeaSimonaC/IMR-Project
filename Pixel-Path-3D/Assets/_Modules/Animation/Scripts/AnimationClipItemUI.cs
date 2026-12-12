using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class AnimationClipItemUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private XRSimpleInteractable interactable;

    [Header("Appearance")]
    [SerializeField] private Color defaultTextColor = Color.white;
    [SerializeField] private Color selectedTextColor = new Color(1f, 0.4f, 0.85f);

    private AnimationManager manager;
    private string clipId;
    public string ClipId => clipId;
    public TMP_Text NameText => nameText;
    private void Awake()
    {
        if (nameText == null) nameText = GetComponentInChildren<TMP_Text>(true);
        if (interactable == null) interactable = GetComponent<XRSimpleInteractable>();
        if (nameText == null) Debug.LogWarning("[AnimationClipItemUI] Name text missing.", this);
        if (interactable == null) Debug.LogError("[AnimationClipItemUI] XR Simple Interactable missing.", this);
    }

    private void OnEnable()
    {
        if (interactable != null) interactable.selectEntered.AddListener(OnSelect);
        if (manager != null) manager.Changed += Refresh;
    }

    private void OnDisable()
    {
        if (interactable != null) interactable.selectEntered.RemoveListener(OnSelect);
        if (manager != null) manager.Changed -= Refresh;
    }

    private void OnDestroy()
    {
        if (manager != null) manager.Changed -= Refresh;
    }

    private void OnSelect(SelectEnterEventArgs args)
    {
        if (manager != null && !string.IsNullOrEmpty(clipId)) manager.SelectClip(clipId);
    }

    public void Setup(AnimationManager animationManager, AnimationClipData clip, bool selected)
    {
        if (manager != null) manager.Changed -= Refresh;

        manager = animationManager;
        clipId = clip != null ? clip.clipId : null;

        if (manager != null && isActiveAndEnabled) manager.Changed += Refresh;
        if (clip != null && nameText != null) nameText.text = clip.name;

        SetSelected(selected);
    }

    public void Refresh()
    {
        if (manager == null || string.IsNullOrEmpty(clipId)) return;

        AnimationClipData clip = null;

        foreach (var item in manager.Clips)
        {
            if (item.clipId == clipId) { clip = item; break; }
        }

        if (clip == null) return;

        if (nameText != null) nameText.text = clip.name;

        SetSelected(manager.CurrentClip?.clipId == clipId);
    }

    public void SetSelected(bool selected)
    {
        if (nameText != null) nameText.color = selected ? selectedTextColor : defaultTextColor;
    }
}