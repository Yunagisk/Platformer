using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
internal static class AnimatorTransitionDefaults
{
    // Assets/Animations/Player.controller。按 GUID 记录，移动或重命名后仍生效。
    private const string PlayerGuid = "2844fd3f27fc81949846bda164cacbb5";
    private const string MenuPath = "Tools/Animator 过渡默认值/对所选 Controller 启用";
    private static readonly HashSet<int> ExistingOnEnable = new HashSet<int>();
    private static int undoRedoGroup = -1;

    static AnimatorTransitionDefaults()
    {
        ObjectChangeEvents.changesPublished += OnChanges;
        // 撤销删除和重做创建也会发出 CreateAssetObject，发布时 isProcessing 可能已恢复为 false。
        Undo.undoRedoPerformed += () => undoRedoGroup = Undo.GetCurrentGroup();
    }

    private static string Key(string guid) => $"AnimatorTransitionDefaults.{Application.dataPath}.{guid}";

    private static bool IsEnabled(string guid) => EditorPrefs.GetBool(Key(guid), guid == PlayerGuid);

    private static string SelectedGuid()
    {
        if (!(Selection.activeObject is AnimatorController controller)) return null;
        string path = AssetDatabase.GetAssetPath(controller);
        return path.StartsWith("Assets/", StringComparison.Ordinal) ? AssetDatabase.AssetPathToGUID(path) : null;
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateToggle()
    {
        string guid = SelectedGuid();
        Menu.SetChecked(MenuPath, guid != null && IsEnabled(guid));
        return guid != null && !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem(MenuPath, false, 2011)]
    private static void Toggle()
    {
        string guid = SelectedGuid();
        if (guid == null) return;

        bool enabled = !IsEnabled(guid);
        if (enabled)
        {
            // 启用前刚建的箭头可能尚未发布事件。只在开启时读取所选 Controller 一次。
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
            {
                if (asset is AnimatorStateTransition) ExistingOnEnable.Add(asset.GetInstanceID());
            }
        }

        EditorPrefs.SetBool(Key(guid), enabled);
        Menu.SetChecked(MenuPath, enabled);
    }

    private static void OnChanges(ref ObjectChangeEventStream changes)
    {
        bool restoring = Undo.isProcessing || Undo.GetCurrentGroup() == undoRedoGroup;
        undoRedoGroup = -1;
        if (restoring || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;

        for (int i = 0; i < changes.length; i++)
        {
            if (changes.GetEventType(i) != ObjectChangeKind.CreateAssetObject) continue;
            changes.GetCreateAssetObjectEvent(i, out var created);
            if (ExistingOnEnable.Contains(created.instanceId) ||
                !(EditorUtility.InstanceIDToObject(created.instanceId) is AnimatorStateTransition transition) ||
                transition.isExit || transition.destinationState == null || transition.destinationStateMachine != null ||
                !IsEnabled(created.guid.ToString())) continue;

            ApplyToNewTransition(ref changes, created.guid, transition);
        }

        ExistingOnEnable.Clear();
    }

    private static void ApplyToNewTransition(ref ObjectChangeEventStream changes, GUID guid,
        AnimatorStateTransition transition)
    {
        // 原生连线会同时修改起点的过渡列表。只核对此次事件中的起点，不扫描项目。
        for (int i = 0; i < changes.length; i++)
        {
            if (changes.GetEventType(i) != ObjectChangeKind.ChangeAssetObjectProperties) continue;
            changes.GetChangeAssetObjectPropertiesEvent(i, out var changed);
            if (changed.guid != guid) continue;

            var source = EditorUtility.InstanceIDToObject(changed.instanceId);
            bool anyState = source is AnimatorStateMachine machine &&
                            Array.IndexOf(machine.anyStateTransitions, transition) >= 0;
            if (!anyState && (!(source is AnimatorState state) ||
                              Array.IndexOf(state.transitions, transition) < 0)) continue;

            // Unity 已为新对象登记创建撤销，不额外添加撤销步骤或保存其他资源。
            transition.duration = 0f;
            transition.hasExitTime = false;
            if (anyState) transition.canTransitionToSelf = false;
            EditorUtility.SetDirty(transition);
            return;
        }
    }
}
