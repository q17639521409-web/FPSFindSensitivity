namespace FPSFind.Pure
{
    /// <summary>大范围甩枪出生 X：贴左/右边缘 + 随机抖动。</summary>
    public static class FlickSpawn
    {
        /// <summary>leftSide=true → [minX, minX+edgeJitter]；false → [maxX-edgeJitter, maxX]。</summary>
        public static float NextX(float minX, float maxX, float edgeJitter, bool leftSide, System.Random rng)
        {
            if (minX >= maxX) throw new System.ArgumentOutOfRangeException(nameof(minX));
            if (edgeJitter < 0f || edgeJitter > maxX - minX)
                throw new System.ArgumentOutOfRangeException(nameof(edgeJitter));
            if (rng == null) throw new System.ArgumentNullException(nameof(rng));

            float offset = (float)rng.NextDouble() * edgeJitter;
            return leftSide ? minX + offset : maxX - offset;
        }
    }
}