using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Perceptron.Core.Agents;
using Perceptron.Core.State;

namespace Perceptron.Core.Persistence
{
    public sealed class PerceptronSaveSnapshot
    {
        public const int CurrentFormatVersion = 1;

        public int FormatVersion = CurrentFormatVersion;
        public string ActiveIslandScene = "PlazaDeLaCiencia";
        public float PlayerX;
        public float PlayerY;
        public float PlayerZ;
        public List<string> StoryFlags = new List<string>();
        public Dictionary<string, int> Inventory = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public List<AgentSaveRecord> Agents = new List<AgentSaveRecord>();
    }

    public readonly struct AgentSaveRecord
    {
        public readonly AgentId Id;
        public readonly AgentStage Stage;
        public readonly AgentLifecycleState State;
        public readonly int Affinity;
        public readonly int Experience;

        public AgentSaveRecord(AgentId id, AgentStage stage, AgentLifecycleState state, int affinity, int experience)
        {
            Id = id;
            Stage = stage;
            State = state;
            Affinity = affinity;
            Experience = experience;
        }
    }

    /// <summary>
    /// Offline-first, versioned, IL2CPP-safe local persistence with atomic swap + .bak recovery.
    /// Zero Unity dependencies.
    /// </summary>
    public static class SaveSystem
    {
        public static string Serialize(PerceptronSaveSnapshot snap)
        {
            if (snap == null) throw new ArgumentNullException(nameof(snap));
            var sb = new StringBuilder(512);
            sb.AppendLine("{");
            sb.AppendLine($"  \"version\": {snap.FormatVersion},");
            sb.AppendLine($"  \"scene\": \"{Escape(snap.ActiveIslandScene)}\",");
            sb.AppendLine($"  \"pos\": \"{snap.PlayerX.ToString("R", CultureInfo.InvariantCulture)},{snap.PlayerY.ToString("R", CultureInfo.InvariantCulture)},{snap.PlayerZ.ToString("R", CultureInfo.InvariantCulture)}\",");
            sb.AppendLine($"  \"flags\": \"{Escape(string.Join("|", snap.StoryFlags ?? new List<string>()))}\",");

            var invPairs = new List<string>();
            if (snap.Inventory != null)
            {
                foreach (KeyValuePair<string, int> kv in snap.Inventory)
                {
                    if (kv.Value > 0) invPairs.Add($"{kv.Key}={kv.Value}");
                }
            }
            sb.AppendLine($"  \"inventory\": \"{Escape(string.Join("|", invPairs))}\",");

            var agentEntries = new List<string>();
            if (snap.Agents != null)
            {
                foreach (AgentSaveRecord a in snap.Agents)
                {
                    agentEntries.Add($"{(int)a.Id}:{(int)a.Stage}:{(int)a.State}:{a.Affinity}:{a.Experience}");
                }
            }
            sb.AppendLine($"  \"agents\": \"{Escape(string.Join("|", agentEntries))}\"");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static bool TryDeserialize(string json, out PerceptronSaveSnapshot snapshot)
        {
            snapshot = null;
            if (string.IsNullOrWhiteSpace(json)) return false;

            var snap = new PerceptronSaveSnapshot();
            string[] lines = json.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool sawVersion = false;

            foreach (string raw in lines)
            {
                string line = raw.Trim().TrimEnd(',');
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;

                string key = line.Substring(0, colon).Trim().Trim('"');
                string val = line.Substring(colon + 1).Trim().Trim('"');

                switch (key)
                {
                    case "version":
                        if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                        {
                            snap.FormatVersion = v;
                            sawVersion = true;
                        }
                        break;
                    case "scene":
                        snap.ActiveIslandScene = Unescape(val);
                        break;
                    case "pos":
                        string[] p = val.Split(',');
                        if (p.Length == 3 &&
                            float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float px) &&
                            float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float py) &&
                            float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float pz))
                        {
                            snap.PlayerX = px; snap.PlayerY = py; snap.PlayerZ = pz;
                        }
                        break;
                    case "flags":
                        string decodedFlags = Unescape(val);
                        if (!string.IsNullOrEmpty(decodedFlags))
                        {
                            foreach (string f in decodedFlags.Split('|'))
                            {
                                if (!string.IsNullOrWhiteSpace(f)) snap.StoryFlags.Add(f);
                            }
                        }
                        break;
                    case "inventory":
                        string decodedInv = Unescape(val);
                        if (!string.IsNullOrEmpty(decodedInv))
                        {
                            foreach (string entry in decodedInv.Split('|'))
                            {
                                int eq = entry.IndexOf('=');
                                if (eq > 0 && int.TryParse(entry.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int qty))
                                {
                                    snap.Inventory[entry.Substring(0, eq)] = qty;
                                }
                            }
                        }
                        break;
                    case "agents":
                        string decodedAgents = Unescape(val);
                        if (!string.IsNullOrEmpty(decodedAgents))
                        {
                            foreach (string entry in decodedAgents.Split('|'))
                            {
                                string[] parts = entry.Split(':');
                                if (parts.Length == 5 &&
                                    int.TryParse(parts[0], out int id) &&
                                    int.TryParse(parts[1], out int stage) &&
                                    int.TryParse(parts[2], out int state) &&
                                    int.TryParse(parts[3], out int aff) &&
                                    int.TryParse(parts[4], out int xp))
                                {
                                    snap.Agents.Add(new AgentSaveRecord((AgentId)id, (AgentStage)stage, (AgentLifecycleState)state, aff, xp));
                                }
                            }
                        }
                        break;
                }
            }

