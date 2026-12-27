using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Core.Services.Localization;
using NUnit.Framework;
using Toys.Geometry;
using Toys.Model;
using Toys.Sewing;
using UnityEditor;
using UnityEngine;

namespace Core.Tests
{
    public class ToySewingTests
    {
        private static readonly Vector2[] Square = { new(0, 0), new(100, 0), new(100, 100), new(0, 100) };

        private static PathTracer Trace(float offset, float step)
        {
            var tracer = new PathTracer(4, 1000f);
            for (float d = 0f; d <= 4.5f && !tracer.IsDone; d += step)
            {
                int i = (int)d;
                Vector2 a = Square[i % 4], b = Square[(i + 1) % 4], along = (b - a).normalized;
                tracer.Step(Vector2.Lerp(a, b, d - i) + new Vector2(-along.y, along.x) * offset, k => Square[k], 20f, 0.02f);
            }

            return tracer;
        }

        [Test]
        public void Triangulator_LeavesHolesOpen()
        {
            // Волнистые дырки разного обхода, как несколько вырезанных деталей на одном листе.
            var holes = new List<IReadOnlyList<Vector2>>();
            foreach (Vector2 center in new Vector2[] { new(20, 20), new(50, 22), new(80, 20), new(20, 55), new(52, 60), new(82, 58), new(30, 85) })
            {
                float turn = holes.Count % 2 == 0 ? 1f : -1f;
                holes.Add(Enumerable.Range(0, 80).Select(i => i * turn * Mathf.PI / 40f)
                    .Select(angle => center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (10f + 3f * Mathf.Cos(angle * 5f))).ToArray());
            }

            List<Vector2> points = Square.Concat(holes.SelectMany(hole => hole)).ToList();
            List<int> triangles = PolygonTriangulator.Triangulate(Square, holes);

            float area = 0f;
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector2 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]];
                area += PolygonTriangulator.SignedArea(new[] { a, b, c });
                Vector2 middle = (a + b + c) / 3f;
                Assert.That(holes.Any(hole => Inside(hole, middle)), Is.False, $"Leather left in a hole at {middle}.");
            }

            float expected = 10000f - holes.Sum(hole => Mathf.Abs(PolygonTriangulator.SignedArea(hole)));
            Assert.That(area, Is.EqualTo(expected).Within(1f));
        }

        private static bool Inside(IReadOnlyList<Vector2> polygon, Vector2 point)
        {
            float angle = 0f;
            for (int i = 0; i < polygon.Count; i++)
                angle += Vector2.SignedAngle(polygon[i] - point, polygon[(i + 1) % polygon.Count] - point);
            return Mathf.Abs(angle) > 180f;
        }

        [Test]
        public void Tracer_FollowsClosedLineToTheEnd()
        {
            PathTracer tracer = Trace(0f, 0.05f);
            Assert.That(tracer.IsDone, Is.True);
            Assert.That(tracer.Deviations.Count, Is.EqualTo(4));
        }

        [Test]
        public void Tracer_WaitsWhenPointerIsAway()
        {
            var tracer = new PathTracer(4, 1000f);
            tracer.Step(new Vector2(50f, 60f), k => Square[k], 20f, 0.02f);
            Assert.That(tracer.Progress, Is.Zero);
        }

        [Test]
        public void Tracer_DoesNotJumpAheadFasterThanLimit()
        {
            var tracer = new PathTracer(4, 5f);
            tracer.Step(new Vector2(90f, 0f), k => Square[k], 20f, 0.02f);
            Assert.That(tracer.Progress, Is.EqualTo(0.1f).Within(1e-4f));
        }

        [Test]
        public void Tracer_CrookedLineIsLessEven() =>
            Assert.That(Trace(15f, 0.05f).Evenness, Is.LessThan(Trace(0f, 0.05f).Evenness - 0.1f));

        [Test]
        public void ThreadPull_KeepsWhatWasPulledAndClosesOnRelease()
        {
            var pull = new ThreadPull();
            pull.Drag(0.6f);
            Assert.That(pull.Release(), Is.False);
            Assert.That(pull.Tension, Is.InRange(0.5f, 0.6f));
            pull.Drag(0.5f);
            Assert.That(pull.Release(), Is.True);
            Assert.That(pull.Closure, Is.EqualTo(1f));
        }

        [Test]
        public void ThreadPull_TooHard_IsOvertightButNeverBreaks()
        {
            var pull = new ThreadPull();
            pull.Drag(50f);
            Assert.That(pull.Release(), Is.True);
            Assert.That(pull.Overtight, Is.EqualTo(1f).Within(1e-4f));
        }

        private static IEnumerable<ToyBlueprint> Blueprints() =>
            AssetDatabase.FindAssets("t:ToyBlueprint").Select(id => AssetDatabase.LoadAssetAtPath<ToyBlueprint>(AssetDatabase.GUIDToAssetPath(id)));

        [Test]
        public void Blueprints_HolesOfBothHalvesMeet()
        {
            Assert.That(Blueprints(), Is.Not.Empty);
            foreach (ToyBlueprint blueprint in Blueprints())
            foreach (ToyPart part in blueprint.Parts)
            {
                PartGeometry geometry = PartGeometry.FromMeshes(part.Front, part.Back, 0.16f, 0.07f);
                Assert.That(geometry.HoleCount, Is.GreaterThanOrEqualTo(8), part.Id);
                Assert.That(geometry.BackHoles.Length, Is.EqualTo(geometry.HoleCount), part.Id);
            }
        }

        [Test]
        public void Texts_AreFilledInEveryLanguage_AndUsedKeysExist()
        {
            LocalizationTable table = LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/Localization/texts.txt").text);
            Assert.That(table.Languages, Is.EquivalentTo(new[] { "ru", "en" }));
            foreach (string key in table.Keys)
            foreach (string language in table.Languages)
                Assert.That(table.Get(key, language), Is.Not.Null.And.Not.Empty, $"{key} / {language}");

            // Ключи, которые написаны прямо в коде.
            var used = new Regex("\"((?:hint|stage|finish|result|button|menu|shelf|shop|hub|talk|order|settings|sew)\\.[a-z_.]*[a-z_])\"");
            foreach (string path in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Scripts/Game" }).Select(AssetDatabase.GUIDToAssetPath))
            foreach (Match match in used.Matches(System.IO.File.ReadAllText(path)))
                Assert.That(table.Get(match.Groups[1].Value, "ru"), Is.Not.Null, $"{match.Groups[1].Value} in {path}");
        }
    }
}
