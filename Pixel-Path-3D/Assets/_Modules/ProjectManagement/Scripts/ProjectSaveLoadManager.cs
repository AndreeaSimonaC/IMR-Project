using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ProjectSaveLoadManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private VoxelModel voxelModel;
    [SerializeField] private VoxelObjectManager objectManager;
    [SerializeField] private VoxelGroupManager groupManager;
    [SerializeField] private SelectionManager selectionManager;
    [SerializeField] private UndoRedoManager undoRedoManager;

    [Header("Current Project")]
    [SerializeField] private string projectId;
    [SerializeField] private string projectName = "Untitled Project";

    private string ProjectsDirectory => Path.Combine(Application.persistentDataPath, "Projects");

    public string ProjectId => projectId;
    public string ProjectName => projectName;
    [Header("Animation (Optional)")]
    [SerializeField] private AnimationManager animationManager;
    private string GetProjectPath(string id)
    {
        if (!Guid.TryParseExact(id, "N", out _)) throw new ArgumentException("Invalid project ID.");
        return Path.Combine(ProjectsDirectory, id, "project.pxp");
    }
    private void Start()
    {
        if (ProjectSession.IsNewProject) CreateNewProject(ProjectSession.ProjectName);
        else if (ProjectSession.HasProject) LoadProject(ProjectSession.ProjectId);
    }
    private bool Ready()
    {
        if (voxelModel != null && objectManager != null && groupManager != null) return true;
        Debug.LogError("[ProjectSaveLoad] Missing required references.", this);
        return false;
    }

    public void SaveProject() { TrySaveProject(); }
    public bool TrySaveProject()
    {
        try
        {
            string path = SaveToFile();
            if (path == null) return false;
            ProjectSession.SetProject(projectId, projectName);
            Debug.Log($"[ProjectSaveLoad] Saved: {path}", this);
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ProjectSaveLoad] Save failed: {ex}", this);
            return false;
        }
    }


    private string SaveToFile()
    {
        if (animationManager != null && string.IsNullOrEmpty(projectId))
    throw new InvalidOperationException("No animation project loaded.");

        ProjectData data = CaptureProject();
        if (data == null) return null;

        string path = GetProjectPath(data.projectId);

        if (animationManager != null && !File.Exists(path))
            throw new FileNotFoundException("Animation project file missing.", path);

        Directory.CreateDirectory(Path.GetDirectoryName(path));


        if (File.Exists(path))
        {
            ProjectData existing = ReadProject(path);

            if (animationManager == null)
            {
                data.animations = existing.animations;
            }
        }

        if (animationManager != null)
        {
            foreach (VoxelObjectData obj in data.freeObjects)
            {
                if (!animationManager.TryGetInitialPose(obj.objectId, out AnimationObjectPose pose))
                    throw new InvalidOperationException($"Missing initial pose: {obj.objectId}");

                // Animation poses use local transforms.
                // Object persistence stores world position/rotation.
                VoxelObject runtime = null;
                foreach (VoxelObject item in objectManager.Objects)
                {
                    if (item != null && item.ObjectId == obj.objectId) { runtime = item; break; }
                }

                if (runtime == null) throw new InvalidOperationException($"Missing object: {obj.objectId}");

                Transform parent = runtime.transform.parent;
                obj.position = parent != null ? parent.TransformPoint(pose.localPosition) : pose.localPosition;
                obj.rotation = parent != null ? parent.rotation * pose.localRotation : pose.localRotation;
                obj.scale = pose.localScale;
            }

            data.animations = animationManager.ExportData();
        }

        File.WriteAllText(path, JsonUtility.ToJson(data, true));
        return path;
    }


    public ProjectData CaptureProject()
    {
        if (!Ready()) return null;

        if (string.IsNullOrEmpty(projectId)) projectId = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(projectName)) projectName = "Untitled Project";

        ProjectData data = new ProjectData
        {
            projectId = projectId,
            projectName = projectName,
            savedAtUtc = DateTime.UtcNow.ToString("o"),
            width = ProjectSettings.Width,
            height = ProjectSettings.Height,
            length = ProjectSettings.Length
        };

        foreach (var voxel in voxelModel.Voxels)
        {
            data.snapVoxels.Add(new VoxelData { position = voxel.Key, color = voxel.Value });
        }

        HashSet<string> savedIds = new();

        foreach (VoxelObject obj in objectManager.Objects)
        {
            if (obj == null || !obj.gameObject.activeInHierarchy || obj.Model == null || obj.Model == voxelModel) continue;

            obj.EnsureObjectId();

            if (!savedIds.Add(obj.ObjectId))
                throw new InvalidOperationException($"Duplicate ObjectId: {obj.ObjectId}");

            VoxelObjectData objectData = new VoxelObjectData
            {
                objectId = obj.ObjectId,
                objectName = obj.name,
                position = obj.Position,
                rotation = obj.Rotation,
                scale = obj.Scale
            };

            foreach (var voxel in obj.Model.Voxels)
            {
                objectData.voxels.Add(new VoxelData { position = voxel.Key, color = voxel.Value });
            }

            data.freeObjects.Add(objectData);
        }

        VoxelGroupManager.GroupStateSnapshot state = groupManager.CaptureState();

        foreach (var group in state.CellGroups)
        {
            SnapGroupData item = new SnapGroupData { groupId = group.Key };
            item.cells.AddRange(group.Value);
            data.snapGroups.Add(item);
        }

        foreach (var group in state.ObjectGroups)
        {
            FreeGroupData item = new FreeGroupData { groupId = group.Key };

            foreach (VoxelObject obj in group.Value)
            {
                if (obj != null && savedIds.Contains(obj.ObjectId))
                    item.objectIds.Add(obj.ObjectId);
            }

            if (item.objectIds.Count >= 2) data.freeGroups.Add(item);
        }

        return data;
    }

    public void LoadCurrentProject()
    {
        if (string.IsNullOrEmpty(projectId))
        {
            Debug.LogWarning("[ProjectSaveLoad] No current project ID.", this);
            return;
        }

        LoadProject(projectId);
    }

    public void LoadProject(string id)
    {
        try
        {
            string path = GetProjectPath(id);

            if (!File.Exists(path))
            {
                Debug.LogWarning($"[ProjectSaveLoad] Project not found: {path}", this);
                return;
            }

            ProjectData data = ReadProject(path);
            if (data == null || !Ready()) return;

            if (animationManager != null) animationManager.ClearTargets();

            RestoreProject(data);

            if (animationManager != null)
                animationManager.ImportData(data.animations);

            Debug.Log($"[ProjectSaveLoad] Loaded: {data.projectName}", this);
        }
        catch (Exception ex) { Debug.LogError($"[ProjectSaveLoad] Load failed: {ex}", this); }
    }

    private ProjectData ReadProject(string path)
    {
        ProjectData data = JsonUtility.FromJson<ProjectData>(File.ReadAllText(path));
        ValidateProject(data);

        if (data.animations == null) data.animations = new AnimationProjectData();

        return data;
    }

    private void ValidateProject(ProjectData data)
    {
        if (data == null || data.formatVersion != 1)
            throw new InvalidDataException("Invalid or unsupported project format.");

        if (!Guid.TryParseExact(data.projectId, "N", out _))
            throw new InvalidDataException("Invalid project ID.");

        if (data.snapVoxels == null || data.freeObjects == null || data.snapGroups == null || data.freeGroups == null)
            throw new InvalidDataException("Project data is incomplete.");

        HashSet<Vector3Int> cells = new();

        foreach (VoxelData voxel in data.snapVoxels)
        {
            if (voxel == null || !cells.Add(voxel.position))
                throw new InvalidDataException("Invalid or duplicate Snap voxel.");
        }

        HashSet<string> ids = new();

        foreach (VoxelObjectData obj in data.freeObjects)
        {
            if (obj == null || string.IsNullOrEmpty(obj.objectId) || !ids.Add(obj.objectId) || obj.voxels == null) throw new InvalidDataException("Invalid Free object.");
            HashSet<Vector3Int> localCells = new();

            foreach (VoxelData voxel in obj.voxels)
            {
                if (voxel == null || !localCells.Add(voxel.position)) throw new InvalidDataException("Invalid or duplicate Free voxel.");
            }
        }

        HashSet<Vector3Int> groupedCells = new();
        HashSet<string> groupedObjects = new();

        foreach (SnapGroupData group in data.snapGroups)
        {
            if (group == null || group.groupId < 1 || group.cells == null || group.cells.Count < 2)
                throw new InvalidDataException("Invalid Snap group.");

            foreach (Vector3Int cell in group.cells)
            {
                if (!cells.Contains(cell) || !groupedCells.Add(cell)) throw new InvalidDataException("Invalid Snap group membership.");
            }
        }

        foreach (FreeGroupData group in data.freeGroups)
        {
            if (group == null || group.groupId < 1 || group.objectIds == null || group.objectIds.Count < 2) throw new InvalidDataException("Invalid Free group.");

            foreach (string id in group.objectIds)
            {
                if (!ids.Contains(id) || !groupedObjects.Add(id)) throw new InvalidDataException("Invalid Free group membership.");
            }
        }

        HashSet<int> snapGroupIds = new();
        HashSet<int> freeGroupIds = new();

        foreach (SnapGroupData group in data.snapGroups)
            if (!snapGroupIds.Add(group.groupId)) throw new InvalidDataException("Duplicate Snap group ID.");

        foreach (FreeGroupData group in data.freeGroups)
            if (!freeGroupIds.Add(group.groupId)) throw new InvalidDataException("Duplicate Free group ID.");
    }

    private void ClearWorkspace()
    {
        if (selectionManager != null)
        {
            selectionManager.ClearSelection();
            selectionManager.ReplaceObjectSelection(new List<VoxelObject>());
        }

        if (undoRedoManager != null) undoRedoManager.ClearHistory();

        groupManager.ClearAllGroups();

        List<VoxelObject> existing = new(objectManager.Objects);

        foreach (VoxelObject obj in existing)
        {
            if (obj == null || obj.Model == voxelModel) continue;

            objectManager.UnregisterObject(obj);
            obj.gameObject.SetActive(false);
            Destroy(obj.gameObject);
        }

        voxelModel.ClearModel();
    }

    private void RestoreProject(ProjectData data)
    {
        int width = data.width > 0 ? data.width : 32;
        int height = data.height > 0 ? data.height : 32;
        int length = data.length > 0 ? data.length : 32;
        ProjectSettings.SetDimensions(width, height, length);
        ClearWorkspace();

        foreach (VoxelData voxel in data.snapVoxels)
        {
            if (!voxelModel.AddVoxel(voxel.position, voxel.color)) throw new InvalidOperationException("Failed to restore Snap voxel.");
        }

        Dictionary<string, VoxelObject> restoredObjects = new();

        foreach (VoxelObjectData saved in data.freeObjects)
        {
            VoxelObject obj = objectManager.CreateObject(saved.objectName, saved.position);

            if (obj == null || obj.Model == null) throw new InvalidOperationException("Failed to create Free object.");

            obj.RestoreObjectId(saved.objectId);
            obj.transform.position = saved.position;
            obj.transform.rotation = saved.rotation;
            obj.transform.localScale = saved.scale;

            foreach (VoxelData voxel in saved.voxels)
            {
                if (!obj.Model.AddVoxel(voxel.position, voxel.color)) throw new InvalidOperationException("Failed to restore Free voxel.");
            }
            if (animationManager != null)
            {
                AnimationTarget target = obj.GetComponent<AnimationTarget>();
                if (target == null) target = obj.gameObject.AddComponent<AnimationTarget>();

                target.Bind(obj.ObjectId);
                target.SetManager(animationManager);
                animationManager.RefreshInitialPose(target);
            }
            restoredObjects.Add(saved.objectId, obj);
        }

        VoxelGroupManager.GroupStateSnapshot state = new();
        int maxSnapGroupId = 0;
        int maxFreeGroupId = 0;

        foreach (SnapGroupData group in data.snapGroups)
        {
            state.CellGroups.Add(group.groupId, new HashSet<Vector3Int>(group.cells));
            maxSnapGroupId = Math.Max(maxSnapGroupId, group.groupId);
        }

        foreach (FreeGroupData group in data.freeGroups)
        {
            HashSet<VoxelObject> members = new();

            foreach (string id in group.objectIds) members.Add(restoredObjects[id]);
            state.ObjectGroups.Add(group.groupId, members);
            maxFreeGroupId = Math.Max(maxFreeGroupId, group.groupId);
        }

        state.NextCellId = maxSnapGroupId + 1;
        state.NextObjectId = maxFreeGroupId + 1;

        groupManager.RestoreState(state);

        projectId = data.projectId;
        projectName = data.projectName;
        ProjectSession.SetProject(projectId, projectName);
        if (selectionManager != null)
        {
            selectionManager.ClearSelection();
            selectionManager.ReplaceObjectSelection(new List<VoxelObject>());
        }

        if (undoRedoManager != null) undoRedoManager.ClearHistory();
    }

    public void CreateNewProject(string name)
    {
        if (!Ready()) return;

        ClearWorkspace();
        projectId = Guid.NewGuid().ToString("N");
        projectName = string.IsNullOrWhiteSpace(name) ? "Untitled Project" : name.Trim();
        ProjectSession.SetProject(projectId, projectName);
        Debug.Log($"[ProjectSaveLoad] New project: {projectName}", this);
    }

    public List<ProjectData> GetSavedProjects()
    {
        List<ProjectData> results = new();
        if (!Directory.Exists(ProjectsDirectory)) return results;

        foreach (string path in Directory.GetFiles(ProjectsDirectory, "project.pxp", SearchOption.AllDirectories))
        {
            try { results.Add(ReadProject(path)); }
            catch (Exception ex) { Debug.LogWarning($"[ProjectSaveLoad] Skipping {path}: {ex.Message}", this); }
        }

        return results;
    }

    public void DeleteProject(string id)
    {
        try
        {
            if (id == projectId)
            {
                Debug.LogWarning("[ProjectSaveLoad] Close the current project before deleting it.", this);
                return;
            }

            string directory = Path.GetDirectoryName(GetProjectPath(id));
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
        catch (Exception ex) { Debug.LogError($"[ProjectSaveLoad] Delete failed: {ex}", this); }
    }

    public void ExportProject(string destinationPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(destinationPath)) return;

            string source = SaveToFile();
            if (source == null) return;

            string destination = Path.GetFullPath(destinationPath);
            if (!destination.EndsWith(".pxp", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Export destination must end with .pxp.");

            if (string.Equals(Path.GetFullPath(source), destination, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Choose a different export path.");

            string parent = Path.GetDirectoryName(destination);
            if (!Directory.Exists(parent)) Directory.CreateDirectory(parent);

            File.Copy(source, destination, true);
            Debug.Log($"[ProjectSaveLoad] Exported: {destination}", this);
        }
        catch (Exception ex) { Debug.LogError($"[ProjectSaveLoad] Export failed: {ex}", this); }
    }

    public void ImportProject(string sourcePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath)) return;

            ProjectData data = ReadProject(sourcePath);

            data.projectId = Guid.NewGuid().ToString("N");
            data.savedAtUtc = DateTime.UtcNow.ToString("o");

            string destination = GetProjectPath(data.projectId);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.WriteAllText(destination, JsonUtility.ToJson(data, true));

            Debug.Log($"[ProjectSaveLoad] Imported: {data.projectName}", this);
        }
        catch (Exception ex) { Debug.LogError($"[ProjectSaveLoad] Import failed: {ex}", this); }
    }

    [ContextMenu("Save Project (Test)")]
    public void SaveProjectTest() { SaveProject(); }

    [ContextMenu("Load Current Project (Test)")]
    public void LoadProjectTest() { LoadCurrentProject(); }
    [ContextMenu("Show Projects Folder")]
    public void ShowProjectsFolder()
    {
        string path = System.IO.Path.Combine(Application.persistentDataPath, "Projects");
        System.IO.Directory.CreateDirectory(path);

        Debug.Log("[Projects Folder] " + path);
        Application.OpenURL("file:///" + path.Replace("\\", "/"));
    }

    public void LoadAnimationProject(string id)
    {
        if (animationManager == null)
        {
            Debug.LogError("[ProjectSaveLoad] AnimationManager missing.", this);
            return;
        }

        LoadProject(id);
    }

    public bool TrySaveAnimations()
    {
        if (animationManager == null) return false;
        return TrySaveProject();
    }

    private void OnEnable()
    {
        if (objectManager != null)
            objectManager.OnObjectRegistered += RegisterAnimationObject;
    }

    private void OnDisable()
    {
        if (objectManager != null)
            objectManager.OnObjectRegistered -= RegisterAnimationObject;
    }

    private void RegisterAnimationObject(VoxelObject obj)
    {
        if (animationManager == null || obj == null || obj.Model == voxelModel) return;

        AnimationTarget target = obj.GetComponent<AnimationTarget>();
        if (target == null) target = obj.gameObject.AddComponent<AnimationTarget>();

        target.Bind(obj.ObjectId);
        target.SetManager(animationManager);
    }

}