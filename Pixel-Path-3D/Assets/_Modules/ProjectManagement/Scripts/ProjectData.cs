using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ProjectData
{
    public int formatVersion = 1;

    public string projectId;
    public string projectName;
    public string savedAtUtc;
    public int width = 32;
    public int height = 32;
    public int length = 32;

    public List<VoxelData> snapVoxels = new();
    public List<VoxelObjectData> freeObjects = new();
    public List<SnapGroupData> snapGroups = new();
    public List<FreeGroupData> freeGroups = new();
    public AnimationProjectData animations = new();
}

[Serializable]
public class VoxelData
{
    public Vector3Int position;
    public Color color;
}

[Serializable]
public class VoxelObjectData
{
    public string objectId;
    public string objectName;

    public Vector3 position;
    public Quaternion rotation;
    public Vector3 scale;

    public List<VoxelData> voxels = new();
}

[Serializable]
public class SnapGroupData
{
    public int groupId;
    public List<Vector3Int> cells = new();
}

[Serializable]
public class FreeGroupData
{
    public int groupId;
    public List<string> objectIds = new();
}
