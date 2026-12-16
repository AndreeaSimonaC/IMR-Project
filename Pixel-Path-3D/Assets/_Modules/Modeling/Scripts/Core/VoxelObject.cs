using System;
using UnityEngine;

public class VoxelObject : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private VoxelModel voxelModel;

    [Header("Project Persistence")]
    [SerializeField] private string objectId;

    public string ObjectId => objectId;

    public VoxelModel Model => voxelModel;
    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;
    public Vector3 Scale => transform.localScale;

    public int VoxelCount => voxelModel != null ? voxelModel.VoxelCount : 0;

    private void Awake() { EnsureObjectId(); }
    public void EnsureObjectId() { if (string.IsNullOrEmpty(objectId)) objectId = Guid.NewGuid().ToString("N"); }

public void GenerateNewObjectId()
{
    objectId = Guid.NewGuid().ToString("N");
    GetComponent<AnimationTarget>()?.Bind(objectId);
}

public void RestoreObjectId(string savedId)
{
    if (string.IsNullOrEmpty(savedId))
    {
        Debug.LogWarning("[VoxelObject] Saved ID is empty.", this);
        return;
    }

    objectId = savedId;
    GetComponent<AnimationTarget>()?.Bind(objectId);
}


    public void Initialize(VoxelModel model)
    {
        if (model == null) { Debug.LogError("[VoxelObject] Cannot initialize with a null VoxelModel.", this); return; }
        voxelModel = model;
        EnsureObjectId();
    }

    public bool TryGetVoxelColor(Vector3Int localCell, out Color color)
    {
        color = default;
        return voxelModel != null && voxelModel.TryGetVoxelColor(localCell, out color);
    }
}