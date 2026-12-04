// Entwurf A "Trichter-Zerleger", ueberarbeitet fuer Plugin 1.2.0 (Spieltest 1.1.0: "Potthaesslich, von der Seite kann
// man durchschauen"). Konzept wie A (Steinsockel, Holzkasten mit Trichter, Zahnraeder, Maul mit Rutsche, Ausgabekiste,
// Rune), aber alles aus echten Teilen: einzelne Bretter mit Fugen und dunklem Kern dahinter, Sockel aus unregelmaessigen
// Steinen mit Deckplatten, Eisenbaender und Beschlaege mit Nieten, Pfosten mit Kappen, Holz-Zahnrad mit Zapfen und
// Eisenreif, Maul mit Zaehnen, Kiste aus Brettern. Jeder Grundkoerper ist eine geschlossene Huelle (Checks.cs).
// Wird vom Plugin UND von der Vorschau kompiliert. Ohne Boden. Masse in Metern, Boden y = 0, Vorderseite +z.
// Aussenmasse wie 1.1.0: x -1,05 .. 1,13 (Kurbel), z -0,75 .. 1,36 (Kiste), y 0 .. ~2,3 (Beute im Trichter).
using System;

namespace RecyclerModel
{
    static partial class Designs
    {
        public const int BigTeeth = 14, SmallTeeth = 8;
        public static readonly V3 BigPivot = new V3(0.90f, 0.88f, -0.02f), SmallPivot = new V3(0.90f, 1.33f, 0.44f);

        // Masse des Korpus
        const float PlTop = 0.38f;                 // Oberkante Sockel
        const float BodyTop = 1.28f;               // Oberkante Korpus (unter dem Deckel)
        const float HX = 0.70f, ZF = 0.46f, ZB = -0.56f, PlankT = 0.045f;
        const float HopB = 1.33f, HopT = 2.11f, HopZ = -0.08f;

        // Brett: Mitte c, Laengsrichtung along, Aussennormale normal; leicht unregelmaessig (Drehung, Dicke, Versatz).
        static void Plank(Model m, V3 c, V3 along, V3 normal, float len, float width, float thick, int mat, int seed)
        {
            V3 n = normal.N, a = along.N;
            V3 across = V3.Cross(n, a).N;
            float ang = J(seed, 1, 0.012f);
            V3 a2 = (a + across * ang).N;
            V3 x2 = V3.Cross(n, a2).N;
            V3 c2 = c + n * J(seed, 2, 0.004f) + a2 * J(seed, 3, 0.006f);
            float t2 = thick * (1f + J(seed, 4, 0.12f));
            int s = m.Tris.Count;
            m.Box(Xf.FromAxes(c2, a2, n, x2), new V3(len - Math.Abs(J(seed, 5, 0.012f)), t2, width), mat, 0.009f, AxisOf(a2));
            m.Displace(s, 0.0035f, 2.5f, seed);
        }

        // Unregelmaessiger Stein (Mitte c, Achsen along/up/out, Groesse len x h x depth).
        static void Stone(Model m, V3 c, V3 along, V3 outward, float len, float h, float depth, int seed)
        {
            V3 up = V3.Cross(outward, along).N;
            if (up.Y < 0) up = -up;
            int s = m.Tris.Count;
            m.Box(Xf.FromAxes(c, along.N, up, outward.N), new V3(len, h, depth), M.Stone, Math.Min(0.035f, h * 0.22f), AxisOf(along));
            m.Displace(s, Math.Min(0.018f, h * 0.12f), 3.2f, seed);
        }

        // Niete (Halbkugel mit Boden) auf einer Flaeche mit Normale n.
        static void Rivet(Model m, V3 p, V3 n, float r = 0.018f)
        {
            V3 nn = n.N;
            V3 t = Math.Abs(nn.Y) < 0.9f ? V3.Cross(nn, V3.Up).N : V3.Cross(nn, new V3(1, 0, 0)).N;
            V3 b = V3.Cross(t, nn).N;
            m.Dome(Xf.FromAxes(p - nn * 0.001f, t, nn, b), r, r * 0.65f, 6, M.Iron, 0f, 1, true); // 1 mm eingesenkt
        }

