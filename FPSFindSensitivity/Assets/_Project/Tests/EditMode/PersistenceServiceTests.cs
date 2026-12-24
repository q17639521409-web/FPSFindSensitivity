using System.IO;
using FPSFind.Engine;
using FPSFind.Pure;
using NUnit.Framework;
using UnityEngine;

namespace FPSFind.Tests.EditMode
{
    public class PersistenceServiceTests
    {
        // IO 只写工作区内 TestResults 目录，不碰系统临时目录（项目红线）
        private static string TestDir =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TestResults", "persistence-tests"));

        [SetUp]
        public void SetUp()
        {
            if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true);
            Directory.CreateDirectory(TestDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true);
        }

        [Test]
        public void SaveThenLoad_AppSettings_RoundTripsModifiedFields()
        {
            var path = Path.Combine(TestDir, "settings.json");
            var original = new AppSettings { dpi = 1600, gameProfile = "valorant", sensitivity = 0.35f, fov = 103f };
            original.crosshair.style = "circle";
            original.video.fpsCap = 240;

            PersistenceService.Save(original, path);
            var restored = PersistenceService.Load<AppSettings>(path);

            // 精确相等：JSON 文本往返不引入数值运算
            Assert.AreEqual(1600, restored.dpi);
            Assert.AreEqual("valorant", restored.gameProfile);
            Assert.AreEqual(0.35f, restored.sensitivity);
            Assert.AreEqual(103f, restored.fov);
            Assert.AreEqual("circle", restored.crosshair.style);
            Assert.AreEqual(240, restored.video.fpsCap);
            Assert.AreEqual(original.crosshair.color, restored.crosshair.color);
        }

        [Test]
        public void Load_MissingFile_ReturnsDefaultsWithoutThrowing()
        {
            var path = Path.Combine(TestDir, "does-not-exist.json");

            AppSettings restored = null;
            Assert.DoesNotThrow(() => restored = PersistenceService.Load<AppSettings>(path));

            Assert.IsNotNull(restored);
            Assert.AreEqual(800, restored.dpi);
            Assert.AreEqual("cs2", restored.gameProfile);
            Assert.AreEqual(106f, restored.fov);
            Assert.IsFalse(restored.video.vSync);
        }

        [Test]
        public void Load_CorruptJson_ReturnsDefaultsWithoutThrowing()
        {
            var path = Path.Combine(TestDir, "corrupt.json");
            File.WriteAllText(path, "not-json{{");

            AppSettings restored = null;
            Assert.DoesNotThrow(() => restored = PersistenceService.Load<AppSettings>(path));

            Assert.IsNotNull(restored);
            Assert.AreEqual(800, restored.dpi);
            Assert.AreEqual("cross", restored.crosshair.style);
        }

        [Test]
        public void Save_NestedMissingDirectories_CreatesThemAndWritesFile()
        {
            var path = Path.Combine(TestDir, "a", "b", "c", "settings.json");
            Assert.IsFalse(Directory.Exists(Path.GetDirectoryName(path)));

            PersistenceService.Save(new AppSettings(), path);

            Assert.IsTrue(File.Exists(path));
            Assert.IsFalse(File.Exists(path + ".tmp")); // tmp 已被移走，无残留
        }

        [Test]
        public void SaveThenLoad_HistoryWithNestedSessionResult_RoundTrips()
        {
            var path = Path.Combine(TestDir, "history.json");
            var history = new HistoryData();
            history.sessions.Add(new SessionRecord
            {
                id = "20261225-001",
                date = "2026-12-25T00:00:00+08:00",
                mode = "quick",
                result = new SessionResult
                {
                    Shots = 100, Hits = 80, Accuracy = 0.8, Score = 1200,
                    AvgTimeToHitMs = 450.0, DurationSeconds = 60f,
                    OvershootRate = 0.3, UndershootRate = 0.1, MeanHitOffset = 0.25,
                    ExpiredTargets = 2, EngagementCount = 40,
                },
                centerCmPer360 = 48.0, lowCmPer360 = 44.4, highCmPer360 = 51.6,
                chosenCmPer360 = 47.5,
            });
            history.sessions.Add(new SessionRecord
            {
                id = "20261225-002",
                date = "2026-12-25T01:00:00+08:00",
                mode = "training",
                roundName = "round-1",
                result = new SessionResult { Shots = 50, Hits = 25, Accuracy = 0.5 },
            });

            PersistenceService.Save(history, path);
            var restored = PersistenceService.Load<HistoryData>(path);

            Assert.AreEqual(2, restored.sessions.Count);
            var first = restored.sessions[0];
            Assert.AreEqual("20261225-001", first.id);
            Assert.AreEqual("quick", first.mode);
            Assert.AreEqual(100, first.result.Shots);
            Assert.AreEqual(80, first.result.Hits);
            Assert.AreEqual(0.8, first.result.Accuracy);
            Assert.AreEqual(450.0, first.result.AvgTimeToHitMs);
            Assert.AreEqual(60f, first.result.DurationSeconds);
            Assert.AreEqual(0.3, first.result.OvershootRate);
            Assert.AreEqual(0.1, first.result.UndershootRate);
            Assert.AreEqual(0.25, first.result.MeanHitOffset);
            Assert.AreEqual(2, first.result.ExpiredTargets);
            Assert.AreEqual(40, first.result.EngagementCount);
            Assert.AreEqual(48.0, first.centerCmPer360);
            Assert.AreEqual(44.4, first.lowCmPer360);
            Assert.AreEqual(51.6, first.highCmPer360);
            Assert.AreEqual(47.5, first.chosenCmPer360);

            var second = restored.sessions[1];
            Assert.AreEqual("training", second.mode);
            Assert.AreEqual("round-1", second.roundName);
            Assert.AreEqual(0.5, second.result.Accuracy);
            Assert.AreEqual(0.0, second.chosenCmPer360); // 训练局未选填 0
        }
    }
}