            if (!sawVersion) return false;
            snapshot = snap;
            return true;
        }

        public static bool SaveToFile(string filePath, PerceptronSaveSnapshot snapshot)
        {
            if (string.IsNullOrWhiteSpace(filePath) || snapshot == null) return false;
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                string tmpPath = filePath + ".tmp";
                string bakPath = filePath + ".bak";
                string payload = Serialize(snapshot);
                File.WriteAllText(tmpPath, payload, Encoding.UTF8);

                if (File.Exists(filePath))
                {
                    File.Copy(filePath, bakPath, overwrite: true);
                    File.Delete(filePath);
                }
                File.Move(tmpPath, filePath);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryLoadFromFile(string filePath, out PerceptronSaveSnapshot snapshot)
        {
            snapshot = null;
            if (string.IsNullOrWhiteSpace(filePath)) return false;

            if (File.Exists(filePath) && TryDeserialize(File.ReadAllText(filePath, Encoding.UTF8), out snapshot))
            {
                return true;
            }

            string bakPath = filePath + ".bak";
            if (File.Exists(bakPath) && TryDeserialize(File.ReadAllText(bakPath, Encoding.UTF8), out snapshot))
            {
                return true;
            }

            return false;
        }

        public static PerceptronSaveSnapshot Capture(
            string activeScene, float x, float y, float z,
            StoryFlagStore flags, InventoryStore inventory, AgentCollection agents)
        {
            var snap = new PerceptronSaveSnapshot
            {
                ActiveIslandScene = string.IsNullOrWhiteSpace(activeScene) ? "PlazaDeLaCiencia" : activeScene,
                PlayerX = x, PlayerY = y, PlayerZ = z
            };
            if (flags != null) snap.StoryFlags.AddRange(flags.ExportFlags());
            if (inventory != null)
            {
                foreach (KeyValuePair<string, int> kv in inventory.ExportItems()) snap.Inventory[kv.Key] = kv.Value;
            }
            if (agents != null)
            {
                foreach (AgentInstance inst in agents.All)
                {
                    snap.Agents.Add(new AgentSaveRecord(inst.Id, inst.Stage, inst.LifecycleState, inst.Affinity, inst.Experience));
                }
            }
            return snap;
        }

        private static string Escape(string s) => string.IsNullOrEmpty(s) ? string.Empty : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        private static string Unescape(string s) => string.IsNullOrEmpty(s) ? string.Empty : s.Replace("\\\"", "\"").Replace("\\\\", "\\");
    }
}