        // Eine Reihe Steine entlang einer Seite des Sockels.
        static void StoneRun(Model m, V3 start, V3 dir, float length, V3 outward, float y0, float h, float depth, int seed)
        {
            float s = 0f; int i = 0;
            while (s < length - 0.01f)
            {
                float len = 0.34f + 0.18f * Tex.Hash(seed, i, 5);
                if (length - (s + len) < 0.22f) len = length - s;
                float hh = h - 0.012f + J(seed, i + 50, 0.008f);
                V3 c = start + dir * (s + len / 2f) + outward * (-depth / 2f + J(seed, i + 90, 0.010f)) + new V3(0, y0 + hh / 2f, 0);
                Stone(m, c, dir, outward, len - 0.016f, hh, depth + J(seed, i + 130, 0.02f), seed * 31 + i);
                s += len; i++;
            }
        }

        // Eine Seite des Trichters aus Brettern (b0/t0 = Mitte der Unter-/Oberkante, U = Laengsrichtung, hb/ht = halbe Laenge).
        static void HopperSide(Model m, V3 b0, V3 t0, V3 U, float hb, float ht, bool shortSide, int seed)
        {
            V3 V = (t0 - b0).N; float L = (t0 - b0).Len;
            V3 N = V3.Cross(U, V).N;
            V3 mid = new V3(0, b0.Y, HopZ);
            if (V3.Dot(N, new V3(b0.X - mid.X, 0, b0.Z - mid.Z)) < 0) N = -N;
            const int rows = 5;
            for (int k = 0; k < rows; k++)
            {
                float f = (k + 0.5f) / rows;
                float half = hb + (ht - hb) * f + (shortSide ? -PlankT * 0.6f : PlankT * 0.4f);
                Plank(m, b0 + V * (f * L) + N * (PlankT / 2f), U, N, 2f * half, L / rows - 0.012f, PlankT, M.Wood, seed + k);
            }
            // Eisenband in der Mitte mit Nieten je Brett
            V3 sc = b0 + V * (L / 2f) + N * (PlankT + 0.007f);
            m.Box(Xf.FromAxes(sc, U, N, V), new V3(0.07f, 0.014f, L - 0.08f), M.Iron, 0.004f);
            for (int k = 0; k < rows; k++) Rivet(m, b0 + V * ((k + 0.5f) / rows * L) + N * (PlankT + 0.014f), N, 0.016f);
        }

