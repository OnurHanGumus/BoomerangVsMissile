using Controllers.UI;
using Data.UnityObject;
using Enums;
using UnityEditor;
using UnityEngine;

public class LevelSelectionAnimationPreviewWindow : EditorWindow
{
    private static readonly string[] TransitionNames = { "Glide", "Fade", "Pop", "Cascade" };
    private static readonly string[] TransitionDescriptions =
    {
        "Tiles glide in one by one from the side you navigate toward.",
        "Tiles fade in one by one while the grid stays still.",
        "Tiles pop into place one by one with a small bounce.",
        "Visible rows fade in from top to bottom."
    };

    [SerializeField] private int previewIndex = -1;
    private CD_UI _uiSettings;
    private LevelSelectionPanelController _panel;
    private LevelSelectionButtonController _entryButton;
    private CanvasGroup _startPanel;

    [MenuItem("Tools/UI/Level Selection Animations")]
    public static void OpenWindow()
    {
        GetWindow<LevelSelectionAnimationPreviewWindow>("Level Selection Animations").Show();
    }

    private void OnEnable()
    {
        minSize = new Vector2(370f, 190f);
        _uiSettings = Resources.Load<CD_UI>(CD_UI.ResourcePath);
        if (previewIndex < 0 || previewIndex >= TransitionNames.Length)
        {
            previewIndex = GetTransitionIndex(_uiSettings.Data.LevelSelectionTransition);
        }

        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        ConnectToPlayMode();
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }

    private void OnFocus()
    {
        ConnectToPlayMode();
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        ConnectToPlayMode();
        Repaint();
    }

    private void ConnectToPlayMode()
    {
        if (EditorApplication.isPlaying)
        {
            _panel = FindFirstObjectByType<LevelSelectionPanelController>();
            _entryButton = FindFirstObjectByType<LevelSelectionButtonController>();
            if (_entryButton)
            {
                _startPanel = _entryButton.GetComponentInParent<UIPanelAnimator>().GetComponent<CanvasGroup>();
            }
        }
    }

    private void OnGUI()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Page transition", EditorStyles.boldLabel);
            int selectedIndex = GUILayout.Toolbar(previewIndex, TransitionNames, GUILayout.Height(26f));
            if (selectedIndex != previewIndex)
            {
                previewIndex = selectedIndex;
                if (EditorApplication.isPlaying && _panel && _panel.PanelCanvasGroup.interactable)
                {
                    _panel.ReplayPageTransition((LevelSelectionPageTransition)previewIndex);
                }
            }
            EditorGUILayout.LabelField(TransitionDescriptions[previewIndex], EditorStyles.wordWrappedLabel);
        }

        EditorGUILayout.Space(6f);

        LevelSelectionPageTransition candidate = (LevelSelectionPageTransition)previewIndex;
        DrawPreviewControls(candidate);

        EditorGUILayout.Space(10f);
        LevelSelectionPageTransition savedTransition = _uiSettings.Data.LevelSelectionTransition;
        EditorGUILayout.LabelField("Game default", TransitionNames[GetTransitionIndex(savedTransition)]);
        using (new EditorGUI.DisabledScope(candidate == savedTransition))
        {
            if (GUILayout.Button("Save as Game Default", GUILayout.Height(24f)))
            {
                SaveDefault(candidate);
            }
        }
    }

    private void DrawPreviewControls(LevelSelectionPageTransition candidate)
    {
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode in MainScene to preview on the game's level grid.", MessageType.Info);
            return;
        }

        if (!_panel || !_entryButton)
        {
            EditorGUILayout.HelpBox("Open MainScene in Play Mode to load Level Selection.", MessageType.Info);
            return;
        }

        if (!_panel.PanelCanvasGroup.interactable)
        {
            if (!_startPanel.interactable)
            {
                EditorGUILayout.HelpBox("Return to the main menu to open Level Selection.", MessageType.Info);
                return;
            }

            if (GUILayout.Button("Open Level Selection", GUILayout.Height(26f)))
            {
                _entryButton.OnButtonClicked();
                Repaint();
            }
            return;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            DrawPageButton("Previous", -1, candidate);
            if (GUILayout.Button("Replay", GUILayout.Height(26f)))
            {
                _panel.ReplayPageTransition(candidate);
            }
            DrawPageButton("Next", 1, candidate);
        }
    }

    private void DrawPageButton(string label, int direction, LevelSelectionPageTransition candidate)
    {
        using (new EditorGUI.DisabledScope(!_panel.CanPreviewPageChange(direction)))
        {
            if (GUILayout.Button(label, GUILayout.Height(26f)))
            {
                _panel.PreviewPageChange(direction, candidate);
            }
        }
    }

    private void SaveDefault(LevelSelectionPageTransition candidate)
    {
        Undo.RecordObject(_uiSettings, "Change Level Selection Animation");
        _uiSettings.Data.LevelSelectionTransition = candidate;
        EditorUtility.SetDirty(_uiSettings);
        AssetDatabase.SaveAssetIfDirty(_uiSettings);
    }

    private static int GetTransitionIndex(LevelSelectionPageTransition transition)
    {
        int index = (int)transition;
        return index >= 0 && index < TransitionNames.Length ? index : (int)LevelSelectionPageTransition.Glide;
    }
}
