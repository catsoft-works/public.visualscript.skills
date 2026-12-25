using System;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using VisualScript.Runtime.Skills;

namespace VisualScript.Editor.Skills
{
    internal static class SkillsManager
    {
        [field: NoAutoStaticsCleanup]
        public static readonly SkillsTarget[] Targets =
        {
            new SkillsTarget(
                "Claude Code",
                ".claude/skills",
                "Read by Claude Code"
            ),
            new SkillsTarget(
                "Agents",
                ".agents/skills",
                "Read by Codex, Cursor, GitHub Copilot and other coding agents that follow the Agent Skills standard"
            ),
            new SkillsTarget(
                "Cursor",
                ".cursor/skills",
                "Read by Cursor. Also reads .agents/skills and .claude/skills"
            ),
            new SkillsTarget(
                "GitHub Copilot",
                ".github/skills",
                "Read by GitHub Copilot. Also reads .agents/skills and .claude/skills"
            )
        };

        // CONSTANTS: -----------------------------------------------------------------------------

        private const string DIALOG_TITLE = "Skills";
        private const string DIALOG_CANCEL = "Cancel";

        private const string DIALOG_INSTALL =
            "{0} file(s) in {1} were changed or were not installed from here. Continuing replaces them.";

        private const string DIALOG_INSTALL_OK = "Replace";

        private const string DIALOG_REMOVE =
            "{0} file(s) in {1} were changed after they were installed. Continuing deletes them.";

        private const string DIALOG_REMOVE_OK = "Delete";

        private const string ERROR = "Could not change the skills in {0}: {1}";

        // PROPERTIES: ----------------------------------------------------------------------------

        private static bool HasUpdates
        {
            get => SessionState.GetBool(SkillsAsset.KEY_HAS_UPDATES, false);
            set => SessionState.SetBool(SkillsAsset.KEY_HAS_UPDATES, value);
        }

        // EVENTS: --------------------------------------------------------------------------------

        [NoAutoStaticsCleanup] public static event Action<SkillsSource> EventChange;

        // INIT METHODS: --------------------------------------------------------------------------

        [InitializeOnLoadMethod]
        private static void InitializeOnLoad()
        {
            if (Application.isBatchMode) return;
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;

            Events.registeredPackages += OnRegisteredPackages;
            EditorApplication.delayCall += Refresh;
        }

        // PUBLIC METHODS: ------------------------------------------------------------------------

        public static void Refresh()
        {
            SkillsSource source = SkillsSource.Read();
            bool hasUpdates = false;

            foreach (SkillsTarget target in Targets)
            {
                target.Refresh(source);
                hasUpdates |= target.State == SkillsState.Outdated;
            }

            if (hasUpdates != HasUpdates)
            {
                HasUpdates = hasUpdates;
                SkillsAsset.EditorChange();
            }

            EventChange?.Invoke(source);
        }

        public static void Install(SkillsTarget target)
        {
            SkillsSource source = SkillsSource.Read();
            if (!source.Exists) return;

            int conflicts = target.GetInstallConflicts(source);
            if (!Confirm(DIALOG_INSTALL, DIALOG_INSTALL_OK, conflicts, target)) return;

            Run(target, () => target.Install(source));
        }

        public static void Remove(SkillsTarget target)
        {
            int conflicts = target.GetRemoveConflicts();
            if (!Confirm(DIALOG_REMOVE, DIALOG_REMOVE_OK, conflicts, target)) return;

            Run(target, target.Remove);
        }

        // PRIVATE METHODS: -----------------------------------------------------------------------

        private static bool Confirm(string message, string accept, int conflicts, SkillsTarget target)
        {
            if (conflicts == 0) return true;

            return EditorUtility.DisplayDialog(
                DIALOG_TITLE,
                string.Format(message, conflicts, target.Folder),
                accept,
                DIALOG_CANCEL
            );
        }

        private static void Run(SkillsTarget target, Action action)
        {
            try
            {
                action.Invoke();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogError(string.Format(ERROR, target.Folder, exception.Message));
            }
            finally
            {
                Refresh();
            }
        }

        // CALLBACK METHODS: ----------------------------------------------------------------------

        private static void OnRegisteredPackages(PackageRegistrationEventArgs args)
        {
            Refresh();
        }
    }
}