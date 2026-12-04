// Vorschau und Pruefung des eingebauten Recycler-Modells ab Plugin 1.2.0 (nur Vorschau).
// Ergebnis in <Ausgabeordner>:
//  A2_huellenpruefung.txt  Huellenpruefung alt/neu und Roentgen-Zaehlung (sichtbare Rueckseiten je Ansicht)
//  A2_roentgen.png         alt/neu aus sechs Richtungen ohne Boden, Rueckseiten magenta
//  A2_vergleich.png        alt (1.1.0) neben neu, sechs Richtungen, mit den Laufzeit-Texturen und UVs des Plugins
//  A2_*.png                grosse Ansichten des neuen Modells
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace RecyclerModel
{
    static partial class Designs
    {
        static readonly string[] ViewNames = { "vorne", "rechts (Zahnräder)", "hinten", "links", "schräg von oben", "schräg von unten" };
        static readonly V3[] ViewEyes = {
            new V3(0.5f, 1.9f, 5.9f), new V3(5.9f, 1.9f, 0.6f), new V3(-0.5f, 1.9f, -5.6f),
            new V3(-5.9f, 1.9f, -0.2f), new V3(-3.4f, 5.4f, 3.8f), new V3(3.6f, -1.9f, 4.2f) };
        static readonly V3 ViewTarget = new V3(0.05f, 1.05f, 0.30f);

        static int A2Previews(string outDir)
        {
            Directory.CreateDirectory(outDir);
            DateTime t0 = DateTime.Now;
            Model oldM = HopperGrinder(), newM = HopperGrinder2();
            Model oldG = HopperGrinder(), newG = HopperGrinder2();
            oldG.Ground(9f); newG.Ground(9f);

            StringBuilder rep = new StringBuilder();
            rep.AppendLine("Huellenpruefung Recycler-Modell, " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            rep.AppendLine("Regel wie im Plugin: Wicklung je Dreieck nach der Ecken-Normalen; Unity zeichnet nur Vorderseiten.");
            rep.AppendLine();
            rep.Append(Checks.Report("alt (Plugin 1.1.0)", Checks.Hull(oldM)));
            Checks.Result rn = Checks.Hull(newM);
            rep.Append(Checks.Report("neu (Plugin 1.2.0)", rn));
            int meshErrors, ruleErrors;
            rep.Append(Checks.UnityMesh(newM, MeshBuild.Build(newM, BigPivot, SmallPivot), out meshErrors));
            rep.AppendLine(Checks.MaterialRuleTests(out ruleErrors));
            rn.Failed += meshErrors + ruleErrors;
            rep.AppendLine();

            // Roentgen: alle Dreiecke zeichnen, Rueckseiten magenta; von aussen darf keine zu sehen sein.
            rep.AppendLine("Roentgen (ohne Boden; sichtbare Rueckseiten-Pixel bei 960 x 730):");
            List<Bitmap> xr = new List<Bitmap>();
            int newBack = 0;
            foreach (bool isNew in new[] { false, true })
            {
                StringBuilder line = new StringBuilder(isNew ? "  neu: " : "  alt: ");
                for (int v = 0; v < ViewEyes.Length; v++)
                {
                    Renderer r = new Renderer { XRay = true, Textured = true, TexVersion = isNew ? 2 : 1, W = 480, H = 365, Eye = ViewEyes[v], Target = ViewTarget };
                    xr.Add(r.Render(isNew ? newM : oldM));
                    line.Append(ViewNames[v]).Append(' ').Append(r.LastBackPixels).Append(v + 1 < ViewEyes.Length ? ", " : "");
                    if (isNew) newBack += r.LastBackPixels;
                }
                rep.AppendLine(line.ToString());
            }
            Sheet(Path.Combine(outDir, "A2_roentgen.png"), xr, 6, 480, 365, new[] { "alt (1.1.0)", "neu (1.2.0)" }, ViewNames, true);
            foreach (Bitmap b in xr) b.Dispose();

            // Vergleich alt/neu mit den Laufzeit-Texturen (alt: 1.1.0-Texturen, neu: 1.2.0 mit Normalen).
            List<Bitmap> cmp = new List<Bitmap>();
            for (int v = 0; v < ViewEyes.Length; v++)
                foreach (bool isNew in new[] { false, true })
                {
                    bool below = ViewEyes[v].Y < 0;
                    Renderer r = new Renderer { Textured = true, TexVersion = isNew ? 2 : 1, W = 560, H = 426, Eye = ViewEyes[v], Target = ViewTarget };
                    cmp.Add(r.Render(isNew ? (below ? newM : newG) : (below ? oldM : oldG)));
                }
            Sheet(Path.Combine(outDir, "A2_vergleich.png"), cmp, 2, 560, 426, ViewNames, new[] { "alt (1.1.0)", "neu (1.2.0)" }, false);
            foreach (Bitmap b in cmp) b.Dispose();

            // Grosse Ansichten neu.
            Big(newG, "A2_vorne-links.png", new V3(-3.4f, 2.6f, 4.4f), new V3(0, 0.95f, 0.1f), outDir);
            Big(newG, "A2_vorne-rechts.png", new V3(3.3f, 2.4f, 4.1f), new V3(0, 0.95f, 0.1f), outDir);
            Big(newG, "A2_hinten-links.png", new V3(-3.6f, 2.5f, -3.9f), new V3(0, 0.95f, 0.0f), outDir);
            Big(newG, "A2_nah-zahnraeder.png", new V3(2.6f, 1.6f, 2.0f), new V3(0.55f, 1.0f, 0.25f), outDir);
            Big(newG, "A2_nah-maul.png", new V3(-0.9f, 1.25f, 2.3f), new V3(-0.15f, 0.75f, 0.6f), outDir);

            rep.AppendLine();
            rep.AppendLine("Ergebnis: " + (rn.Failed == 0 && newBack == 0 ? "neu bestanden (alle Huellen geschlossen und nach aussen, keine Rueckseite sichtbar)" : "neu NICHT bestanden"));
            File.WriteAllText(Path.Combine(outDir, "A2_huellenpruefung.txt"), rep.ToString(), new UTF8Encoding(false));
            Console.Write(rep.ToString());
            Console.WriteLine("Dauer " + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s");
            return rn.Failed == 0 && newBack == 0 ? 0 : 3;
        }

        static void Big(Model m, string file, V3 eye, V3 target, string outDir)
        {
            Renderer r = new Renderer { Textured = true, TexVersion = 2, Eye = eye, Target = target };
            using (Bitmap b = r.Render(m)) b.Save(Path.Combine(outDir, file), ImageFormat.Png);
        }

        // Bilder im Raster: cols Spalten; Zeilen- und Spaltentitel. byRow: Bilder liegen zeilenweise je rowTitles-Eintrag.
        static void Sheet(string file, List<Bitmap> imgs, int cols, int w, int h, string[] rowTitles, string[] colTitles, bool byRow)
        {
            int rows = (imgs.Count + cols - 1) / cols, lw = 150, th = 30, pad = 8;
            using (Bitmap sheet = new Bitmap(lw + cols * (w + pad) + pad, th + rows * (h + pad) + pad))
            using (Graphics g = Graphics.FromImage(sheet))
            using (Font f = new Font("Segoe UI", 12, FontStyle.Bold))
            using (Brush txt = new SolidBrush(Color.FromArgb(235, 225, 205)))
            {
                g.Clear(Color.FromArgb(24, 24, 28));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                for (int c = 0; c < cols && c < colTitles.Length; c++) g.DrawString(colTitles[c], f, txt, lw + pad + c * (w + pad), 5);
                for (int r = 0; r < rows && r < rowTitles.Length; r++)
                    g.DrawString(rowTitles[r], f, txt, new RectangleF(6, th + pad + r * (h + pad) + h / 2 - 20, lw - 10, 60));
                for (int i = 0; i < imgs.Count; i++)
                {
                    int r = i / cols, c = i % cols;
                    g.DrawImage(imgs[i], new Rectangle(lw + pad + c * (w + pad), th + pad + r * (h + pad), w, h));
                }
                sheet.Save(file, ImageFormat.Png);
            }
        }
    }
}
