using UnityEngine;

public class AnimationPanelController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject leftPanelRoot;
    [SerializeField] private GameObject rightPanelRoot;

    private void Awake()
    {
        if (leftPanelRoot == null) leftPanelRoot = transform.Find("LeftPanelRoot")?.gameObject;
        if (rightPanelRoot == null) rightPanelRoot = transform.Find("RightPanelRoot")?.gameObject;
        if (leftPanelRoot == null) Debug.LogError("[AnimationPanels] LeftPanelRoot missing.", this);
        if (rightPanelRoot == null) Debug.LogError("[AnimationPanels] RightPanelRoot missing.", this);
    }

    private void Start() { CloseAll(); }

    public void ToggleLeft()
    {
        if (leftPanelRoot == null) return;
        leftPanelRoot.SetActive(!leftPanelRoot.activeSelf);
    }

    public void ToggleRight()
    {
        if (rightPanelRoot == null) return;
        rightPanelRoot.SetActive(!rightPanelRoot.activeSelf);
    }

    public void CloseAll()
    {
        if (leftPanelRoot != null) leftPanelRoot.SetActive(false);
        if (rightPanelRoot != null) rightPanelRoot.SetActive(false);
    }
}