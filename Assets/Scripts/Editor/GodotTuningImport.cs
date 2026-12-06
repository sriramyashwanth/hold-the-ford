using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using HoldTheFord.Data;
using HoldTheFord.Systems.Waves;

namespace HoldTheFord.Editor
{
    /// <summary>What <see cref="GodotTuningImport.Parse"/> read from a Godot .tres.</summary>
    public sealed class GodotTuning
    {
        /// <summary>Numeric keys, Godot snake_case name to its text value.</summary>
        public readonly Dictionary<string, string> Scalars = new Dictionary<string, string>();
        /// <summary>The raider_hints entries.</summary>
        public readonly List<RaiderHint> Hints = new List<RaiderHint>();
        /// <summary>The wave_groups entries that parsed.</summary>
        public readonly List<WaveGroup> Groups = new List<WaveGroup>();
        /// <summary>How many wave_groups entries the file declares, parsed or not.</summary>
        public int DeclaredGroupCount;
    }

    /// <summary>
    /// One-way port of src/data/ford_tuning.tres (Godot) into a <see cref="FordTuning"/>
    /// asset, so the Unity numbers are the Godot numbers rather than a retyped copy.
    /// Parsing and applying are pure functions; the editor step that reads and writes
    /// files is in <see cref="PortSetup"/>.
    /// </summary>
    public static class GodotTuningImport
    {
        private static readonly Regex ScalarLine = new Regex(@"^(\w+) = (-?\d+(?:\.\d+)?)\s*$");
        private static readonly Regex HintLine = new Regex("^\"(\\w+)\": \"(.*)\",?\\s*$");
        private static readonly Regex GroupEntry = new Regex(
            "\\{\\s*\"count\": (\\d+), \"gap\": (\\d+(?:\\.\\d+)?), \"kind\": \"(\\w+)\", \"wait\": (\\d+(?:\\.\\d+)?), \"wave\": (\\d+)\\s*\\}");
        private static readonly Regex DeclaredGroup = new Regex("\"wave\":");

        /// <summary>Reads the [resource] section of a Godot FordTuning .tres.</summary>
        public static GodotTuning Parse(string tres)
        {
            var result = new GodotTuning();
            var lines = tres.Replace("\r\n", "\n").Split('\n');
            string block = null;
            var groupsText = new StringBuilder();

            foreach (var line in lines)
            {
                if (block == "raider_hints")
                {
                    if (line.StartsWith("}"))
                    {
                        block = null;
                        continue;
                    }
                    var hint = HintLine.Match(line);
                    if (hint.Success)
                        result.Hints.Add(new RaiderHint { Kind = hint.Groups[1].Value, Text = hint.Groups[2].Value });
                    continue;
                }
                if (block == "wave_groups")
                {
                    groupsText.Append(line).Append(' ');
                    if (line.EndsWith("}]"))
                        block = null;
                    continue;
                }
                if (line.StartsWith("raider_hints = {"))
                {
                    block = "raider_hints";
                    continue;
                }
                if (line.StartsWith("wave_groups = ["))
                {
                    block = "wave_groups";
                    groupsText.Append(line).Append(' ');
                    if (line.EndsWith("]"))
                        block = null;
                    continue;
                }
                var scalar = ScalarLine.Match(line);
                if (scalar.Success)
                    result.Scalars[scalar.Groups[1].Value] = scalar.Groups[2].Value;
            }

            var text = groupsText.ToString();
            result.DeclaredGroupCount = DeclaredGroup.Matches(text).Count;
            foreach (Match m in GroupEntry.Matches(text))
            {
                result.Groups.Add(new WaveGroup(
                    int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture),
                    m.Groups[3].Value,
                    int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                    float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                    float.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture)));
            }
            return result;
        }

        /// <summary>"start_gold" to "StartGold".</summary>
        public static string ToPascal(string snake)
        {
            var sb = new StringBuilder();
            foreach (var part in snake.Split('_'))
            {
                if (part.Length == 0)
                    continue;
                sb.Append(char.ToUpperInvariant(part[0])).Append(part.Substring(1));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Writes <paramref name="parsed"/> into <paramref name="tuning"/>. Returns the
        /// problems found: a key with no matching field, a value that does not fit its
        /// field, or a wave group that did not parse. Nothing is skipped silently.
        /// </summary>
        public static List<string> Apply(GodotTuning parsed, FordTuning tuning)
        {
            var problems = new List<string>();
            var type = typeof(FordTuning);
            foreach (var pair in parsed.Scalars)
            {
                var field = type.GetField(ToPascal(pair.Key), BindingFlags.Public | BindingFlags.Instance);
                if (field == null)
                {
                    problems.Add($"no FordTuning field for '{pair.Key}' (looked for {ToPascal(pair.Key)})");
                    continue;
                }
                if (field.FieldType == typeof(int) &&
                    int.TryParse(pair.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
                {
                    field.SetValue(tuning, i);
                }
                else if (field.FieldType == typeof(float) &&
                         float.TryParse(pair.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f))
                {
                    field.SetValue(tuning, f);
                }
                else
                {
                    problems.Add($"'{pair.Key}' = {pair.Value} does not fit {field.Name} ({field.FieldType.Name})");
                }
            }

            if (parsed.Groups.Count != parsed.DeclaredGroupCount)
                problems.Add($"wave_groups: {parsed.DeclaredGroupCount} declared, {parsed.Groups.Count} parsed");

            tuning.RaiderHints = new List<RaiderHint>(parsed.Hints);
            tuning.WaveGroups = new List<WaveGroup>(parsed.Groups);
            return problems;
        }
    }
}
