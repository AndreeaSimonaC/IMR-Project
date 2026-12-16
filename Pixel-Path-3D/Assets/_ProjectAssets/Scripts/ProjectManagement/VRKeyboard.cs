using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class VRKeyboard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject keyPrefab;
    [SerializeField] private TMP_InputField targetInput;
    [SerializeField] private GameObject projectNamePanel;
    [SerializeField] private AnimationManager animationManager;

    [Header("Layout")]
    [SerializeField] private float keySpacingX = 0.085f;
    [SerializeField] private float keySpacingY = 0.085f;
    [SerializeField] private float keyScale = 0.12f;
    [SerializeField] private Vector3 keyRotation = new(0f, 90f, 0f);
    [SerializeField] private int maxCharacters = 40;

    [Header("Special Keys")]
    [SerializeField] private float specialKeyWidth = 1.5f;
    [SerializeField] private float spaceKeyWidth = 1.8f;
    [SerializeField] private float specialKeyFontSize = 4f;

    [Header("Events")]
    [SerializeField] private UnityEvent<string> onSubmitted = new();

    private readonly List<GameObject> keys = new();
    private readonly Dictionary<string, TMP_Text> keyLabels = new();
    private bool uppercase = true;
    private bool renameMode;
    private string renameText;
    private TMP_Text renameLabel;
    private bool replaceOnFirstKey;
    private void Start()
    {
        CreateRow("QWERTYUIOP", 0);
        CreateRow("ASDFGHJKL", 1);
        CreateRow("ZXCVBNM", 2);
        CreateKey("SHIFT", -3.6f * keySpacingX, -3f * keySpacingY);
        CreateKey("SPACE", -1.2f * keySpacingX, -3f * keySpacingY);
        CreateKey("BACK", 1.2f * keySpacingX, -3f * keySpacingY);
        CreateKey("ENTER", 3.6f * keySpacingX, -3f * keySpacingY);

        UpdateKeyLabels();
        UpdateVisibility();
    }

    private void LateUpdate() { UpdateVisibility(); }

    private void UpdateVisibility()
    {
        bool visible = animationManager != null ? renameMode : projectNamePanel != null && projectNamePanel.activeInHierarchy;
        foreach (GameObject key in keys)
            if (key != null && key.activeSelf != visible) key.SetActive(visible);
    }

    private void CreateRow(string letters, int row)
    {
        float startX = -(letters.Length - 1) * keySpacingX * 0.5f;
        for (int i = 0; i < letters.Length; i++) CreateKey(letters[i].ToString(), startX + i * keySpacingX, -row * keySpacingY);
    }

    private void CreateKey(string key, float x, float y)
    {
        if (keyPrefab == null) return;

        GameObject button = Instantiate(keyPrefab, transform);

        button.name = $"Key_{key}";
        button.transform.localPosition = new Vector3(x, y, 0f);
        button.transform.localRotation = Quaternion.Euler(keyRotation);
        button.transform.localScale = Vector3.one * keyScale;

        bool isSpecial = key.Length > 1;

        if (isSpecial)
        {
            float width = key == "SPACE" ? spaceKeyWidth : specialKeyWidth;
            ResizeOutline(button, width);
        }

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

        if (label != null)
        {
            label.text = key;
            label.enableAutoSizing = true;
            label.fontSizeMin = 1f;
            label.fontSizeMax = isSpecial ? specialKeyFontSize : 6f;
            label.alignment = TextAlignmentOptions.Center;

            keyLabels[key] = label;
        }

        XRSimpleInteractable interactable = button.GetComponent<XRSimpleInteractable>();

        if (interactable != null)
        {
            string capturedKey = key;
            interactable.selectEntered.AddListener(_ =>
            {
                Debug.Log($"[VRKeyboard] Pressed: {capturedKey}");
                PressKey(capturedKey);
            });
        }
        else { Debug.LogError($"[VRKeyboard] Missing XR Simple Interactable: {key}"); }

        button.SetActive(true);
        keys.Add(button);
    }

    private void ResizeOutline(GameObject button, float multiplier)
    {
        Transform outline = button.transform.Find("ButtonGreen_Outline");

        if (outline != null)
        {
            Vector3 scale = outline.localScale;
            scale.x *= multiplier;
            outline.localScale = scale;
        }

        BoxCollider box = button.GetComponent<BoxCollider>();

        if (box != null)
        {
            Vector3 size = box.size;
            size.z *= multiplier;
            box.size = size;
        }
    }

    private void UpdateKeyLabels()
    {
        foreach (var pair in keyLabels)
        {
            if (pair.Key.Length != 1) continue;
            pair.Value.text = uppercase ? pair.Key.ToUpperInvariant() : pair.Key.ToLowerInvariant();
        }
    }
    public void OpenForRename()
    {
        if (animationManager == null || animationManager.CurrentClip == null) return;

        string id = animationManager.CurrentClip.clipId;
        renameLabel = null;

        foreach (var item in FindObjectsByType<AnimationClipItemUI>(FindObjectsSortMode.None))
        {
            if (item.ClipId != id) continue;
            renameLabel = item.NameText;
            break;
        }

        if (renameLabel == null)
        {
            Debug.LogWarning("[VRKeyboard] Selected clip label not found.");
            return;
        }

        renameText = animationManager.CurrentClip.name;
        replaceOnFirstKey = true;
        renameMode = true;
        renameLabel.text = renameText;
        UpdateVisibility();
    }

    public void PressKey(string key)
    {
        if (key == "SHIFT")
        {
            uppercase = !uppercase;
            UpdateKeyLabels();
            Debug.Log($"[VRKeyboard] Uppercase: {uppercase}");
            return;
        }

        if (key == "ENTER") { ConfirmInput(); return; }

        if (renameMode)
        {
            string value = renameText;
            if (replaceOnFirstKey)
            {
                if (key != "BACK") value = "";
                replaceOnFirstKey = false;
            }
            if (key == "BACK") { if (value.Length > 0) value = value.Substring(0, value.Length - 1); }
            else if (value.Length < maxCharacters)
            {
                if (key == "SPACE") value += " ";
                else value += uppercase ? key.ToUpperInvariant() : key.ToLowerInvariant();
            }

            renameText = value;
            if (renameLabel != null) renameLabel.text = renameText;
            return;
        }

        if (targetInput == null) return;

        string input = targetInput.text;

        if (key == "BACK") { if (input.Length > 0) input = input.Substring(0, input.Length - 1); }
        else if (input.Length < maxCharacters)
        {
            if (key == "SPACE") input += " ";
            else input += uppercase ? key.ToUpperInvariant() : key.ToLowerInvariant();
        }
        targetInput.text = input;
    }

    private void ConfirmInput()
    {
        string value = renameMode ? renameText.Trim() : GetText();
        if (string.IsNullOrWhiteSpace(value))
        {
            Debug.LogWarning("[VRKeyboard] Name cannot be empty.");
            return;
        }

        if (renameMode)
        {
            onSubmitted.Invoke(value);
            renameMode = false;
            renameLabel = null;
            UpdateVisibility();
        }
        else
        {
            targetInput.DeactivateInputField();
            onSubmitted.Invoke(value);
        }
    }

    public string GetText() { return targetInput != null ? targetInput.text.Trim() : ""; }
    public void ClearText() { if (targetInput != null) targetInput.text = ""; }
}