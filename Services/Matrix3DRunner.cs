using HelixToolkit.Wpf;
using Lab1.Wpf;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks; 
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Threading;



namespace Lab1.Wpf.Services
{
    /// <summary>
    /// Небольшой DTO для передачи результатов вычислений из фонового потока в UI.
    /// </summary>
    public class SurfaceData
    {
        public int[] SizeA { get; set; }
        public int[] SizeB { get; set; }
        public double[,] Times { get; set; } // Times[iA, iB] (в секундах)
        public double Tmin { get; set; }
        public double Tmax { get; set; }
    }

    public static class Matrix3DRunner
    {
        public static SurfaceData ComputeSurfaceData(
            int minA, int maxA, int stepA,
            int minB, int maxB, int stepB,
            int repeats, int warmups, int seed = 123)
        {
            var rng = new Random(seed);

            var sizeAList = GenerateSequence(minA, maxA, stepA).ToArray();
            var sizeBList = GenerateSequence(minB, maxB, stepB).ToArray();
            int na = sizeAList.Length;
            int nb = sizeBList.Length;

            var times = new double[na, nb];
            double tMin = double.MaxValue, tMax = 0;

            for (int ia = 0; ia < na; ia++)
            {
                int a = sizeAList[ia];
                for (int ib = 0; ib < nb; ib++)
                {
                    int b = sizeBList[ib];

                    // Warmups
                    for (int w = 0; w < Math.Max(0, warmups); w++)
                    {
                        var A0 = MatrixMultiplier.RandomMatrix(a, b, 0, 10, rng);
                        var B0 = MatrixMultiplier.RandomMatrix(b, a, 0, 10, rng);
                        var C0 = MatrixMultiplier.Multiply(A0, B0);
                    }

                    double totalSec = 0;
                    for (int r = 0; r < Math.Max(1, repeats); r++)
                    {
                        var A = MatrixMultiplier.RandomMatrix(a, b, 0, 10, rng);
                        var B = MatrixMultiplier.RandomMatrix(b, a, 0, 10, rng);
                        var sw = Stopwatch.StartNew();
                        var C = MatrixMultiplier.Multiply(A, B);
                        sw.Stop();
                        totalSec += sw.ElapsedTicks / (double)Stopwatch.Frequency;
                    }

                    double avgSec = totalSec / Math.Max(1, repeats);
                    times[ia, ib] = avgSec;
                    tMin = Math.Min(tMin, avgSec);
                    tMax = Math.Max(tMax, avgSec);
                }
            }

            return new SurfaceData
            {
                SizeA = sizeAList,
                SizeB = sizeBList,
                Times = times,
                Tmin = (tMin == double.MaxValue) ? 0.0 : tMin,
                Tmax = tMax
            };
        }

        /// <summary>
        /// Строит Model3DGroup, содержащий только точки (сферы) для каждой ячейки.
        /// Этот метод должен вызываться из UI-потока (после await).
        /// pointRadius задаёт радиус сферы в тех же единицах, что оси X/Z.
        /// </summary>
        public static Model3DGroup BuildPointModelFromData(SurfaceData data, double verticalScale = 1.0, double pointRadius = 0.06)
        {
            var group = new Model3DGroup();

            int na = data.SizeA.Length;
            int nb = data.SizeB.Length;

            // ВЕРНУТЬ обычный радиус — не уменьшать в 10 раз
            double realRadius = Math.Max(0.0001, pointRadius);

            // Немного более детализованные сферы, чтобы точки выглядели естественно
            int sphereTheta = 6;
            int spherePhi = 6;

            for (int ia = 0; ia < na; ia++)
            {
                for (int ib = 0; ib < nb; ib++)
                {
                    // y в единицах XYZ = time (s) * verticalScale
                    double y = data.Times[ia, ib] * verticalScale;
                    var center = new Point3D(data.SizeA[ia], y, data.SizeB[ib]);

                    var mb = new MeshBuilder(false, false);
                    mb.AddSphere(center, realRadius, sphereTheta, spherePhi);
                    var mesh = mb.ToMesh();
                    try { mesh.Freeze(); } catch { }

                    double norm = (data.Times[ia, ib] - data.Tmin) / Math.Max(1e-12, data.Tmax - data.Tmin);
                    var color = ColorRamp(norm);
                    var brush = new SolidColorBrush(color);
                    try { brush.Freeze(); } catch { }
                    var material = new DiffuseMaterial(brush);
                    try { material.Freeze(); } catch { }

                    var geom = new GeometryModel3D(mesh, material);
                    try { geom.Freeze(); } catch { }

                    group.Children.Add(geom);
                }
            }

            return group;
        }

        private static IEnumerable<int> GenerateSequence(int start, int end, int step)
        {
            if (step <= 0) step = 1;
            if (start <= end)
            {
                for (int v = start; v <= end; v += step) yield return v;
            }
            else
            {
                for (int v = start; v >= end; v -= step) yield return v;
            }
        }

        private static Color ColorRamp(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            if (t < 0.5)
            {
                double tt = t / 0.5;
                byte r = (byte)(tt * 255);
                byte g = (byte)(tt * 255);
                byte b = (byte)(255 - tt * 255);
                return Color.FromRgb(r, g, b);
            }
            else
            {
                double tt = (t - 0.5) / 0.5;
                byte r = 255;
                byte g = (byte)(255 - tt * 255);
                byte b = 0;
                return Color.FromRgb(r, g, b);
            }
        }
    }
}