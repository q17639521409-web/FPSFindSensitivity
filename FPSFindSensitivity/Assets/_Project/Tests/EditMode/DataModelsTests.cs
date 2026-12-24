using System;
using FPSFind.Pure;
using NUnit.Framework;
using UnityEngine;

namespace FPSFind.Tests.EditMode
{
    public class DataModelsTests
    {
        [Test]
        public void AppSettings_Defaults_MatchSpec()
        {
            var settings = new AppSettings();
            Assert.AreEqual(800, settings.dpi);
            Assert.AreEqual("cs2", settings.gameProfile);
            Assert.AreEqual(1.0f, settings.sensitivity);
            Assert.AreEqual(106f, settings.fov); // 水平 FOV 语义（ARCHITECTURE §3.5）
            Assert.AreEqual("cross", settings.crosshair.style);
            Assert.AreEqual("#00FF00FF", settings.crosshair.color);
            Assert.AreEqual(4, settings.crosshair.size);
            Assert.AreEqual(2, settings.crosshair.gap);
            Assert.IsTrue(settings.crosshair.outline);
            Assert.IsFalse(settings.crosshair.centerDot);
            Assert.AreEqual("#FF4444FF", settings.target.color);
            Assert.AreEqual(0, settings.video.fpsCap);
            Assert.IsFalse(settings.video.vSync);
            Assert.AreEqual("1920x1080", settings.video.resolution);
        }

        [Test]
        public void Append_NormalRecord_AddsToTail()
        {
            var data = new HistoryData();
            var first = new SessionRecord { id = "a" };
            var second = new SessionRecord { id = "b" };

            HistoryOps.Append(data, first);
            HistoryOps.Append(data, second);

            Assert.AreEqual(2, data.sessions.Count);
            Assert.AreSame(first, data.sessions[0]);
            Assert.AreSame(second, data.sessions[1]); // 新记录在尾部
        }

        [Test]
        public void Append_OverLimit_TrimsOldestFromHead()
        {
            var data = new HistoryData();
            for (int i = 1; i <= 5; i++)
            {
                HistoryOps.Append(data, new SessionRecord { id = "id-" + i }, maxSessions: 3);
            }

            Assert.AreEqual(3, data.sessions.Count);
            Assert.AreEqual("id-3", data.sessions[0].id);
            Assert.AreEqual("id-4", data.sessions[1].id);
            Assert.AreEqual("id-5", data.sessions[2].id);
        }

        [Test]
        public void Append_NullData_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => HistoryOps.Append(null, new SessionRecord()));
        }

        [Test]
        public void Append_NullRecord_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => HistoryOps.Append(new HistoryData(), null));
        }

        [Test]
        public void Append_ZeroMaxSessions_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => HistoryOps.Append(new HistoryData(), new SessionRecord(), maxSessions: 0));
        }

        [Test]
        public void AppSettings_JsonRoundTrip_PreservesAllFieldsIncludingNested()
        {
            var original = new AppSettings
            {
                dpi = 1600,
                gameProfile = "valorant",
                sensitivity = 0.35f,
                fov = 103f,
            };
            original.crosshair.style = "dot";
            original.crosshair.size = 8;
            original.crosshair.centerDot = true;
            original.target.color = "#123456FF";
            original.video.fpsCap = 240;
            original.video.vSync = true;

            var restored = JsonUtility.FromJson<AppSettings>(JsonUtility.ToJson(original));

            // 精确相等：JSON 文本往返不引入数值运算，float 位模式原样保留
            Assert.AreEqual(original.dpi, restored.dpi);
            Assert.AreEqual(original.gameProfile, restored.gameProfile);
            Assert.AreEqual(original.sensitivity, restored.sensitivity);
            Assert.AreEqual(original.fov, restored.fov);
            Assert.AreEqual("dot", restored.crosshair.style);
            Assert.AreEqual(8, restored.crosshair.size);
            Assert.IsTrue(restored.crosshair.centerDot);
            Assert.AreEqual(original.crosshair.color, restored.crosshair.color);
            Assert.AreEqual("#123456FF", restored.target.color);
            Assert.AreEqual(240, restored.video.fpsCap);
            Assert.IsTrue(restored.video.vSync);
            Assert.AreEqual(original.video.resolution, restored.video.resolution);
        }
    }
}