        public static Model HopperGrinder2()
        {
            Model m = new Model { Name = "A2_Trichter-Zerleger", Title = "A  Trichter-Zerleger (neu)" };
            float[] sg = { -1, 1 };

            // --- Sockel: Kern, zwei Steinlagen im Verband, Deckplatten ---
            B(m, 0, 0.17f, 0, 1.90f, 0.33f, 1.30f, M.Rock, 0.02f);
            const float W = 2.10f, D = 1.50f, d = 0.24f;
            for (int course = 0; course < 2; course++)
            {
                float y0 = course == 0 ? 0f : 0.165f, h = course == 0 ? 0.165f : 0.16f;
                bool longFull = course == 0;
                float lx = longFull ? W : W - 2 * d, lz = longFull ? D - 2 * d : D;
                StoneRun(m, new V3(-lx / 2, 0, D / 2), new V3(1, 0, 0), lx, new V3(0, 0, 1), y0, h, d, 100 + course * 10);
                StoneRun(m, new V3(lx / 2, 0, -D / 2), new V3(-1, 0, 0), lx, new V3(0, 0, -1), y0, h, d, 101 + course * 10);
                StoneRun(m, new V3(W / 2, 0, lz / 2), new V3(0, 0, -1), lz, new V3(1, 0, 0), y0, h, d, 102 + course * 10);
                StoneRun(m, new V3(-W / 2, 0, -lz / 2), new V3(0, 0, 1), lz, new V3(-1, 0, 0), y0, h, d, 103 + course * 10);
            }
            for (int ix = 0; ix < 4; ix++)
                for (int iz = 0; iz < 3; iz++)
                {
                    int sd = 300 + ix * 7 + iz;
                    float cw = W / 4f, cd = D / 3f;
                    V3 c = new V3(-W / 2 + cw * (ix + 0.5f) + J(sd, 1, 0.01f), 0.325f + 0.0275f, -D / 2 + cd * (iz + 0.5f) + J(sd, 2, 0.01f));
                    Stone(m, c, new V3(1, 0, J(sd, 3, 0.03f)), new V3(-J(sd, 3, 0.03f), 0, 1), cw - 0.016f, 0.055f + J(sd, 4, 0.008f), cd - 0.016f, sd);
                }

            // --- Korpus: dunkler Kern, Bretter, Pfosten mit Kappen und Fussbaendern, Eisenbaender ---
            B(m, 0, (PlTop + BodyTop) / 2, (ZF + ZB) / 2, 2 * HX, BodyTop - PlTop, ZF - ZB, M.Coal, 0.01f);
            const int rowsB = 6;
            float rowH = (BodyTop - PlTop - 0.02f) / rowsB;
            for (int k = 0; k < rowsB; k++)
            {
                float y = PlTop + 0.01f + rowH * (k + 0.5f), w = rowH - 0.01f;
                bool mouthRow = y + w / 2 > 0.555f && y - w / 2 < 0.865f;
                // vorne (mit Maul-Oeffnung), hinten, rechts, links
                if (mouthRow)
                {
                    float l = HX - 0.31f;
                    Plank(m, new V3(-0.31f - l / 2, y, ZF + PlankT / 2), new V3(1, 0, 0), new V3(0, 0, 1), l, w, PlankT, M.Wood, 1000 + k);
                    Plank(m, new V3(0.31f + l / 2, y, ZF + PlankT / 2), new V3(1, 0, 0), new V3(0, 0, 1), l, w, PlankT, M.Wood, 1100 + k);
                }
                else Plank(m, new V3(0, y, ZF + PlankT / 2), new V3(1, 0, 0), new V3(0, 0, 1), 2 * HX, w, PlankT, M.Wood, 1000 + k);
                Plank(m, new V3(0, y, ZB - PlankT / 2), new V3(1, 0, 0), new V3(0, 0, -1), 2 * HX, w, PlankT, M.Wood, 1200 + k);
                Plank(m, new V3(HX + PlankT / 2, y, (ZF + ZB) / 2), new V3(0, 0, 1), new V3(1, 0, 0), ZF - ZB, w, PlankT, M.Wood, 1300 + k);
                Plank(m, new V3(-HX - PlankT / 2, y, (ZF + ZB) / 2), new V3(0, 0, 1), new V3(-1, 0, 0), ZF - ZB, w, PlankT, M.Wood, 1400 + k);
            }
            float[] postZ = { ZF + 0.025f, ZB - 0.025f };
            foreach (float sx in sg) foreach (float pz in postZ)
            {
                float px = sx * (HX + 0.035f);
                B(m, px, (PlTop + 1.40f) / 2, pz, 0.14f, 1.40f - PlTop, 0.14f, M.Beam, 0.02f, 0, 0, 0, 1);
                m.Cyl(Xf.Make(new V3(px, 1.435f, pz), 0, 45, 0), 0.10f, 0.07f, 4, M.Beam, true, false, 0.025f);
                B(m, px, PlTop + 0.05f, pz, 0.16f, 0.07f, 0.16f, M.Iron, 0.008f);
                B(m, px, 1.335f, pz, 0.16f, 0.05f, 0.16f, M.Iron, 0.008f);
            }
            foreach (float yb in new[] { 0.47f, 1.17f })
            {
                float zf = ZF + PlankT + 0.007f, zb = ZB - PlankT - 0.007f, xs = HX + PlankT + 0.007f;
                B(m, 0, yb, zf, 1.33f, 0.065f, 0.014f, M.Iron, 0.004f);
                B(m, 0, yb, zb, 1.33f, 0.065f, 0.014f, M.Iron, 0.004f);
                B(m, xs, yb, (ZF + ZB) / 2, 0.014f, 0.065f, 0.93f, M.Iron, 0.004f);
                B(m, -xs, yb, (ZF + ZB) / 2, 0.014f, 0.065f, 0.93f, M.Iron, 0.004f);
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.55f + 0.22f * i;
                    Rivet(m, new V3(x, yb, zf + 0.007f), new V3(0, 0, 1));
                    Rivet(m, new V3(x, yb, zb - 0.007f), new V3(0, 0, -1));
                }
                for (int i = 0; i < 4; i++)
                {
                    float z = ZB + 0.12f + 0.26f * i;
                    Rivet(m, new V3(xs + 0.007f, yb, z), new V3(1, 0, 0));
                    Rivet(m, new V3(-xs - 0.007f, yb, z), new V3(-1, 0, 0));
                }
            }

