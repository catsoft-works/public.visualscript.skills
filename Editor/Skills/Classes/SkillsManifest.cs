using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VisualScript.Editor.Skills
{
    [Serializable]
    internal class SkillsManifest
    {
        private const string FILE_NAME = ".visualscript-skills.json";

        // EXPOSED MEMBERS: -----------------------------------------------------------------------

        [SerializeField] public string package;
        [SerializeField] public string version;
        [SerializeField] public SkillsFile[] files = Array.Empty<SkillsFile>();

        // CONSTRUCTORS: --------------------------------------------------------------------------

        public SkillsManifest()
        { }

        public SkillsManifest(string package, string version, SkillsFile[] files)
        {
            this.package = package;
            this.version = version;
            this.files = files;
        }

        // PUBLIC METHODS: ------------------------------------------------------------------------

        public void Write(string folder)
        {
            Directory.CreateDirectory(folder);

            string json = EditorJsonUtility.ToJson(this, true);
            File.WriteAllText(GetPath(folder), json + "\n");
        }

        // PUBLIC STATIC METHODS: -----------------------------------------------------------------

        public static bool TryRead(string folder, out SkillsManifest manifest)
        {
            manifest = new SkillsManifest();

            string path = GetPath(folder);
            if (!File.Exists(path)) return false;

            try
            {
                EditorJsonUtility.FromJsonOverwrite(File.ReadAllText(path), manifest);
            }
            catch (ArgumentException)
            {
                manifest = new SkillsManifest();
                return false;
            }

            manifest.files = manifest.files != null
                ? Array.FindAll(manifest.files, file => file != null && file.IsValid)
                : Array.Empty<SkillsFile>();

            return manifest.files.Length != 0;
        }

        public static void Delete(string folder)
        {
            string path = GetPath(folder);
            if (File.Exists(path)) File.Delete(path);
        }

        // PRIVATE STATIC METHODS: ----------------------------------------------------------------

        private static string GetPath(string folder)
        {
            return Path.Combine(folder, FILE_NAME);
        }
    }
}
