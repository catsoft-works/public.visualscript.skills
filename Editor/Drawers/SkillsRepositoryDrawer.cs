using UnityEditor;
using UnityEngine.UIElements;
using VisualScript.Runtime.Skills;

namespace VisualScript.Editor.Skills
{
    [CustomPropertyDrawer(typeof(SkillsRepository))]
    public class SkillsRepositoryDrawer : PropertyDrawer
    {
        // PAINT METHODS: -------------------------------------------------------------------------

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            return new SkillsElement();
        }
    }
}
