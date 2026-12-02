using System;
using System.Collections.Generic;

namespace Perceptron.Core.State
{
    /// <summary>
    /// Pure C# store for narrative flags, island restorations, and certifications.
    /// Zero Unity dependencies.
    /// </summary>
    public sealed class StoryFlagStore
    {
        private readonly HashSet<string> _flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public int Count => _flags.Count;

        public bool HasFlag(string flagId)
        {
            return !string.IsNullOrWhiteSpace(flagId) && _flags.Contains(flagId.Trim());
        }

        public bool SetFlag(string flagId)
        {
            if (string.IsNullOrWhiteSpace(flagId)) return false;
            return _flags.Add(flagId.Trim());
        }

        public bool ClearFlag(string flagId)
        {
            if (string.IsNullOrWhiteSpace(flagId)) return false;
            return _flags.Remove(flagId.Trim());
        }

        public IReadOnlyCollection<string> ExportFlags()
        {
            return new List<string>(_flags);
        }

        public void ImportFlags(IEnumerable<string> flags)
        {
            _flags.Clear();
            if (flags == null) return;
            foreach (string f in flags)
            {
                if (!string.IsNullOrWhiteSpace(f)) _flags.Add(f.Trim());
            }
        }
    }
}
