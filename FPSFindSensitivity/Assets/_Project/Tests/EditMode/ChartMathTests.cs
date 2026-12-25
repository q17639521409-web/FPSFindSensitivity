using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class ChartMathTests
    {
        // 锚点夹具（spec M2-01b1 §5）：标准结算数据
        private static SessionResult StandardResult()
        {
            return new SessionResult
            {
                Accuracy = 0.8,
                Hits = 96,
                Shots = 120,
                DurationSeconds = 60f,
                OvershootRate = 0.3,
                UndershootRate = 0.1,
                MeanHitOffset = 0.2,
                AvgTimeToHitMs = 450.0
            };
        }

        // ---------- RadarValues ----------

        // 锚点 1：六轴依次 0.8/0.8/0.4/0.8/0.8/0.875，容差 1e-6
        [Test]
        public void RadarValues_StandardSession_ReturnsSixAxisAnchors()
        {
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(StandardResult(), output);

            float[] expected = { 0.8f, 0.8f, 0.4f, 0.8f, 0.8f, 0.875f };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], output[i], 1e-6, "axis " + i);
            }
        }

        // 锚点 2：default(SessionResult) → 0/0/1/1/1/1（轴 5 = 1500/1200 clamp 到 1）
        [Test]
        public void RadarValues_DefaultResult_ReturnsZeroZeroOneOneOneOne()
        {
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(default(SessionResult), output);

            float[] expected = { 0f, 0f, 1f, 1f, 1f, 1f };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], output[i], 1e-6, "axis " + i);
            }
        }

        // 锚点 3a：OvershootRate=0.8 → 1-1.6=-0.6 负值 clamp，轴 2=0
        [Test]
        public void RadarValues_HighOvershoot_ClampsStabilityAxisToZero()
        {
            var r = StandardResult();
            r.OvershootRate = 0.8;
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(r, output);

            Assert.AreEqual(0f, output[2], 1e-6);
        }

        // 锚点 3b：UndershootRate=0.9 → 轴 3=0
        [Test]
        public void RadarValues_HighUndershoot_ClampsArrivalAxisToZero()
        {
            var r = StandardResult();
            r.UndershootRate = 0.9;
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(r, output);

            Assert.AreEqual(0f, output[3], 1e-6);
        }

        // 锚点 4a：AvgTimeToHitMs=200 → (1500-200)/1200>1 clamp，轴 5=1
        [Test]
        public void RadarValues_FastAvgTime_ClampsTimeAxisToOne()
        {
            var r = StandardResult();
            r.AvgTimeToHitMs = 200.0;
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(r, output);

            Assert.AreEqual(1f, output[5], 1e-6);
        }

        // 锚点 4b：AvgTimeToHitMs=2000 → 负值 clamp，轴 5=0
        [Test]
        public void RadarValues_SlowAvgTime_ClampsTimeAxisToZero()
        {
            var r = StandardResult();
            r.AvgTimeToHitMs = 2000.0;
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(r, output);

            Assert.AreEqual(0f, output[5], 1e-6);
        }

        // 锚点 5：DurationSeconds=0、Hits=50 → 除零守卫，轴 1=0
        [Test]
        public void RadarValues_ZeroDuration_SpeedAxisZero()
        {
            var r = StandardResult();
            r.DurationSeconds = 0f;
            r.Hits = 50;
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(r, output);

            Assert.AreEqual(0f, output[1], 1e-6);
        }

        // 锚点 6a：output=null 不抛异常
        [Test]
        public void RadarValues_NullOutput_DoesNotThrow()
        {
            var r = StandardResult();
            Assert.DoesNotThrow(() => ChartMath.RadarValues(r, null));
        }

        // 锚点 6b：output 长度 5 直接 return，不抛且不写入
        [Test]
        public void RadarValues_OutputLength5_DoesNotThrowOrWrite()
        {
            var output = new float[5];
            for (int i = 0; i < output.Length; i++) output[i] = -1f;

            var r = StandardResult();
            Assert.DoesNotThrow(() => ChartMath.RadarValues(r, output));
            for (int i = 0; i < output.Length; i++)
            {
                Assert.AreEqual(-1f, output[i], 0f, "index " + i);
            }
        }

        // 守卫补充：NaN 字段按 0 输出，不产生 NaN
        [Test]
        public void RadarValues_NaNFields_ReturnsZeroAxes()
        {
            var r = StandardResult();
            r.Accuracy = double.NaN;
            r.MeanHitOffset = double.NaN;
            var output = new float[ChartMath.RadarAxisCount];
            ChartMath.RadarValues(r, output);

            Assert.AreEqual(0f, output[0], 1e-6);
            Assert.AreEqual(0f, output[4], 1e-6);
        }

        // ---------- BarFractions ----------

        // 锚点 7：[320,240,160,80] → [1,0.75,0.5,0.25]，容差 1e-6
        [Test]
        public void BarFractions_DescendingScores_NormalizesByMax()
        {
            var scores = new[] { 320f, 240f, 160f, 80f };
            var output = new float[4];
            ChartMath.BarFractions(scores, 4, output);

            float[] expected = { 1f, 0.75f, 0.5f, 0.25f };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], output[i], 1e-6, "index " + i);
            }
        }

        // 锚点 8a：全 0（max<=0）→ 全填 0
        [Test]
        public void BarFractions_AllZeroScores_FillsZero()
        {
            var scores = new[] { 0f, 0f, 0f };
            var output = new[] { -1f, -1f, -1f };
            ChartMath.BarFractions(scores, 3, output);

            for (int i = 0; i < output.Length; i++)
            {
                Assert.AreEqual(0f, output[i], 1e-6, "index " + i);
            }
        }

        // 锚点 8b：count=0 不写不抛
        [Test]
        public void BarFractions_ZeroCount_DoesNotWriteOrThrow()
        {
            var scores = new[] { 320f, 240f };
            var output = new[] { -1f, -1f };
            Assert.DoesNotThrow(() => ChartMath.BarFractions(scores, 0, output));
            Assert.AreEqual(-1f, output[0], 0f);
            Assert.AreEqual(-1f, output[1], 0f);
        }

        // 锚点 9a：scores=null 不抛异常
        [Test]
        public void BarFractions_NullScores_DoesNotThrow()
        {
            var output = new float[4];
            Assert.DoesNotThrow(() => ChartMath.BarFractions(null, 4, output));
        }

        // 锚点 9b：output=null 不抛异常
        [Test]
        public void BarFractions_NullOutput_DoesNotThrow()
        {
            var scores = new[] { 320f, 240f };
            Assert.DoesNotThrow(() => ChartMath.BarFractions(scores, 2, null));
        }

        // 锚点 9c：count 超过任一数组长度不抛且不写
        [Test]
        public void BarFractions_CountExceedsArrayLength_DoesNotThrowOrWrite()
        {
            var scores = new[] { 320f, 240f, 160f, 80f };
            var output = new[] { -1f, -1f, -1f, -1f };
            Assert.DoesNotThrow(() => ChartMath.BarFractions(scores, 5, output));
            Assert.DoesNotThrow(() => ChartMath.BarFractions(scores, 4, new float[3]));
            for (int i = 0; i < output.Length; i++)
            {
                Assert.AreEqual(-1f, output[i], 0f, "index " + i);
            }
        }

        // 锚点 10：最大值在中间 [100,400,200] → [0.25,1,0.5]
        [Test]
        public void BarFractions_MaxInMiddle_NormalizesCorrectly()
        {
            var scores = new[] { 100f, 400f, 200f };
            var output = new float[3];
            ChartMath.BarFractions(scores, 3, output);

            float[] expected = { 0.25f, 1f, 0.5f };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], output[i], 1e-6, "index " + i);
            }
        }

        // ---------- IntervalTicks ----------

        // 锚点 11：[44.4,51.6] → 9 个刻度 44..52，step 1，容差 1e-6
        [Test]
        public void IntervalTicks_44Point4To51Point6_Returns9UnitTicks()
        {
            var ticks = new double[9];
            int count = ChartMath.IntervalTicks(44.4, 51.6, ticks);

            Assert.AreEqual(9, count);
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(44.0 + i, ticks[i], 1e-6, "tick " + i);
            }
        }

        // 锚点 12：[46.25,53.75] → 5 个刻度 46,48,50,52,54，step 2
        [Test]
        public void IntervalTicks_46Point25To53Point75_Returns5Step2Ticks()
        {
            var ticks = new double[9];
            int count = ChartMath.IntervalTicks(46.25, 53.75, ticks);

            Assert.AreEqual(5, count);
            double[] expected = { 46.0, 48.0, 50.0, 52.0, 54.0 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], ticks[i], 1e-6, "tick " + i);
            }
        }

        // 锚点 13：[0,1] → 6 个刻度 0,0.2,...,1，step 0.2，浮点容差 1e-6
        [Test]
        public void IntervalTicks_ZeroToOne_Returns6Step0Point2Ticks()
        {
            var ticks = new double[9];
            int count = ChartMath.IntervalTicks(0.0, 1.0, ticks);

            Assert.AreEqual(6, count);
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(i * 0.2, ticks[i], 1e-6, "tick " + i);
            }
        }

        // 锚点 14a：low==high → 返回 1，ticks[0]=low
        [Test]
        public void IntervalTicks_LowEqualsHigh_ReturnsSingleTick()
        {
            var ticks = new double[9];
            int count = ChartMath.IntervalTicks(48.0, 48.0, ticks);

            Assert.AreEqual(1, count);
            Assert.AreEqual(48.0, ticks[0], 1e-6);
        }

        // 锚点 14b：low>high 同样返回 1，ticks[0]=low
        [Test]
        public void IntervalTicks_LowGreaterThanHigh_ReturnsSingleTick()
        {
            var ticks = new double[9];
            int count = ChartMath.IntervalTicks(52.0, 44.0, ticks);

            Assert.AreEqual(1, count);
            Assert.AreEqual(52.0, ticks[0], 1e-6);
        }

        // 锚点 15a：NaN 输入返回 0（low/high 任一为 NaN）
        [Test]
        public void IntervalTicks_NaNInput_ReturnsZero()
        {
            var ticks = new double[9];
            Assert.AreEqual(0, ChartMath.IntervalTicks(double.NaN, 51.6, ticks));
            Assert.AreEqual(0, ChartMath.IntervalTicks(44.4, double.NaN, ticks));
        }

        // 锚点 15b：ticks=null 返回 0
        [Test]
        public void IntervalTicks_NullTicks_ReturnsZero()
        {
            Assert.AreEqual(0, ChartMath.IntervalTicks(44.4, 51.6, null));
        }

        // 锚点 15c：ticks 长度 8 返回 0
        [Test]
        public void IntervalTicks_TicksLength8_ReturnsZero()
        {
            var ticks = new double[8];
            Assert.AreEqual(0, ChartMath.IntervalTicks(44.4, 51.6, ticks));
        }

        // 锚点 16：宽区间 [1,10000] 扩 step 守卫，count<=9 且刻度递增
        [Test]
        public void IntervalTicks_WideRange_CountAtMost9AndAscending()
        {
            var ticks = new double[9];
            int count = ChartMath.IntervalTicks(1.0, 10000.0, ticks);

            Assert.Greater(count, 0);
            Assert.LessOrEqual(count, 9);
            for (int i = 1; i < count; i++)
            {
                Assert.Greater(ticks[i], ticks[i - 1], "tick " + i);
            }
        }
    }
}