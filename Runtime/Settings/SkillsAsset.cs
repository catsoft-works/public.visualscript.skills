using VisualScript.Icons;

namespace VisualScript.Runtime.Skills
{
    public class SkillsAsset : TAsset<SkillsRepository>
    {
        public const string KEY_HAS_UPDATES = "vs:skills-has-updates";

        // PROPERTIES: ----------------------------------------------------------------------------

        public override IIcon Icon
        {
            get
            {
                #if UNITY_EDITOR

                return UnityEditor.SessionState.GetBool(KEY_HAS_UPDATES, false)
                    ? new IconRobot(ColorTheme.Type.TextLight, new BadgeNotification())
                    : new IconRobot(ColorTheme.Type.TextLight);

                #else

                return new IconRobot(ColorTheme.Type.TextLight);

                #endif
            }
        }

        public override string Name => "Skills";

        public override int Priority => 98;
    }
}