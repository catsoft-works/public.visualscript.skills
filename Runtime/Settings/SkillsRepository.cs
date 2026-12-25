using System;

namespace VisualScript.Runtime.Skills
{
    [Serializable] [Repository(ID)]
    public class SkillsRepository : TRepository<SkillsRepository>
    {
        public const string ID = "vs.skills";

        // REPOSITORY PROPERTIES: -----------------------------------------------------------------

        public override string Id => ID;
    }
}