            // --- Deckel aus Brettern ---
            for (int k = 0; k < 6; k++)
            {
                float zc = ZB - PlankT + (ZF - ZB + 2 * PlankT) * (k + 0.5f) / 6f;
                Plank(m, new V3(0, BodyTop + 0.025f, zc), new V3(1, 0, 0), new V3(0, 1, 0), 1.46f, (ZF - ZB + 2 * PlankT) / 6f - 0.01f, 0.05f, M.Wood, 1500 + k);
            }

            // --- Trichter aus Brettern mit Eckleisten, Boden und Eisenrand ---
            const float bx = 0.31f, bz = 0.26f, tx = 0.67f, tz = 0.54f;
            HopperSide(m, new V3(0, HopB, HopZ + bz), new V3(0, HopT, HopZ + tz), new V3(1, 0, 0), bx, tx, false, 1600);
            HopperSide(m, new V3(0, HopB, HopZ - bz), new V3(0, HopT, HopZ - tz), new V3(1, 0, 0), bx, tx, false, 1610);
            HopperSide(m, new V3(bx, HopB, HopZ), new V3(tx, HopT, HopZ), new V3(0, 0, 1), bz, tz, true, 1620);
            HopperSide(m, new V3(-bx, HopB, HopZ), new V3(-tx, HopT, HopZ), new V3(0, 0, 1), bz, tz, true, 1630);
            foreach (float sx in sg) foreach (float sz in sg)
            {
                V3 lo = new V3(sx * bx, HopB, HopZ + sz * bz), hi = new V3(sx * tx, HopT, HopZ + sz * tz);
                V3 e = (hi - lo).N, outv = new V3(sx, 0, sz).N;
                V3 y2 = (outv - e * V3.Dot(outv, e)).N, z2 = V3.Cross(e, y2).N;
                m.Box(Xf.FromAxes((lo + hi) * 0.5f + y2 * (PlankT * 0.75f), e, y2, z2), new V3((hi - lo).Len + 0.04f, 0.075f, 0.075f), M.Beam, 0.012f, AxisOf(e));
            }
            B(m, 0, HopB + 0.02f, HopZ, 0.58f, 0.04f, 0.48f, M.Beam, 0.008f, 0, 0, 0, 0);
            float ro = PlankT * 0.9f;
            B(m, 0, HopT + 0.012f, HopZ + tz + ro, 2 * tx + 0.14f, 0.065f, 0.026f, M.Iron, 0.005f);
            B(m, 0, HopT + 0.012f, HopZ - tz - ro, 2 * tx + 0.14f, 0.065f, 0.026f, M.Iron, 0.005f);
            B(m, tx + ro, HopT + 0.012f, HopZ, 0.026f, 0.065f, 2 * tz + 0.14f, M.Iron, 0.005f);
            B(m, -tx - ro, HopT + 0.012f, HopZ, 0.026f, 0.065f, 2 * tz + 0.14f, M.Iron, 0.005f);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.56f + 0.28f * i;
                Rivet(m, new V3(x, HopT + 0.012f, HopZ + tz + ro + 0.013f), new V3(0, 0, 1), 0.015f);
                Rivet(m, new V3(x, HopT + 0.012f, HopZ - tz - ro - 0.013f), new V3(0, 0, -1), 0.015f);
            }

