using UnityEngine;

public class MenuNavigation : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject getStartedPanel;
    [SerializeField] private GameObject selectModulePanel;
    [SerializeField] private GameObject selectProjectPanel;
    [SerializeField] private GameObject animationSelectionPanel;
    [SerializeField] private GameObject projectNamePanel;
    [SerializeField] private GameObject userInputCanvasSizes;
    [SerializeField] private GameObject myProjectsPanel;

    [Header("Project Browser")]
    [SerializeField] private ProjectBrowserUI projectBrowser;
    private string pendingProjectName;
    private bool browserFromAnimation;

    private void Start() { ShowGetStartedPanel(); }

    private void ShowPanel(GameObject panel)
    {
        if (getStartedPanel != null) getStartedPanel.SetActive(panel == getStartedPanel);
        if (selectModulePanel != null) selectModulePanel.SetActive(panel == selectModulePanel);
        if (selectProjectPanel != null) selectProjectPanel.SetActive(panel == selectProjectPanel);
        if (animationSelectionPanel != null) animationSelectionPanel.SetActive(panel == animationSelectionPanel);
        if (projectNamePanel != null) projectNamePanel.SetActive(panel == projectNamePanel);
        if (userInputCanvasSizes != null) userInputCanvasSizes.SetActive(panel == userInputCanvasSizes);
        if (myProjectsPanel != null) myProjectsPanel.SetActive(panel == myProjectsPanel);
    }

    public void ShowGetStartedPanel() { ShowPanel(getStartedPanel); }
    public void ShowSelectModulePanel() { ShowPanel(selectModulePanel); }
    public void ShowSelectProjectPanel() { ShowPanel(selectProjectPanel); }
    public void ShowAnimationSelectionPanel() { ShowPanel(animationSelectionPanel); }

    public void ShowProjectNamePanel() { ShowPanel(projectNamePanel); }

    public void ShowUserInputCanvasSizes() { ShowPanel(userInputCanvasSizes); }

    public void BackFromCanvasSizes() { ShowProjectNamePanel(); }
    public void OpenModelingProjects()
    {
        if (projectBrowser == null) return;

        browserFromAnimation = false;
        ShowPanel(myProjectsPanel);
        projectBrowser.OpenForModeling();
    }

    public void OpenAnimationProjects()
    {
        if (projectBrowser == null) return;
        browserFromAnimation = true;
        ShowPanel(myProjectsPanel);
        projectBrowser.OpenForAnimation();
    }

    public void BackFromMyProjects()
    {
        if (projectBrowser != null) projectBrowser.CloseBrowser();
        if (browserFromAnimation) ShowAnimationSelectionPanel();
        else ShowSelectProjectPanel();
    }
    public void ConfirmProjectName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        pendingProjectName = name.Trim();
        Debug.Log($"[MenuNavigation] Project name: {pendingProjectName}");
        ShowUserInputCanvasSizes();
    }
    public string GetPendingProjectName() { return pendingProjectName; }
}