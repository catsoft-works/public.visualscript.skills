using System;
using UnityEditor;
using UnityEngine.UIElements;

namespace VisualScript.Editor.Skills
{
    internal class SkillsElement : VisualElement
    {
        private const string USS_PATH =
            "Packages/works.catsoft.visualscript-skills/Editor/StyleSheets/Skills.uss";

        private const string CLASS_INFO = "vs-skills-info";

        private const string CLASS_TARGET = "vs-skills-target";
        private const string CLASS_TARGET_INSTALLED = "vs-skills-target-installed";
        private const string CLASS_TARGET_OUTDATED = "vs-skills-target-outdated";

        private const string CLASS_STATUS = "vs-skills-target-status";
        private const string CLASS_STATUS_GLOW = "vs-skills-target-status-glow";
        private const string CLASS_STATUS_LIGHT = "vs-skills-target-status-light";

        private const string CLASS_NAME = "vs-skills-target-name";
        private const string CLASS_FOLDER = "vs-skills-target-folder";
        private const string CLASS_STATE = "vs-skills-target-state";
        private const string CLASS_BUTTON = "vs-skills-target-button";

        private const string TITLE = "Skills";

        private const string INFO_COUNT = "{0} skills match the packages installed in this project.";
        private const string INFO_MISSING = "The skills of this package could not be found.";

        private const string ASSISTANT_NAME = "Unity Assistant";
        private const string ASSISTANT_FOLDER = "auto-detected";

        private const string TIP_ASSISTANT_NAME = "Read by Unity AI Assistant";
        private const string TIP_ASSISTANT_FOLDER = "Read from this package. Allow each skill in Preferences > AI > Skills";

        private const string STATE_INSTALLED = "Installed";
        private const string STATE_OUTDATED = "Update available";
        private const string STATE_MODIFIED = "Changed on disk";

        private const string TIP_OUTDATED = "The skills of this package changed after the skills were copied";
        private const string TIP_MODIFIED = "Some of the copied files were edited or deleted";

        private const string BTN_INSTALL = "Install";
        private const string BTN_UPDATE = "Update";
        private const string BTN_REINSTALL = "Reinstall";
        private const string BTN_REMOVE = "Remove";

        private const int COUNT_UNKNOWN = -2;
        private const int COUNT_MISSING = -1;

        // MEMBERS: -------------------------------------------------------------------------------

        [NonSerialized] private readonly Label m_Count;
        [NonSerialized] private readonly VisualElement m_Content;

        [NonSerialized] private readonly SkillsState[] m_States;
        [NonSerialized] private int m_SkillsCount = COUNT_UNKNOWN;

        // CONSTRUCTOR: ---------------------------------------------------------------------------

        public SkillsElement()
        {
            this.LoadStyleSheet(USS_PATH);

            this.m_Count = CreateInfo(string.Empty);
            this.m_Content = new VisualElement();
            this.m_States = new SkillsState[SkillsManager.Targets.Length];

            this.Add(new Title(TITLE));
            this.Add(this.m_Count);
            this.Add(Space.CreateSmall());
            this.Add(this.m_Content);

            this.RegisterCallback<AttachToPanelEvent>(this.OnAttach);
            this.RegisterCallback<DetachFromPanelEvent>(this.OnDetach);
        }

        // CALLBACK METHODS: ----------------------------------------------------------------------

        private void OnAttach(AttachToPanelEvent eventAttach)
        {
            SkillsManager.EventChange -= this.Refresh;
            SkillsManager.EventChange += this.Refresh;

            EditorApplication.focusChanged -= this.OnFocus;
            EditorApplication.focusChanged += this.OnFocus;

            SkillsManager.Refresh();
        }

        private void OnDetach(DetachFromPanelEvent eventDetach)
        {
            SkillsManager.EventChange -= this.Refresh;
            EditorApplication.focusChanged -= this.OnFocus;
        }

        private void OnFocus(bool hasFocus)
        {
            if (hasFocus) SkillsManager.Refresh();
        }

        // PRIVATE METHODS: -----------------------------------------------------------------------

        private void Refresh(SkillsSource source)
        {
            if (!this.HasChanges(source)) return;

            this.m_Count.text = source.Exists
                ? string.Format(INFO_COUNT, source.SkillsCount)
                : INFO_MISSING;

            this.m_Content.Clear();
            this.m_Content.Add(CreateAssistantRow());

            foreach (SkillsTarget target in SkillsManager.Targets)
            {
                this.m_Content.Add(CreateRow(target, source));
            }
        }