            // --- Beute im Trichter ---
            m.Dome(Xf.At(0, 1.86f, HopZ), 0.42f, 0.20f, 14, M.Scrap, 0.2f, 3, true);
            Sword(m, P(0.22f, 2.10f, 0.0f), 160, 20);
            m.Cyl(Xf.Make(P(-0.24f, 2.05f, -0.22f), 28, 15, 12), 0.22f, 0.05f, 16, M.Wood);
            m.Cyl(Xf.Make(P(-0.24f, 2.07f, -0.21f), 28, 15, 12), 0.07f, 0.07f, 10, M.Iron);
            m.Ring(Xf.Make(P(-0.24f, 2.05f, -0.22f), 28, 15, 12), 0.23f, 0.20f, 0.055f, 16, M.Iron);
            Xf axe = Xf.Make(P(0.06f, 2.02f, -0.30f), -25, 0, -35);
            m.Cyl(axe, 0.022f, 0.55f, 8, M.Beam);
            m.Box(Xf.At(0.06f, 0.22f, 0).Then(axe), P(0.14f, 0.10f, 0.026f), M.Iron, 0.006f);
            m.Box(Xf.At(0.135f, 0.22f, 0).Then(axe), P(0.03f, 0.17f, 0.02f), M.Scrap, 0.005f);

