using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ProjectBrowserUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject browserPanel;
    [SerializeField] private Transform projectButtonsRoot;
    [SerializeField] private GameObject projectButtonPrefab;
    [Header("Pagination")]
    [SerializeField] private int visibleProjects = 3;
    private int currentPage = 0;

    [Header("Scenes")]
    [SerializeField] private string modelingScene = "Modeling_Main";
    [SerializeField] private string animationScene = "Animation_Main";

    private bool openInAnimation;
    private readonly List<GameObject> generatedButtons = new();
    public void OpenForModeling() { OpenBrowser(false); }
    public void OpenForAnimation() { OpenBrowser(true); }

    private void OpenBrowser(bool animation)
    {
        openInAnimation = animation;
        browserPanel.SetActive(true);
        RefreshProjects();
    }

    public void CloseBrowser() { browserPanel.SetActive(false); }

    public void RefreshProjects()
    {
        foreach (GameObject obj in generatedButtons) if (obj != null) Destroy(obj);

        generatedButtons.Clear();

        string directory = Path.Combine(Application.persistentDataPath, "Projects");
        if (!Directory.Exists(directory)) return;

        List<ProjectData> projects = new();

        foreach (string path in Directory.GetFiles(directory, "project.pxp", SearchOption.AllDirectories))
        {
            try
            {
                ProjectData data = JsonUtility.FromJson<ProjectData>(File.ReadAllText(path));

                if (data == null || data.formatVersion != 1 || !Guid.TryParseExact(data.projectId, "N", out _)) continue;

                string folderId = Path.GetFileName(Path.GetDirectoryName(path));
                if (folderId != data.projectId) continue;

                projects.Add(data);
            }
            catch (Exception ex) { Debug.LogWarning($"[ProjectBrowser] Could not read {path}: {ex.Message}"); }
        }

        projects.Sort((a, b) => string.Compare(b.savedAtUtc, a.savedAtUtc, StringComparison.Ordinal));

        for (int i = 0; i < projects.Count; i++)
        {
            ProjectData project = projects[i];
            GameObject button = Instantiate(projectButtonPrefab, projectButtonsRoot);
            RectTransform rect = button.GetComponent<RectTransform>();

            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);

                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one;

                rect.sizeDelta = new Vector2(450f, 90f);
                rect.anchoredPosition3D = new Vector3(0f, -i * 110f, 0f);
            }
            button.name = $"Project_{project.projectName}";

            button.transform.localRotation = projectButtonPrefab.transform.localRotation;
            button.transform.localScale = projectButtonPrefab.transform.localScale;

            TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);

            foreach (TMP_Text label in labels) { if (label.gameObject.name == "ProjectNameText") label.text = project.projectName; }

            XRSimpleInteractable interactable = button.GetComponent<XRSimpleInteractable>();

            if (interactable == null)
            {
                Debug.LogError("[ProjectBrowser] Project prefab needs XR Simple Interactable.", button);
                Destroy(button);
                continue;
            }

            string id = project.projectId;
            string name = project.projectName;

            interactable.selectEntered.AddListener(_ => OpenProject(id, name));

            button.SetActive(true);
            generatedButtons.Add(button);
        }

        RectTransform content = projectButtonsRoot as RectTransform;

        if (content != null)
        {
            float height = Mathf.Max(300f, projects.Count * 110f);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }
        Debug.Log($"[ProjectBrowser] Found {projects.Count} project(s).");
        currentPage = 0;
        UpdateVisibleProjects();
    }

    private void UpdateVisibleProjects()
    {
        for (int i = 0; i < generatedButtons.Count; i++)
        {
            bool visible = i >= currentPage * visibleProjects && i < (currentPage + 1) * visibleProjects;

            generatedButtons[i].SetActive(visible);

            if (visible)
            {
                RectTransform rect = generatedButtons[i].GetComponent<RectTransform>();

                if (rect != null)
                {
                    int localIndex = i % visibleProjects;
                    rect.anchoredPosition = new Vector2(0f, -localIndex * 110f);
                }
            }
        }
    }

    public void NextPage()
    {
        if ((currentPage + 1) * visibleProjects >= generatedButtons.Count) return;

        currentPage++;
        UpdateVisibleProjects();
    }

    public void PreviousPage()
    {
        if (currentPage <= 0) return;

        currentPage--;
        UpdateVisibleProjects();
    }
    private void OpenProject(string id, string name)
    {
        string scene = openInAnimation ? animationScene : modelingScene;

        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"[ProjectBrowser] Scene unavailable: {scene}");
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, "Projects", id, "project.pxp");

        try
        {
            ProjectData data = JsonUtility.FromJson<ProjectData>(File.ReadAllText(path));

            if (data == null || data.formatVersion != 1 || data.projectId != id)
            {
                Debug.LogError("[ProjectBrowser] Invalid project data.");
                return;
            }

            int width = data.width > 0 ? data.width : 32;
            int height = data.height > 0 ? data.height : 32;
            int length = data.length > 0 ? data.length : 32;

            if (width > 64 || height > 64 || length > 64)
            {
                Debug.LogError("[ProjectBrowser] Invalid project dimensions.");
                return;
            }

            ProjectSettings.SetDimensions(width, height, length);
            ProjectSession.SetProject(id, data.projectName);

            Debug.Log($"[ProjectBrowser] Opening: {data.projectName} ({width} x {height} x {length})");

            SceneManager.LoadScene(scene);
        }
        catch (Exception ex) { Debug.LogError($"[ProjectBrowser] Open failed: {ex.Message}"); }
    }

    [ContextMenu("Open My Projects (Test)")]
    private void TestOpenBrowser() { OpenForModeling(); }
}