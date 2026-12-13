using System;
using System.Collections.Generic;

namespace Farbound
{
    // Part-local metres. The hub's stack axis is Y.
    internal readonly struct ArcPoint
    {
        internal readonly double X, Y, Z;
        internal ArcPoint(double x, double y, double z) { X = x; Y = y; Z = z; }
    }

    internal readonly struct ArcFace
    {
        internal readonly ArcPoint A, B, C, D;
        internal readonly int Paint;
        internal ArcFace(ArcPoint a, ArcPoint b, ArcPoint c, ArcPoint d, int paint)
        {
            A = a; B = b; C = c; D = d; Paint = paint;
        }
    }

    internal static class ArcGeometry
    {
        internal const double Radius = 8.2, HalfHeight = 0.9;
        internal const double Rpm = 4;
        private const int White = 0, Shadow = 1, Steel = 2, Teal = 3, Gold = 4, Window = 5;
        private const double Turn = 2 * Math.PI;

        // Conservative test against the rotor's full swept disk plus a small margin.
        // Return clear only when the box is outside the cylinder or inside its bore.
        internal static bool Overlaps(double x, double y, double z, double dx, double dy, double dz)
        {
            if (Math.Abs(y) - dy > HalfHeight) return false;
            double nearX = Math.Max(0, Math.Abs(x) - dx), nearZ = Math.Max(0, Math.Abs(z) - dz);
            if (nearX * nearX + nearZ * nearZ > Radius * Radius) return false;
            double farX = Math.Abs(x) + dx, farZ = Math.Abs(z) + dz;
            return !(farX * farX + farZ * farZ < 1);
        }

        private static ArcPoint Point(double angle, double radius, double height, double lateral = 0)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle);
            return new ArcPoint(c * radius - s * lateral, height, s * radius + c * lateral);
        }

        private static void Strip(List<ArcFace> mesh, double a, double b,
            double r1, double y1, double r2, double y2, int paint)
        {
            mesh.Add(new ArcFace(Point(a, r1, y1), Point(a, r2, y2),
                                 Point(b, r2, y2), Point(b, r1, y1), paint));
        }

        // Box section rotated into the radial direction. A separate quad per face
        // keeps the rails' hard edges when Unity recalculates the vertex normals.
        private static void Rail(List<ArcFace> faces, double angle, double start, double end,
                                 double offset, double width, double h, int color)
        {
            var a = Point(angle, start, -h, offset - width);
            var b = Point(angle, end, -h, offset - width);
            var c = Point(angle, end, h, offset - width);
            var d = Point(angle, start, h, offset - width);
            var e = Point(angle, start, -h, offset + width);
            var f = Point(angle, end, -h, offset + width);
            var g = Point(angle, end, h, offset + width);
            var k = Point(angle, start, h, offset + width);
            faces.Add(new ArcFace(a, d, c, b, color));
            faces.Add(new ArcFace(e, f, g, k, color));
            faces.Add(new ArcFace(a, b, f, e, color));
            faces.Add(new ArcFace(d, k, g, c, color));
            faces.Add(new ArcFace(a, e, k, d, color));
            faces.Add(new ArcFace(b, c, g, f, color));
        }

        internal static List<ArcFace> Build()
        {
            const int segments = 96;
            var faces = new List<ArcFace>(1550);
            for (int i = 0; i < segments; i++)
            {
                double a = Turn * i / segments, b = Turn * (i + 1) / segments;
                int panel = i % 8 == 0 ? Steel : (i % 16 == 1 ? Teal : White);
                int trim = i < 2 || i >= segments - 2 ? Gold : Teal;
                Strip(faces, a, b, 8, -0.48, 8, 0.48, panel);
                Strip(faces, a, b, 8, 0.48, 7.76, 0.72, trim);
                Strip(faces, a, b, 7.76, 0.72, 6.54, 0.72, panel);
                Strip(faces, a, b, 6.54, 0.72, 6.3, 0.48, Steel);
                Strip(faces, a, b, 6.3, 0.48, 6.3, -0.48, Shadow);
                Strip(faces, a, b, 6.3, -0.48, 6.54, -0.72, Steel);
                Strip(faces, a, b, 6.54, -0.72, 7.76, -0.72, panel);
                Strip(faces, a, b, 7.76, -0.72, 8, -0.48, trim);
                if (i % 8 != 0)
                {
                    Strip(faces, a, b, 8.012, -0.25, 8.012, 0.25, Shadow);
                    Strip(faces, a + 0.009, b - 0.009, 8.025, -0.15, 8.025, 0.15,
                          i % 5 == 0 ? Gold : Window);
                }
                if (i % 2 == 0)
                {
                    double end = a + 2 * Turn / segments;
                    Strip(faces, a, end, 1.55, -0.46, 1.55, 0.46, i % 8 == 0 ? Gold : Shadow);
                    Strip(faces, a, end, 1.55, 0.46, 1.17, 0.46, Steel);
                    Strip(faces, a, end, 1.17, -0.46, 1.55, -0.46, Steel);
                }
            }
            for (int i = 0; i < 6; i++)
            {
                double angle = i * Turn / 6;
                Rail(faces, angle, 1.45, 6.45, 0, 0.23, 0.17, Shadow);
                foreach (double offset in new[] { -0.32, 0.32 })
                    Rail(faces, angle, 1.4, 6.4, offset, 0.11, 0.23, White);
                for (int j = 0; j < 5; j++)
                {
                    double start = 1.65 + j * 1.09;
                    Rail(faces, angle, start, start + 0.16, 0, 0.47, 0.26, j == 2 ? Gold : Steel);
                }
                Rail(faces, angle, 5.92, 6.49, 0, 0.61, 0.41, i == 0 ? Gold : Teal);
            }
            return faces;
        }
    }
}