            // --- Maul mit Eisenrahmen und Zaehnen ---
            float zm = ZF + PlankT + 0.012f;
            B(m, 0, 0.88f, zm, 0.70f, 0.05f, 0.026f, M.Iron, 0.006f);
            B(m, 0, 0.54f, zm, 0.70f, 0.05f, 0.026f, M.Iron, 0.006f);
            B(m, -0.33f, 0.71f, zm, 0.05f, 0.39f, 0.026f, M.Iron, 0.006f);
            B(m, 0.33f, 0.71f, zm, 0.05f, 0.39f, 0.026f, M.Iron, 0.006f);
            foreach (float sx in sg) foreach (float yy in new[] { 0.54f, 0.88f }) Rivet(m, new V3(sx * 0.33f, yy, zm + 0.013f), new V3(0, 0, 1), 0.016f);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.24f + 0.12f * i;
                m.Cyl(Xf.Make(new V3(x, 0.815f, ZF + 0.03f), 0, 45, 180), 0.034f, 0.075f, 4, M.Iron, true, false, 0.004f);
                m.Cyl(Xf.Make(new V3(x + 0.06f, 0.605f, ZF + 0.03f), 0, 45, 0), 0.034f, 0.075f, 4, M.Iron, true, false, 0.004f);
            }

            // --- Rutsche aus Brettern mit Seitenleisten ---
            Xf ch = Xf.Make(P(0, 0.53f, 0.76f), 36, 0, 0);
            for (int i = -1; i <= 1; i++)
                m.Box(Xf.At(i * 0.145f, 0, 0).Then(ch), P(0.138f, 0.03f, 0.64f), M.Wood, 0.006f, 2);
            foreach (float sx in sg)
                m.Box(Xf.At(sx * 0.235f, 0.03f, 0).Then(ch), P(0.035f, 0.09f, 0.66f), M.Beam, 0.008f, 2);
            foreach (float zz in new[] { -0.2f, 0.2f })
                m.Box(Xf.At(0, -0.03f, zz).Then(ch), P(0.50f, 0.03f, 0.05f), M.Beam, 0.006f, 0);
            m.Box(Xf.At(0, 0.006f, 0.31f).Then(ch), P(0.46f, 0.035f, 0.03f), M.Iron, 0.006f);

            // --- Ausgabekiste aus Brettern, Eckleisten, Eisenband; Schrott und leuchtender Staub ---
            const float cz = 1.12f, cxw = 0.74f, cdz = 0.48f, chh = 0.32f;
            B(m, 0, 0.02f, cz, cxw - 0.04f, 0.04f, cdz - 0.04f, M.Wood, 0.006f, 0, 0, 0, 0);
            for (int k = 0; k < 2; k++)
            {
                float y = 0.04f + 0.075f + 0.145f * k;
                Plank(m, new V3(0, y, cz + cdz / 2 - 0.0175f), new V3(1, 0, 0), new V3(0, 0, 1), cxw - 0.02f, 0.138f, 0.035f, M.Wood, 1700 + k);
                Plank(m, new V3(0, y, cz - cdz / 2 + 0.0175f), new V3(1, 0, 0), new V3(0, 0, -1), cxw - 0.02f, 0.138f, 0.035f, M.Wood, 1710 + k);
                Plank(m, new V3(cxw / 2 - 0.0175f, y, cz), new V3(0, 0, 1), new V3(1, 0, 0), cdz - 0.07f, 0.138f, 0.035f, M.Wood, 1720 + k);
                Plank(m, new V3(-cxw / 2 + 0.0175f, y, cz), new V3(0, 0, 1), new V3(-1, 0, 0), cdz - 0.07f, 0.138f, 0.035f, M.Wood, 1730 + k);
            }
            foreach (float sx in sg) foreach (float sz in sg)
                B(m, sx * (cxw / 2 - 0.005f), chh / 2, cz + sz * (cdz / 2 - 0.005f), 0.055f, chh + 0.01f, 0.055f, M.Beam, 0.01f, 0, 0, 0, 1);
            B(m, 0, 0.25f, cz + cdz / 2 + 0.009f, cxw - 0.06f, 0.045f, 0.012f, M.Iron, 0.004f);
            B(m, 0, 0.25f, cz - cdz / 2 - 0.009f, cxw - 0.06f, 0.045f, 0.012f, M.Iron, 0.004f);
            for (int i = 0; i < 3; i++) Rivet(m, new V3(-0.22f + 0.22f * i, 0.25f, cz + cdz / 2 + 0.016f), new V3(0, 0, 1), 0.014f);
            m.Dome(Xf.At(-0.13f, 0.04f, cz - 0.02f), 0.18f, 0.21f, 10, M.Scrap, 0.3f, 5, true);
            m.Dome(Xf.At(0.17f, 0.04f, cz + 0.06f), 0.13f, 0.14f, 10, M.Dust, 0.25f, 7, true);
            B(m, 0.10f, 0.20f, cz - 0.08f, 0.24f, 0.05f, 0.08f, M.Iron, 0.01f, 0, 30, 8);
            B(m, -0.12f, 0.25f, cz + 0.02f, 0.22f, 0.05f, 0.08f, M.Bronze, 0.01f, 0, -20, -6);
            for (int i = 0; i < 4; i++)
                m.Cyl(Xf.Make(new V3(-0.20f + 0.09f * i, 0.20f + 0.03f * (i % 2), cz + 0.10f - 0.05f * i), 20 * (i % 2), 0, 15), 0.03f, 0.008f, 10, M.Bronze);

            // --- Runentafel (Disenchant) links vom Maul ---
            float zt = ZF + PlankT + 0.03f;
            int ts = m.Tris.Count;
            m.Box(Xf.At(-0.52f, 0.90f, zt), P(0.30f, 0.38f, 0.06f), M.Rock, 0.02f);
            m.Displace(ts, 0.006f, 6f, 77);
            Rune(m, P(-0.52f, 0.90f, zt + 0.032f), 0.27f, 0, M.Azure);
            foreach (float sx in sg) foreach (float sy in sg) Rivet(m, new V3(-0.52f + sx * 0.12f, 0.90f + sy * 0.16f, zt + 0.03f), new V3(0, 0, 1), 0.014f);
            m.Glow(P(-0.52f, 0.92f, 0.85f), AzureCol, 1.1f);
            m.Glow(P(0.17f, 0.35f, 1.20f), AzureCol, 0.6f);

            // --- Hammer am Haken, linke Seite ---
            m.Cyl(Xf.At(-0.79f, 0.86f, -0.20f), 0.02f, 0.36f, 8, M.Beam);
            B(m, -0.79f, 1.05f, -0.20f, 0.06f, 0.07f, 0.16f, M.Iron, 0.008f);
            B(m, -0.765f, 1.12f, -0.20f, 0.04f, 0.02f, 0.06f, M.Iron, 0.004f);

            // --- Lager (fest) ---
            B(m, HX + PlankT + 0.035f, BigPivot.Y, BigPivot.Z, 0.07f, 0.18f, 0.18f, M.Iron, 0.01f);
            foreach (float sy in sg) foreach (float sz in sg)
                Rivet(m, new V3(HX + PlankT + 0.07f, BigPivot.Y + sy * 0.06f, BigPivot.Z + sz * 0.06f), new V3(1, 0, 0), 0.013f);
            B(m, HX + 0.115f, SmallPivot.Y, SmallPivot.Z + 0.02f, 0.02f, 0.12f, 0.10f, M.Iron, 0.004f);

            // --- Grosses Zahnrad (dreht): Holzscheibe, Eisenreif, Zapfen, Kreuzband, Nabe, Achse ---
            m.Part = BigGear;
            Xf g = Xf.Make(BigPivot, 0, 0, 90);
            m.Cyl(g, 0.38f, 0.07f, 20, M.Wood);
            m.Ring(g, 0.405f, 0.375f, 0.08f, 20, M.Iron);
            for (int i = 0; i < BigTeeth; i++)
            {
                float a = 360f * i / BigTeeth; double ar = a * Math.PI / 180;
                V3 pos = BigPivot + new V3(0, (float)Math.Cos(ar) * 0.44f, (float)Math.Sin(ar) * 0.44f);
                m.Box(Xf.Make(pos, a, 0, 0), P(0.06f, 0.08f, 0.06f), M.Beam, 0.01f, 1);
            }
            foreach (float a in new[] { 45f, 135f })
                m.Box(Xf.Make(BigPivot + new V3(0.042f, 0, 0), a, 0, 0), P(0.012f, 0.70f, 0.05f), M.Iron, 0.004f);
            for (int i = 0; i < 4; i++)
            {
                double ar = (45 + 90 * i) * Math.PI / 180;
                Rivet(m, BigPivot + new V3(0.05f, (float)Math.Cos(ar) * 0.30f, (float)Math.Sin(ar) * 0.30f), new V3(1, 0, 0), 0.015f);
            }
            m.Cyl(Xf.Make(BigPivot + new V3(0.05f, 0, 0), 0, 0, 90), 0.085f, 0.06f, 10, M.Iron);
            m.Cyl(Xf.Make(BigPivot + new V3(-0.08f, 0, 0), 0, 0, 90), 0.04f, 0.20f, 8, M.Beam);

            // --- Kleines Zahnrad mit Kurbel (dreht) ---
            m.Part = SmallGear;
            m.Gear(Xf.Make(SmallPivot, 0, 0, 90), 0.16f, 0.23f, SmallTeeth, 0.07f, M.Bronze);
            m.Cyl(Xf.Make(SmallPivot + new V3(0.01f, 0, 0), 0, 0, 90), 0.05f, 0.10f, 10, M.Iron);
            m.Cyl(Xf.Make(SmallPivot + new V3(-0.06f, 0, 0), 0, 0, 90), 0.03f, 0.14f, 8, M.Iron);
            m.Box(Xf.At(SmallPivot.X + 0.06f, SmallPivot.Y, SmallPivot.Z + 0.11f), P(0.03f, 0.05f, 0.26f), M.Iron, 0.006f);
            m.Cyl(Xf.Make(SmallPivot + new V3(0.13f, 0, 0.22f), 0, 0, 90), 0.025f, 0.14f, 8, M.Beam);
            m.Part = 0;
            return m;
        }
    }
}
