using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace VisualScript.Editor.Skills
{
    [Serializable]
    internal class SkillsFile
    {
        private const char SEPARATOR = '/';

        private const string SEGMENT_CURRENT = ".";
        private const string SEGMENT_PARENT = "..";

        private const string FORMAT_HEX = "x2";

        // EXPOSED MEMBERS: -----------------------------------------------------------------------

        [SerializeField] public string path;
        [SerializeField] public string hash;

        // PROPERTIES: ----------------------------------------------------------------------------

        public bool IsValid
        {
            get
            {
                if (string.IsNullOrEmpty(this.path)) return false;
                if (string.IsNullOrEmpty(this.hash)) return false;

                if (Path.IsPathRooted(this.path)) return false;
                if (this.path.IndexOf('\\') >= 0) return false;
                if (this.path.IndexOf(':') >= 0) return false;

                foreach (string segment in this.path.Split(SEPARATOR))
                {
                    if (segment.Length == 0) return false;
                    if (segment == SEGMENT_CURRENT) return false;
                    if (segment == SEGMENT_PARENT) return false;
                }

                return true;
            }
        }

        // CONSTRUCTORS: --------------------------------------------------------------------------

        public SkillsFile()
        { }

        public SkillsFile(string path, string hash)
        {
            this.path = path;
            this.hash = hash;
        }

        // PUBLIC METHODS: ------------------------------------------------------------------------

        public string GetPath(string root)
        {
            return Path.Combine(root, this.path.Replace(SEPARATOR, Path.DirectorySeparatorChar));
        }

        // PUBLIC STATIC METHODS: -----------------------------------------------------------------

        public static string GetHash(string file)
        {
            byte[] bytes = File.ReadAllBytes(file);
            int length = 0;

            for (int i = 0; i < bytes.Length; ++i)
            {
                bool isLineEnd = bytes[i] == '\r' && i + 1 < bytes.Length && bytes[i + 1] == '\n';
                if (isLineEnd) continue;

                bytes[length] = bytes[i];
                length += 1;
            }

            using SHA256 algorithm = SHA256.Create();
            byte[] digest = algorithm.ComputeHash(bytes, 0, length);

            StringBuilder text = new StringBuilder(digest.Length * 2);
            foreach (byte value in digest)
            {
                text.Append(value.ToString(FORMAT_HEX));
            }

            return text.ToString();
        }
    }
}