        private bool HasChanges(SkillsSource source)
        {
            int skillsCount = source.Exists ? source.SkillsCount : COUNT_MISSING;

            bool hasChanges = this.m_SkillsCount != skillsCount;
            this.m_SkillsCount = skillsCount;

            for (int i = 0; i < this.m_States.Length; ++i)
            {
                SkillsState state = SkillsManager.Targets[i].State;

                hasChanges |= this.m_States[i] != state;
                this.m_States[i] = state;
            }

            return hasChanges;
        }

        // PRIVATE STATIC METHODS: ----------------------------------------------------------------

        private static VisualElement CreateAssistantRow()
        {
            VisualElement row = new VisualElement();
            row.AddToClassList(CLASS_TARGET);
            row.AddToClassList(CLASS_TARGET_INSTALLED);

            Button remove = CreateButton(BTN_REMOVE, null);
            remove.SetEnabled(false);

            row.Add(CreateStatus());
            row.Add(CreateLabel(ASSISTANT_NAME, TIP_ASSISTANT_NAME, CLASS_NAME));
            row.Add(CreateLabel(ASSISTANT_FOLDER, TIP_ASSISTANT_FOLDER, CLASS_FOLDER));
            row.Add(CreateLabel(STATE_INSTALLED, string.Empty, CLASS_STATE));
            row.Add(remove);

            return row;
        }

        private static VisualElement CreateRow(SkillsTarget target, SkillsSource source)
        {
            SkillsState state = target.State;

            bool isInstalled = state != SkillsState.NotInstalled;
            bool isOutdated = state == SkillsState.Outdated || state == SkillsState.Modified;

            VisualElement row = new VisualElement();
            row.AddToClassList(CLASS_TARGET);
            row.EnableInClassList(CLASS_TARGET_INSTALLED, isInstalled);
            row.EnableInClassList(CLASS_TARGET_OUTDATED, isOutdated);

            row.Add(CreateStatus());
            row.Add(CreateLabel(target.Name, target.Description, CLASS_NAME));
            row.Add(CreateLabel(target.Folder, target.Location, CLASS_FOLDER));

            switch (state)
            {
                case SkillsState.NotInstalled:
                    if (source.SkillsCount == 0) break;
                    row.Add(CreateButton(BTN_INSTALL, () => SkillsManager.Install(target)));
                    break;

                case SkillsState.Installed:
                    row.Add(CreateLabel(STATE_INSTALLED, string.Empty, CLASS_STATE));
                    row.Add(CreateButton(BTN_REMOVE, () => SkillsManager.Remove(target)));
                    break;

                case SkillsState.Outdated:
                    row.Add(CreateLabel(STATE_OUTDATED, TIP_OUTDATED, CLASS_STATE));
                    row.Add(CreateButton(BTN_UPDATE, () => SkillsManager.Install(target)));
                    row.Add(CreateButton(BTN_REMOVE, () => SkillsManager.Remove(target)));
                    break;

                case SkillsState.Modified:
                    row.Add(CreateLabel(STATE_MODIFIED, TIP_MODIFIED, CLASS_STATE));
                    row.Add(CreateButton(BTN_REINSTALL, () => SkillsManager.Install(target)));
                    row.Add(CreateButton(BTN_REMOVE, () => SkillsManager.Remove(target)));
                    break;
            }

            return row;
        }

        private static VisualElement CreateStatus()
        {
            VisualElement status = new VisualElement();
            status.AddToClassList(CLASS_STATUS);

            VisualElement glow = new VisualElement();
            glow.AddToClassList(CLASS_STATUS_GLOW);

            VisualElement light = new VisualElement();
            light.AddToClassList(CLASS_STATUS_LIGHT);

            status.Add(glow);
            status.Add(light);

            return status;
        }

        private static Label CreateInfo(string text)
        {
            Label info = new Label(text);
            info.AddToClassList(CLASS_INFO);

            return info;
        }

        private static Label CreateLabel(string text, string tooltip, string className)
        {
            Label label = new Label(text)
            {
                tooltip = tooltip
            };

            label.AddToClassList(className);
            return label;
        }

        private static Button CreateButton(string text, Action action)
        {
            Button button = new Button(action)
            {
                text = text
            };

            button.AddToClassList(CLASS_BUTTON);
            return button;
        }
    }
}