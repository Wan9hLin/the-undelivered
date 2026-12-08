using System;
using System.Collections.Generic;

namespace ImPossible.PostOffice.Common
{
    /// <summary>Original author IDs, shared across office phases, cleared only on a new run.</summary>
    public sealed class PostOfficeMailReadMemory
    {
        private readonly HashSet<string> back = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> archive = new HashSet<string>(StringComparer.Ordinal);
        public bool HasBack(string id) => id != null && back.Contains(id);
        public bool HasArchive(string id) => id != null && archive.Contains(id);
        public void MarkBack(string id) { if (!string.IsNullOrEmpty(id)) back.Add(id); }
        public void MarkArchive(string id) { if (!string.IsNullOrEmpty(id)) archive.Add(id); }
        public void Clear() { back.Clear(); archive.Clear(); }
    }
}
