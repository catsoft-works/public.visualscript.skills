using System;
using System.Collections.Generic;
using System.IO;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace VisualScript.Editor.Skills
{
    internal class SkillsSource
    {
        private const string FOLDER = "AIAssistantSkills";
        private const string FILE_SKILL = "SKILL.md";

        private const string FRONTMATTER = "---";
        private const string KEY_REQUIRED_PACKAGES = "required_packages:";

        private const string EXTENSION_META = ".meta";
        private const char PREFIX_HIDDEN = '.';
        private const char SEPARATOR = '/';

        // MEMBERS: -------------------------------------------------------------------------------

        [NonSerialized] private readonly string m_Package;
        [NonSerialized] private readonly string m_Version;
        [NonSerialized] private readonly string m_Location;

        [NonSerialized] private readonly int m_SkillsCount;
        [NonSerialized] private readonly SkillsFile[] m_Files;

        // PROPERTIES: ----------------------------------------------------------------------------

        public string Package => this.m_Package;
        public string Version => this.m_Version;
        public string Location => this.m_Location;

        public bool Exists => this.m_Location != null;

        public int SkillsCount => this.m_SkillsCount;
        public SkillsFile[] Files => this.m_Files;

        // CONSTRUCTORS: --------------------------------------------------------------------------

        private SkillsSource()
        {
            this.m_Files = Array.Empty<SkillsFile>();
        }

        private SkillsSource(PackageInfo package, string location, int skillsCount, SkillsFile[] files)
        {
            this.m_Package = package.name;
            this.m_Version = package.version;
            this.m_Location = location;

            this.m_SkillsCount = skillsCount;
            this.m_Files = files;
        }

        // PUBLIC STATIC METHODS: -----------------------------------------------------------------

        public static SkillsSource Read()
        {
            PackageInfo package = PackageInfo.FindForAssembly(typeof(SkillsSource).Assembly);
            if (package == null) return new SkillsSource();

            string location = Path.Combine(package.resolvedPath, FOLDER);
            if (!Directory.Exists(location)) return new SkillsSource();

            string[] folders = Directory.GetDirectories(location);
            Array.Sort(folders, StringComparer.Ordinal);

            List<SkillsFile> files = new List<SkillsFile>();
            int skillsCount = 0;

            foreach (string folder in folders)
            {
                string skill = Path.Combine(folder, FILE_SKILL);

                if (!File.Exists(skill)) continue;
                if (!HasRequiredPackages(skill)) continue;

                skillsCount += 1;
                CollectFiles(location, folder, files);
            }

            return new SkillsSource(package, location, skillsCount, files.ToArray());
        }

        // PRIVATE STATIC METHODS: ----------------------------------------------------------------

        private static void CollectFiles(string location, string folder, List<SkillsFile> files)
        {
            string[] paths = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
            Array.Sort(paths, StringComparer.Ordinal);

            foreach (string path in paths)
            {
                string relative = path.Substring(location.Length + 1).Replace('\\', SEPARATOR);
                if (IsIgnored(relative)) continue;

                files.Add(new SkillsFile(relative, SkillsFile.GetHash(path)));
            }
        }

        private static bool IsIgnored(string relative)
        {
            if (relative.EndsWith(EXTENSION_META, StringComparison.OrdinalIgnoreCase)) return true;

            foreach (string segment in relative.Split(SEPARATOR))
            {
                if (segment.Length != 0 && segment[0] == PREFIX_HIDDEN) return true;
            }

            return false;
        }

        private static bool HasRequiredPackages(string skill)
        {
            using StreamReader reader = new StreamReader(skill);

            string first = reader.ReadLine();
            if (first == null || first.TrimEnd() != FRONTMATTER) return true;

            bool isRequiredPackages = false;

            while (reader.ReadLine() is { } line)
            {
                string text = line.TrimEnd();

                if (text == FRONTMATTER) break;
                if (text.Length == 0) continue;

                if (!char.IsWhiteSpace(text[0]))
                {
                    isRequiredPackages = text == KEY_REQUIRED_PACKAGES;
                    continue;
                }

                if (!isRequiredPackages) continue;

                int separator = text.IndexOf(':');
                if (separator < 0) continue;

                string package = text.Substring(0, separator).Trim().Trim('"', '\'');
                if (package.Length == 0) continue;

                if (PackageInfo.FindForPackageName(package) == null) return false;
            }

            return true;
        }
    }
}
