using HoldTheFord.Data;
using HoldTheFord.Editor;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// GodotTuningImport: src/data/ford_tuning.tres ports into FordTuning without
    /// retyping, and anything it cannot port is reported, not skipped.
    /// </summary>
    public class GodotTuningImportTests
    {
        // A trimmed copy of the .tres shape: scalars, the hint dictionary, the group array.
        private const string Fixture =
            "[resource]\n" +
            "script = ExtResource(\"1_tuning\")\n" +
            "start_gold = 100\n" +
            "archer_range = 3.0\n" +
            "raider_hints = {\n" +
            "\"bat\": \"Bat-riders fly.\",\n" +
            "\"wolf\": \"Wolf-riders! Fast.\"\n" +
            "}\n" +
            "wave_groups = [{\n" +
            "\"count\": 5, \"gap\": 1.5, \"kind\": \"goblin\", \"wait\": 0.0, \"wave\": 1\n" +
            "}, {\n" +
            "\"count\": 1, \"gap\": 1.0, \"kind\": \"brute\", \"wait\": 2.0, \"wave\": 2\n" +
            "}]\n" +
            "wave_hp_growth = 0.07\n";

        private FordTuning _tuning;

        [SetUp]
        public void SetUp() => _tuning = ScriptableObject.CreateInstance<FordTuning>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_tuning);

        [Test]
        public void Parse_ReadsScalarsHintsAndGroups()
        {
            // Act
            var parsed = GodotTuningImport.Parse(Fixture);

            // Assert
            Assert.That(parsed.Scalars["start_gold"], Is.EqualTo("100"));
            Assert.That(parsed.Scalars["wave_hp_growth"], Is.EqualTo("0.07"));
            Assert.That(parsed.Hints.Count, Is.EqualTo(2));
            Assert.That(parsed.Groups.Count, Is.EqualTo(2));
            Assert.That(parsed.DeclaredGroupCount, Is.EqualTo(2));
        }

        [Test]
        public void Apply_WritesValuesIntoMatchingFields()
        {
            // Arrange
            var parsed = GodotTuningImport.Parse(Fixture.Replace("start_gold = 100", "start_gold = 140"));

            // Act
            var problems = GodotTuningImport.Apply(parsed, _tuning);

            // Assert
            Assert.That(problems, Is.Empty);
            Assert.That(_tuning.StartGold, Is.EqualTo(140));
            Assert.That(_tuning.WaveGroups[1].Kind, Is.EqualTo("brute"));
            Assert.That(_tuning.WaveGroups[1].Wait, Is.EqualTo(2f).Within(0.0001f));
            Assert.That(_tuning.HintFor("wolf"), Is.EqualTo("Wolf-riders! Fast."));
        }

        [Test]
        public void Apply_ReportsAKeyWithNoField()
        {
            // Arrange
            var parsed = GodotTuningImport.Parse(Fixture + "dragon_hp = 900\n");

            // Act
            var problems = GodotTuningImport.Apply(parsed, _tuning);

            // Assert
            Assert.That(problems.Count, Is.EqualTo(1));
            StringAssert.Contains("dragon_hp", problems[0]);
        }

        [Test]
        public void Apply_ReportsAWaveGroupThatDidNotParse()
        {
            // Arrange: a group with its keys out of order is declared but not matched.
            var broken = Fixture.Replace(
                "\"count\": 1, \"gap\": 1.0, \"kind\": \"brute\", \"wait\": 2.0, \"wave\": 2",
                "\"wave\": 2, \"count\": 1, \"gap\": 1.0, \"kind\": \"brute\", \"wait\": 2.0");
            var parsed = GodotTuningImport.Parse(broken);

            // Act
            var problems = GodotTuningImport.Apply(parsed, _tuning);

            // Assert
            Assert.That(problems.Count, Is.EqualTo(1));
            StringAssert.Contains("wave_groups", problems[0]);
        }

        [Test]
        public void ToPascal_ConvertsGodotNames()
        {
            Assert.That(GodotTuningImport.ToPascal("goblin_lives_cost"), Is.EqualTo("GoblinLivesCost"));
        }
    }
}
