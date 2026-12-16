using UnityEngine;

public class AnimationTarget : MonoBehaviour
{
    [SerializeField] private string objectId;
    [SerializeField] private AnimationManager manager;

    public string ObjectId => objectId;
    private void OnEnable() { Register(); }

public void Bind(string id)
{
    if (string.IsNullOrWhiteSpace(id))
    {
        Debug.LogWarning("[AnimationTarget] Invalid object ID.", this);
        return;
    }

    if (manager != null && objectId != id) manager.UnregisterTarget(this);
    objectId = id;
    Register();
}

public void SetManager(AnimationManager animationManager)
{
    if (manager != null && manager != animationManager) manager.UnregisterTarget(this);
    manager = animationManager;
    Register();
}



    private void Register()
    {
        if (manager == null || string.IsNullOrEmpty(objectId)) return;
        manager.RegisterTarget(this);
    }

    private void OnDisable()
    {
        if (manager != null) manager.UnregisterTarget(this);
    }
}