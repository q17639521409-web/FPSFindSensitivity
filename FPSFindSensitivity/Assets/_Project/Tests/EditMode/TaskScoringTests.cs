using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class TaskScoringTests
    {
        // 锚点（spec M1-03）：10 射 8 中 → 0.8，浮点除法误差远小于 1e-9
        [Test]
        public void Accuracy_10Shots8Hits_Returns0Point8()
        {
            Assert.AreEqual(0.8, TaskScoring.Accuracy(10, 8), 1e-9);
        }

        // 锚点：10 射 8 中 → 8*100 - 2*25 = 750，整数运算无容差
        [Test]
        public void Score_10Shots8Hits_Returns750()
        {
            Assert.AreEqual(750, TaskScoring.Score(10, 8));
        }

        // 下限钳制：5 射 0 中 → 0 - 125 钳到 0，不负分
        [Test]
        public void Score_AllMiss_Returns0()
        {
            Assert.AreEqual(0, TaskScoring.Score(5, 0));
        }

        // 零射击守卫：命中率定义为 0，不除零
        [Test]
        public void Accuracy_ZeroShots_Returns0()
        {
            Assert.AreEqual(0, TaskScoring.Accuracy(0, 0), 1e-9);
        }

        [Test]
        public void Score_ZeroShots_Returns0()
        {
            Assert.AreEqual(0, TaskScoring.Score(0, 0));
        }

        [Test]
        public void Accuracy_NegativeShots_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TaskScoring.Accuracy(-1, 0));
        }

        [Test]
        public void Score_NegativeHits_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TaskScoring.Score(1, -1));
        }

        [Test]
        public void Accuracy_HitsGreaterThanShots_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TaskScoring.Accuracy(5, 6));
        }

        [Test]
        public void Score_HitsGreaterThanShots_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TaskScoring.Score(5, 6));
        }
    }
}