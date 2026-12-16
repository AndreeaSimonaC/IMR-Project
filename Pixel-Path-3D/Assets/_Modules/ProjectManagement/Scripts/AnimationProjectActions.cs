
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AnimationProjectActions : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ProjectSaveLoadManager saveLoadManager;

    [Header("Confirmation Panel")]
    [SerializeField] private GameObject confirmationPanel;
    [SerializeField] private TMP_Text confirmationText;

    [Header("Save Message")]
    [SerializeField] private GameObject saveMessagePanel;
    [SerializeField] private TMP_Text saveMessageText;
    [SerializeField] private float messageDuration = 2f;

    [Header("Scenes")]
    [SerializeField] private string studioScene = "VRStudio_Walkin";
    [SerializeField] private string modelingScene = "Modeling_Main";

    private enum ActionType { None, Model, Exit }
    private ActionType pendingAction = ActionType.None;
    private Coroutine messageCoroutine;
    private bool isTransitioning;

    private void Start()
    {
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        if (saveMessagePanel != null) saveMessagePanel.SetActive(false);
    }

    public void Save()
    {
        if (isTransitioning || pendingAction != ActionType.None) return;

        if (saveLoadManager == null)
        {
            Debug.LogError("[AnimationActions] Missing SaveLoadManager.");
            ShowMessage("Save failed!");
            return;
        }

        bool saved = saveLoadManager.TrySaveAnimations();
        ShowMessage(saved ? "Saved!" : "Save failed!");
    }

    public void Model()
    {
        if (isTransitioning || pendingAction != ActionType.None) return;

        pendingAction = ActionType.Model;
        ShowConfirmation("Save and go to Modeling?");
    }

    public void Exit()
    {
        if (isTransitioning || pendingAction != ActionType.None) return;

        pendingAction = ActionType.Exit;
        ShowConfirmation("Exit without saving?");
    }

    private void ShowConfirmation(string message)
    {
        if (confirmationPanel == null || confirmationText == null)
        {
            Debug.LogError("[AnimationActions] Confirmation UI is missing.");
            pendingAction = ActionType.None;
            return;
        }

        confirmationText.text = message;
        confirmationPanel.SetActive(true);
    }

    public void ConfirmYes()
    {
        if (isTransitioning) return;

        ActionType action = pendingAction;
        pendingAction = ActionType.None;

        if (action == ActionType.None) return;

        if (action == ActionType.Model)
        {
            if (!Application.CanStreamedLevelBeLoaded(modelingScene))
            {
                Debug.LogError($"[AnimationActions] Scene unavailable: {modelingScene}");
                ShowMessage("Modeling unavailable!");
                return;
            }

            if (saveLoadManager == null || !saveLoadManager.TrySaveAnimations())
            {
                ShowMessage("Save failed!");
                return;
            }

            isTransitioning = true;
            SceneManager.LoadScene(modelingScene);
        }
        else if (action == ActionType.Exit)
        {
            if (!Application.CanStreamedLevelBeLoaded(studioScene))
            {
                Debug.LogError($"[AnimationActions] Scene unavailable: {studioScene}");
                ShowMessage("Studio unavailable!");
                return;
            }

            isTransitioning = true;
            ProjectSession.Clear();
            SceneManager.LoadScene(studioScene);
        }
    }

    public void ConfirmNo()
    {
        pendingAction = ActionType.None;
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
    }

    private void ShowMessage(string message)
    {
        if (saveMessagePanel == null || saveMessageText == null)
        {
            Debug.Log($"[AnimationActions] {message}");
            return;
        }

        if (messageCoroutine != null) StopCoroutine(messageCoroutine);

        saveMessageText.text = message;
        saveMessagePanel.SetActive(true);
        messageCoroutine = StartCoroutine(HideMessage());
    }

    private IEnumerator HideMessage()
    {
        yield return new WaitForSecondsRealtime(messageDuration);
        if (saveMessagePanel != null) saveMessagePanel.SetActive(false);
        messageCoroutine = null;
    }
}
