using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VisualScript.Editor.Skills
{
    internal class SkillsTarget
    {
        private const char SEPARATOR = '/';

        // PROPERTIES: ----------------------------------------------------------------------------

        [field: NonSerialized] public string Name { get; }
        [field: NonSerialized] public string Folder { get; }
        [field: NonSerialized] public string Description { get; }

        [field: NonSerialized] public SkillsState State { get; private set; }

        public string Location => Path.Combine(
            ProjectPath,
            this.Folder.Replace(SEPARATOR, Path.DirectorySeparatorChar)
        );

        private static string ProjectPath => Path.GetDirectoryName(Application.dataPath);

        // CONSTRUCTOR: ---------------------------------------------------------------------------

        public SkillsTarget(string name, string folder, string description)
        {
            this.Name = name;
            this.Folder = folder;
            this.Description = description;
        }

        // PUBLIC METHODS: ------------------------------------------------------------------------

        public void Refresh(SkillsSource source)
        {
            this.State = this.GetState(source);
        }

        public int GetInstallConflicts(SkillsSource source)
        {
            string location = this.Location;
            SkillsManifest.TryRead(location, out SkillsManifest manifest);

            Dictionary<string, string> installed = ToDictionary(manifest.files);
            Dictionary<string, string> incoming = ToDictionary(source.Files);

            int conflicts = 0;

            foreach (SkillsFile file in source.Files)
            {
                string path = file.GetPath(location);
                if (!File.Exists(path)) continue;

                string current = SkillsFile.GetHash(path);
                if (current == file.hash) continue;

                bool isKnown = installed.TryGetValue(file.path, out string known);
                if (isKnown && known == current) continue;

                conflicts += 1;
            }

            foreach (SkillsFile file in manifest.files)
            {
                if (incoming.ContainsKey(file.path)) continue;
                if (IsChanged(file, location)) conflicts += 1;
            }

            return conflicts;
        }

        public int GetRemoveConflicts()
        {
            string location = this.Location;
            SkillsManifest.TryRead(location, out SkillsManifest manifest);

            int conflicts = 0;

            foreach (SkillsFile file in manifest.files)
            {
                if (IsChanged(file, location)) conflicts += 1;
            }

            return conflicts;
        }

        public void Install(SkillsSource source)
        {
            if (source.Files.Length == 0)
            {
                this.Remove();
                return;
            }

            string location = this.Location;
            SkillsManifest.TryRead(location, out SkillsManifest previous);

            Dictionary<string, string> incoming = ToDictionary(source.Files);

            foreach (SkillsFile file in previous.files)
            {
                if (incoming.ContainsKey(file.path)) continue;
                DeleteFile(file.GetPath(location), location);
            }

            foreach (SkillsFile file in source.Files)
            {
                string path = file.GetPath(location);
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? string.Empty);

                byte[] bytes = File.ReadAllBytes(file.GetPath(source.Location));
                File.WriteAllBytes(path, bytes);
            }

            SkillsManifest manifest = new SkillsManifest(source.Package, source.Version, source.Files);
            manifest.Write(location);
        }

        public void Remove()
        {
            string location = this.Location;
            SkillsManifest.TryRead(location, out SkillsManifest manifest);

            foreach (SkillsFile file in manifest.files)
            {
                DeleteFile(file.GetPath(location), location);
            }

            SkillsManifest.Delete(location);
            DeleteEmptyFolders(location, ProjectPath);
        }

        // PRIVATE METHODS: -----------------------------------------------------------------------

        private SkillsState GetState(SkillsSource source)
        {
            string location = this.Location;

            bool isInstalled = SkillsManifest.TryRead(location, out SkillsManifest manifest);
            if (!isInstalled) return SkillsState.NotInstalled;

            if (source.Exists && !IsSame(manifest.files, source.Files)) return SkillsState.Outdated;

            foreach (SkillsFile file in manifest.files)
            {
                string path = file.GetPath(location);

                if (!File.Exists(path)) return SkillsState.Modified;
                if (SkillsFile.GetHash(path) != file.hash) return SkillsState.Modified;
            }

            return SkillsState.Installed;
        }

        // PRIVATE STATIC METHODS: ----------------------------------------------------------------

        private static bool IsSame(SkillsFile[] installed, SkillsFile[] incoming)
        {
            Dictionary<string, string> hashes = ToDictionary(installed);
            if (hashes.Count != incoming.Length) return false;

            foreach (SkillsFile file in incoming)
            {
                if (!hashes.TryGetValue(file.path, out string hash)) return false;
                if (hash != file.hash) return false;
            }

            return true;
        }

        private static bool IsChanged(SkillsFile file, string location)
        {
            string path = file.GetPath(location);
            return File.Exists(path) && SkillsFile.GetHash(path) != file.hash;
        }

        private static Dictionary<string, string> ToDictionary(SkillsFile[] files)
        {
            Dictionary<string, string> hashes = new Dictionary<string, string>(files.Length);

            foreach (SkillsFile file in files)
            {
                hashes[file.path] = file.hash;
            }

            return hashes;
        }

        private static void DeleteFile(string path, string root)
        {
            if (File.Exists(path)) File.Delete(path);
            DeleteEmptyFolders(Path.GetDirectoryName(path), root);
        }

        private static void DeleteEmptyFolders(string folder, string root)
        {
            string limit = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
            string current = Path.GetFullPath(folder);

            while (current != null && current.StartsWith(limit, StringComparison.Ordinal))
            {
                if (Directory.Exists(current))
                {
                    if (Directory.GetFileSystemEntries(current).Length != 0) return;
                    Directory.Delete(current);
                }

                current = Path.GetDirectoryName(current);
            }
        }
    }
}