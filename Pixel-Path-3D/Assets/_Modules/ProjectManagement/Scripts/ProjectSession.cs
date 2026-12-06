using UnityEngine;

public static class ProjectSession
{
    public static string ProjectId { get; private set; }
    public static string ProjectName { get; private set; }
    public static bool HasProject => !string.IsNullOrEmpty(ProjectId);
    public static bool IsNewProject { get; private set; }
    public static void BeginNewProject(string name)
    {
        ProjectId = null;
        ProjectName = name.Trim();
        IsNewProject = true;
    }

    public static void SetProject(string id, string name)
    {
        ProjectId = id;
        ProjectName = name;
        IsNewProject = false;
    }

    public static void Clear()
    {
        ProjectId = null;
        ProjectName = null;
        IsNewProject = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { Clear(); }
}