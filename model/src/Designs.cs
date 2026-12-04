// Vorschau: Entwuerfe B und C sowie Main (Entwurf A und die Hilfen liegen in DesignA.cs). Masse in Metern, Boden y = 0, Vorderseite +z.
// Aufruf: Make-Previews.exe <Ausgabeordner>  ->  je Entwurf zwei Ansichten + Uebersicht _entwuerfe.png
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace RecyclerModel
{
    static partial class Designs
    {

        // --- B: Funkenschmiede ---
        public static Model EmberForge()
        {
            Model m = new Model { Name = "B_Funkenschmiede", Title = "B  Funkenschmiede" };
            m.Ground(9f);
            B(m, 0, 0.30f, 0, 2.2f, 0.60f, 1.3f, M.Stone, 0.05f);
            B(m, 0, 0.62f, 0, 2.26f, 0.06f, 1.36f, M.Stone, 0.02f);
            // Funkenschale mit Glut, Haube und Kamin
            m.Cyl(Xf.At(-0.55f, 0.77f, -0.05f), 0.30f, 0.26f, 20, M.Iron, true, true, 0.50f);
            m.Ring(Xf.At(-0.55f, 0.90f, -0.05f), 0.53f, 0.47f, 0.05f, 20, M.Iron);
            m.Dome(Xf.At(-0.55f, 0.84f, -0.05f), 0.46f, 0.14f, 16, M.Ember, 0.12f, 9);
            for (int i = 0; i < 7; i++)
            {
                double a = i * 2.3; float rr = 0.12f + 0.06f * (i % 3);
                B(m, -0.55f + (float)Math.Cos(a) * rr, 0.94f, -0.05f + (float)Math.Sin(a) * rr, 0.09f, 0.06f, 0.08f, M.Coal, 0.015f, 10 * i, 37 * i, 5 * i);
            }
            m.Glow(P(-0.55f, 1.25f, 0.1f), EmberCol, 2.4f);
            foreach (float x in new[] { -0.97f, -0.13f }) B(m, x, 1.25f, -0.52f, 0.06f, 1.24f, 0.06f, M.Iron, 0.01f);
            m.Cyl(Xf.At(-0.55f, 1.72f, -0.18f), 0.56f, 0.40f, 20, M.Iron, false, true, 0.18f);
            m.Ring(Xf.At(-0.55f, 1.53f, -0.18f), 0.58f, 0.52f, 0.05f, 20, M.Iron);
            m.Cyl(Xf.At(-0.55f, 2.25f, -0.18f), 0.15f, 0.66f, 14, M.Iron);
            m.Ring(Xf.At(-0.55f, 2.56f, -0.18f), 0.19f, 0.15f, 0.06f, 14, M.Iron);
            // Schleifrad im Holzbock mit Kurbel, Funken und Auffangrinne
            float wx = 0.55f, wy = 1.12f;
            m.Cyl(Xf.Make(P(wx, wy, 0.05f), 0, 0, 90), 0.44f, 0.15f, 28, M.Rock);
            m.Ring(Xf.Make(P(wx, wy, 0.05f), 0, 0, 90), 0.45f, 0.43f, 0.155f, 28, M.Iron);
            m.Cyl(Xf.Make(P(wx, wy, 0.05f), 0, 0, 90), 0.04f, 0.70f, 8, M.Iron);
            foreach (float d in new[] { -0.24f, 0.24f })
            {
                B(m, wx + d, 0.92f, 0.05f, 0.11f, 0.56f, 0.14f, M.Beam, 0.02f, 0, 0, 0, 1);
                B(m, wx + d, 0.67f, 0.05f, 0.14f, 0.08f, 0.5f, M.Beam, 0.02f, 0, 0, 0, 2);
            }
            B(m, wx + 0.36f, wy, 0.18f, 0.04f, 0.06f, 0.28f, M.Iron, 0.01f);
            m.Cyl(Xf.Make(P(wx + 0.44f, wy, 0.31f), 0, 0, 90), 0.03f, 0.18f, 8, M.Beam);
            B(m, wx, 0.70f, 0.44f, 0.34f, 0.05f, 0.24f, M.Iron, 0.01f, -12);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                B(m, wx - 0.12f + 0.25f * Tex.Hash(i, 1, 2), 0.78f + 0.35f * t * Tex.Hash(i, 2, 3), 0.50f + 0.25f * t, 0.025f, 0.025f, 0.025f, M.Ember, 0f, i * 20, i * 13, 0);
            }
            m.Glow(P(wx, 0.9f, 0.6f), EmberCol, 1.0f);
            // Blasebalg links
            // Blasebalg links am Herd: zwei Brettdeckel, dicker Lederbalg mit Falten, Griffe, Duese in den Herd
            Xf bel = Xf.Make(P(-1.36f, 0.42f, 0.05f), 0, 0, -12);
            m.Box(Xf.At(0, 0, 0).Then(bel), P(0.50f, 0.20f, 0.30f), M.Leather, 0.05f);
            foreach (float fx in new[] { -0.14f, 0.0f, 0.14f }) m.Box(Xf.At(fx, 0, 0).Then(bel), P(0.03f, 0.23f, 0.33f), M.Leather, 0.012f);
            m.Box(Xf.At(-0.02f, 0.12f, 0).Then(bel), P(0.60f, 0.035f, 0.30f), M.Wood, 0.01f, 0);
            m.Box(Xf.At(-0.02f, -0.12f, 0).Then(bel), P(0.60f, 0.035f, 0.30f), M.Wood, 0.01f, 0);
            m.Box(Xf.At(-0.42f, 0.13f, 0).Then(bel), P(0.26f, 0.04f, 0.06f), M.Beam, 0.01f, 0);
            m.Box(Xf.At(-0.42f, -0.13f, 0).Then(bel), P(0.26f, 0.04f, 0.06f), M.Beam, 0.01f, 0);
            m.Cyl(Xf.Make(P(0.36f, 0, 0), 0, 0, 90).Then(bel), 0.045f, 0.24f, 8, M.Iron, true, true, 0.03f);
            B(m, -1.36f, 0.14f, 0.05f, 0.16f, 0.28f, 0.16f, M.Beam, 0.02f, 0, 0, 0, 1);
            // Zwei Ausgabekisten: Schrott (Salvage) und Azurit-Staub (Disenchant)
            Crate(m, -0.48f, 1.05f, 0.62f, 0.32f, 0.44f);
            m.Dome(Xf.At(-0.58f, 0.05f, 1.05f), 0.16f, 0.22f, 12, M.Scrap, 0.3f, 7);
            m.Dome(Xf.At(-0.36f, 0.05f, 1.05f), 0.15f, 0.18f, 12, M.Scrap, 0.3f, 8);
            B(m, -0.44f, 0.27f, 1.04f, 0.22f, 0.05f, 0.08f, M.Iron, 0.01f, 0, 25, 6);
            Crate(m, 0.48f, 1.05f, 0.62f, 0.32f, 0.44f);
            m.Dome(Xf.At(0.48f, 0.05f, 1.05f), 0.17f, 0.30f, 14, M.Dust, 0.1f, 4);
            m.Glow(P(0.48f, 0.55f, 1.15f), AzureCol, 1.0f);
            Rune(m, P(0, 0.33f, 0.665f), 0.26f, 0, M.Azure);
            m.Glow(P(0, 0.35f, 0.95f), AzureCol, 0.8f);
            return m;
        }

        // --- C: Runenmuehle ---
        public static Model RuneMill()
        {
            Model m = new Model { Name = "C_Runenmuehle", Title = "C  Runenmuehle" };
            m.Ground(9f);
            m.Cyl(Xf.At(0, 0.2f, 0), 1.0f, 0.40f, 28, M.Stone);
            m.Ring(Xf.At(0, 0.39f, 0), 1.03f, 0.97f, 0.06f, 28, M.Stone);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f + 22.5f;
                double ar = a * Math.PI / 180;
                V3 c = P((float)Math.Cos(ar) * 1.005f, 0.2f, (float)Math.Sin(ar) * 1.005f);
                Rune(m, c, 0.20f, 90 - a, M.Azure);
            }
            m.Glow(P(0.4f, 0.3f, 1.4f), AzureCol, 1.4f);
            m.Glow(P(-1.1f, 0.3f, 0.6f), AzureCol, 1.0f);
            // Bodenstein und Laeufer mit Eisenreif
            m.Cyl(Xf.At(0, 0.56f, 0), 0.74f, 0.32f, 28, M.Rock);
            m.Cyl(Xf.At(0, 0.86f, 0), 0.66f, 0.26f, 28, M.Rock);
            m.Ring(Xf.At(0, 0.86f, 0), 0.69f, 0.655f, 0.11f, 28, M.Iron);
            m.Cyl(Xf.At(0, 0.995f, 0), 0.13f, 0.01f, 12, M.Coal);
            // Welle, Goepelbalken mit Griffen
            m.Cyl(Xf.At(0, 1.64f, 0), 0.06f, 1.32f, 10, M.Iron);
            B(m, 0, 1.18f, 0, 2.3f, 0.11f, 0.11f, M.Beam, 0.02f, 0, 28, 0, 0);
            double br = 28 * Math.PI / 180;
            foreach (float s in new[] { -1f, 1f })
            {
                V3 e = P(s * 1.05f * (float)Math.Cos(br), 1.33f, -s * 1.05f * (float)Math.Sin(br));
                m.Cyl(Xf.At(e.X, e.Y, e.Z), 0.045f, 0.30f, 8, M.Beam);
            }
            m.Ring(Xf.At(0, 1.18f, 0), 0.11f, 0.06f, 0.16f, 10, M.Iron);
            // Galgen mit Trichter
            // Galgen ueber der Welle: Pfosten am Rand des Sockels, Querbalken traegt das Wellenlager
            foreach (float s in new[] { -1f, 1f })
            {
                B(m, s * 0.90f, 1.35f, -0.30f, 0.15f, 1.95f, 0.15f, M.Beam, 0.025f, 0, 0, 0, 1);
                Rune(m, P(s * 0.90f, 1.55f, -0.22f), 0.22f, 0, M.Azure);
                B(m, s * 0.68f, 2.05f, -0.30f, 0.09f, 0.6f, 0.09f, M.Beam, 0.015f, 0, 0, s * 45, 1);
            }
            B(m, 0, 2.30f, -0.30f, 2.15f, 0.16f, 0.16f, M.Beam, 0.03f, 0, 0, 0, 0);
            B(m, 0, 2.30f, -0.08f, 0.22f, 0.12f, 0.40f, M.Beam, 0.02f, 0, 0, 0, 2); // Ausleger zum Lager
            m.Ring(Xf.At(0, 2.24f, 0), 0.11f, 0.06f, 0.14f, 10, M.Iron);
            m.Hopper(Xf.At(-0.50f, 1.62f, -0.12f), 0.26f, 0.26f, 0.70f, 0.62f, 0.52f, 0.05f, M.Wood);
            m.Ring(Xf.At(-0.50f, 2.15f, -0.12f), 0.47f, 0.43f, 0.04f, 4, M.Iron);
            m.Dome(Xf.At(-0.50f, 1.94f, -0.12f), 0.24f, 0.17f, 12, M.Scrap, 0.25f, 11);
            Sword(m, P(-0.42f, 2.18f, -0.06f), 165, 35);
            m.Cyl(Xf.Make(P(-0.36f, 1.38f, -0.08f), 0, 0, 28), 0.06f, 0.46f, 10, M.Iron);
            B(m, -0.50f, 1.62f, -0.12f, 0.06f, 0.06f, 0.06f, M.Iron, 0f);
            // Ausguss in einen Eimer mit Azurit-Staub
            B(m, 0, 0.47f, 0.86f, 0.16f, 0.05f, 0.40f, M.Iron, 0.005f, 22);
            m.Cyl(Xf.At(0, 0.17f, 1.32f), 0.21f, 0.34f, 16, M.Wood, true, true, 0.25f);
            m.Ring(Xf.At(0, 0.08f, 1.32f), 0.225f, 0.20f, 0.04f, 16, M.Iron);
            m.Ring(Xf.At(0, 0.28f, 1.32f), 0.245f, 0.22f, 0.04f, 16, M.Iron);
            m.Dome(Xf.At(0, 0.33f, 1.32f), 0.21f, 0.10f, 12, M.Dust, 0.1f, 2);
            m.Glow(P(0, 0.6f, 1.45f), AzureCol, 0.9f);
            return m;
        }

        // Aufruf: Make-Previews.exe <Ausgabeordner> [a2|entwuerfe]. Standard a2 = Pruefung und Vorschau des eingebauten Modells.
        static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : "preview";
            string mode = args.Length > 1 ? args[1] : "a2";
            return mode == "entwuerfe" ? Entwuerfe(outDir) : A2Previews(outDir);
        }

        // Die drei Entwuerfe vom 03.12.2026 (A, B, C) und die Ingame-Ansicht von A in Plugin 1.1.0.
        static int Entwuerfe(string outDir)
        {
            Directory.CreateDirectory(outDir);
            Model a0 = HopperGrinder(); a0.Ground(9f);
            List<Model> models = new List<Model> { a0, EmberForge(), RuneMill() };
            List<Bitmap> fronts = new List<Bitmap>();
            foreach (Model m in models)
            {
                Renderer r = new Renderer();
                if (m.Name.StartsWith("C")) { r.Target = P(0, 1.15f, 0); r.Eye = P(-3.9f, 3.0f, 5.0f); }
                if (m.Name.StartsWith("B")) { r.Target = P(0, 1.2f, 0.1f); r.Eye = P(-3.8f, 2.8f, 5.1f); }
                DateTime t0 = DateTime.Now;
                Bitmap a = r.Render(m);
                a.Save(Path.Combine(outDir, m.Name + "_vorne-links.png"), ImageFormat.Png);
                V3 e = r.Eye; r.Eye = P(-e.X * 0.95f, e.Y * 0.9f, e.Z * 0.92f);
                Bitmap b = r.Render(m);
                b.Save(Path.Combine(outDir, m.Name + "_vorne-rechts.png"), ImageFormat.Png);
                b.Dispose();
                fronts.Add(a);
                Console.WriteLine(m.Name + ": " + m.Tris.Count + " Dreiecke, " + (DateTime.Now - t0).TotalSeconds.ToString("F1") + " s");
            }
            // Uebersicht nebeneinander mit Titel
            int tw = 620, th = (int)(tw * 760f / 1000f);
            using (Bitmap sheet = new Bitmap(tw * fronts.Count + 20 * (fronts.Count + 1), th + 70))
            using (Graphics g = Graphics.FromImage(sheet))
            using (Font f = new Font("Segoe UI", 16, FontStyle.Bold))
            using (Brush txt = new SolidBrush(Color.FromArgb(235, 225, 205)))
            {
                g.Clear(Color.FromArgb(24, 24, 28));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                for (int i = 0; i < fronts.Count; i++)
                {
                    int x = 20 + i * (tw + 20);
                    g.DrawImage(fronts[i], new Rectangle(x, 50, tw, th));
                    g.DrawString(models[i].Title, f, txt, x, 12);
                }
                sheet.Save(Path.Combine(outDir, "_entwuerfe.png"), ImageFormat.Png);
            }
            foreach (Bitmap bm in fronts) bm.Dispose();
            // "Ingame"-Ansicht von A: dieselben gebackenen Texturen und UVs wie im Plugin (Surfaces.cs)
            Renderer ri = new Renderer { Textured = true, TexVersion = 1 };
            using (Bitmap a = ri.Render(a0)) a.Save(Path.Combine(outDir, "A_Ingame_vorne-links.png"), ImageFormat.Png);
            V3 ei = ri.Eye; ri.Eye = P(-ei.X * 0.95f, ei.Y * 0.9f, ei.Z * 0.92f);
            using (Bitmap b = ri.Render(a0)) b.Save(Path.Combine(outDir, "A_Ingame_vorne-rechts.png"), ImageFormat.Png);
            ri.Eye = P(2.3f, 1.7f, 2.3f); ri.Target = P(0.35f, 0.95f, 0.25f);
            using (Bitmap c = ri.Render(a0)) c.Save(Path.Combine(outDir, "A_Ingame_nah.png"), ImageFormat.Png);
            Console.WriteLine("A Ingame-Ansicht: 3 Bilder");            return 0;
        }
    }
}
