using System;

namespace FPSFind.Pure
{
    /// <summary>FOV 语义换算（水平 FOV → Unity 垂直 FOV）。</summary>
    public static class FovMath
    {
        private const double Deg2Rad = Math.PI / 180.0;
        private const double Rad2Deg = 180.0 / Math.PI;

        /// <summary>水平 FOV → 垂直 FOV（Unity Camera.fieldOfView 是垂直值）。</summary>
        public static double HorizontalToVerticalFov(double horizontalFovDeg, double aspect)
        {
            if (horizontalFovDeg <= 0 || horizontalFovDeg >= 180)
                throw new ArgumentOutOfRangeException(nameof(horizontalFovDeg));
            if (aspect <= 0)
                throw new ArgumentOutOfRangeException(nameof(aspect));

            return 2 * Math.Atan(Math.Tan(horizontalFovDeg / 2 * Deg2Rad) / aspect) * Rad2Deg;
        }
    }
}