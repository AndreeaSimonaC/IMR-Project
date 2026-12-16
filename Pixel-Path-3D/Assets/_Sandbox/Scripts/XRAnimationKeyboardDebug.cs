#if UNITY_EDITOR

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class XRAnimationKeyboardDebug : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AnimationManager manager;
    [SerializeField] private AnimationTimelineUI timelineUI;
    [SerializeField] private AnimationPanelController panelController;

    [Header("Debug")]
    [SerializeField] private bool logActions = true;

    private void Awake()
    {
        if (manager == null) manager = FindFirstObjectByType<AnimationManager>();
        if (timelineUI == null) timelineUI = FindFirstObjectByType<AnimationTimelineUI>();
        if (panelController == null) panelController = FindFirstObjectByType<AnimationPanelController>();
        if (manager == null) Debug.LogWarning("[Animation Debug] AnimationManager missing.", this);
        if (panelController == null) Debug.LogWarning("[Animation Debug] AnimationPanelController missing.", this);
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "Animation_Main") return;
        Keyboard k = Keyboard.current;
        if (k == null) return;

        bool shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
        if (!shift) return;

        if (panelController != null)
        {
            if (k.qKey.wasPressedThisFrame)
            {
                panelController.ToggleLeft();
                Log("Left Panel toggled");
            }

            if (k.eKey.wasPressedThisFrame)
            {
                panelController.ToggleRight();
                Log("Right Panel toggled");
            }
        }

        if (timelineUI != null)
        {
            if (k.digit4Key.wasPressedThisFrame)
            {
                timelineUI.NextClipsPage();
                Log("Next Clips Page");
            }

            if (k.digit5Key.wasPressedThisFrame)
            {
                timelineUI.PreviousClipsPage();
                Log("Previous Clips Page");
            }
        }

        if (manager == null) return;

        if (k.digit1Key.wasPressedThisFrame)
        {
            manager.CreateClip();
            Log($"Clip created | Total: {manager.Clips.Count}");
        }

        if (k.digit2Key.wasPressedThisFrame)
        {
            manager.DuplicateClip();
            Log($"Clip duplicated | Total: {manager.Clips.Count}");
        }

        if (k.digit3Key.wasPressedThisFrame)
        {
            manager.DeleteClip();
            Log($"Clip deleted | Total: {manager.Clips.Count}");
        }

        if (k.aKey.wasPressedThisFrame)
        {
            manager.AddKeyframe();
            Log($"Keyframe added | Total: {manager.CurrentClip?.keyframes.Count ?? 0}");
        }

        if (k.dKey.wasPressedThisFrame)
        {
            manager.DuplicateKeyframe();
            Log($"Keyframe duplicated | Total: {manager.CurrentClip?.keyframes.Count ?? 0}");
        }

        if (k.deleteKey.wasPressedThisFrame)
        {
            manager.DeleteKeyframe();
            Log($"Keyframe deleted | Total: {manager.CurrentClip?.keyframes.Count ?? 0}");
        }

        if (k.pKey.wasPressedThisFrame)
        {
            if (manager.IsPlaying) manager.Pause();
            else manager.Play();

            Log($"Playback: {(manager.IsPlaying ? "Playing" : "Paused")}");
        }

        if (k.sKey.wasPressedThisFrame)
        {
            manager.Stop();
            Log("Playback stopped");
        }

        if (k.leftArrowKey.wasPressedThisFrame)
        {
            manager.PreviousKeyframe();
            Log($"Previous Keyframe | Time: {manager.CurrentTime:0.00}s");
        }

        if (k.rightArrowKey.wasPressedThisFrame)
        {
            manager.NextKeyframe();
            Log($"Next Keyframe | Time: {manager.CurrentTime:0.00}s");
        }

        if (k.upArrowKey.wasPressedThisFrame)
        {
            manager.IncreaseDuration();
            Log($"Duration: {manager.CurrentClip?.duration:0.00}s");
        }

        if (k.downArrowKey.wasPressedThisFrame)
        {
            manager.DecreaseDuration();
            Log($"Duration: {manager.CurrentClip?.duration:0.00}s");
        }

        if (k.lKey.wasPressedThisFrame)
        {
            manager.ToggleLoop();
            Log($"Loop: {manager.CurrentClip?.loop}");
        }

        if (k.vKey.wasPressedThisFrame)
        {
            manager.CycleSpeed();
            Log($"Speed: {manager.CurrentClip?.playbackSpeed:0.##}x");
        }

        if (k.iKey.wasPressedThisFrame && manager.CurrentClip != null)
        {
            switch (manager.CurrentClip.interpolation)
            {
                case AnimationInterpolation.Step:
                    manager.SetLinear();
                    break;

                case AnimationInterpolation.Linear:
                    manager.SetSmooth();
                    break;

                case AnimationInterpolation.Smooth:
                    manager.SetStep();
                    break;
            }
            Log($"Interpolation: {manager.CurrentClip.interpolation}");
        }
    }

    private void Log(string message)
    {
        if (logActions) Debug.Log($"[Animation Debug] {message}", this);
    }
}

#endif