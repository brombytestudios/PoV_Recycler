// Entwurf A "Trichter-Zerleger", Stand Plugin 1.1.0. Seit 1.2.0 nur noch Vorschau (Vergleich alt/neu); eingebaut ist DesignA2.cs.
// Ohne Boden; die Vorschau setzt ihn.
// Masse in Metern, Boden y = 0, Vorderseite +z. Bewegliche Teile: Part 1 = grosses Zahnrad, Part 2 = kleines Zahnrad + Kurbel,
// beide drehen um die x-Achse durch ihren Drehpunkt (Zaehne 14 : 8, gegenlaeufig).
using System;

namespace RecyclerModel
{
    static partial class Designs
    {
        // Stand 1.1.0 (nur noch Vorschau, zum Vergleich alt/neu).
        static readonly V3 BigPivotA1 = new V3(0.86f, 0.78f, 0.0f), SmallPivotA1 = new V3(0.86f, 1.20f, 0.42f);
        // --- A: Trichter-Zerleger ---
        public static Model HopperGrinder()
        {
            Model m = new Model { Name = "A_Trichter-Zerleger", Title = "A  Trichter-Zerleger" };
            B(m, 0, 0.17f, 0, 2.1f, 0.34f, 1.5f, M.Stone, 0.05f);
            // Holzkorpus mit Eckpfosten und Eisenbaendern
            B(m, 0, 0.79f, -0.05f, 1.5f, 0.9f, 1.1f, M.Wood, 0.02f, 0, 0, 0, 0);
            float[] s = { -1, 1 };
            foreach (float a in s) foreach (float b in s) B(m, a * 0.76f, 0.80f, -0.05f + b * 0.56f, 0.13f, 0.94f, 0.13f, M.Beam, 0.02f, 0, 0, 0, 1);
            foreach (float y in new[] { 0.50f, 1.10f }) B(m, 0, y, -0.05f, 1.56f, 0.07f, 1.16f, M.Iron, 0.01f);
            foreach (float y in new[] { 0.50f, 1.10f }) Rivets(m, P(-0.6f, y, 0.53f), P(0.6f, y, 0.53f), 5, P(0, 0, 1));
            B(m, 0, 1.28f, -0.05f, 1.66f, 0.07f, 1.24f, M.Beam, 0.02f, 0, 0, 0, 0);
            // Trichter mit Eisenrand und Beute
            m.Hopper(Xf.At(0, 1.31f, -0.08f), 0.62f, 0.52f, 1.34f, 1.08f, 0.78f, 0.06f, M.Wood);
            B(m, 0, 2.10f, -0.08f + 0.54f, 1.40f, 0.07f, 0.08f, M.Iron, 0.01f);
            B(m, 0, 2.10f, -0.08f - 0.54f, 1.40f, 0.07f, 0.08f, M.Iron, 0.01f);
            B(m, 0.67f, 2.10f, -0.08f, 0.08f, 0.07f, 1.16f, M.Iron, 0.01f);
            B(m, -0.67f, 2.10f, -0.08f, 0.08f, 0.07f, 1.16f, M.Iron, 0.01f);
            m.Dome(Xf.At(0, 1.86f, -0.08f), 0.44f, 0.20f, 14, M.Scrap, 0.2f, 3);
            Sword(m, P(0.22f, 2.10f, 0.0f), 160, 20);
            m.Cyl(Xf.Make(P(-0.24f, 2.05f, -0.22f), 28, 15, 12), 0.22f, 0.05f, 16, M.Wood); // Rundschild
            m.Cyl(Xf.Make(P(-0.24f, 2.07f, -0.21f), 28, 15, 12), 0.07f, 0.07f, 10, M.Iron);
            m.Ring(Xf.Make(P(-0.24f, 2.05f, -0.22f), 28, 15, 12), 0.23f, 0.20f, 0.055f, 16, M.Iron);
            // Zahnraeder mit Kurbel auf der rechten Seite
            m.Part = BigGear;
            Xf big = Xf.Make(BigPivotA1, 0, 0, 90);
            m.Gear(big, 0.36f, 0.45f, 14, 0.08f, M.Iron);
            m.Cyl(Xf.Make(P(0.92f, 0.78f, 0.0f), 0, 0, 90), 0.09f, 0.08f, 12, M.Bronze);
            m.Part = SmallGear;
            Xf small = Xf.Make(SmallPivotA1, 0, 0, 90);
            m.Gear(small, 0.17f, 0.24f, 8, 0.08f, M.Bronze);
            m.Cyl(Xf.Make(P(0.92f, 1.20f, 0.42f), 0, 0, 90), 0.05f, 0.08f, 10, M.Iron);
            B(m, 0.96f, 1.20f, 0.56f, 0.04f, 0.06f, 0.30f, M.Iron, 0.01f);
            m.Cyl(Xf.Make(P(1.04f, 1.20f, 0.69f), 0, 0, 90), 0.03f, 0.18f, 8, M.Beam);
            m.Part = 0;
            // Maul, Rutsche und Ausgabekiste vorne
            B(m, 0, 0.72f, 0.505f, 0.62f, 0.28f, 0.05f, M.Iron, 0.01f);
            B(m, 0, 0.72f, 0.53f, 0.50f, 0.18f, 0.02f, M.Coal, 0f);
            B(m, 0, 0.53f, 0.76f, 0.44f, 0.03f, 0.62f, M.Wood, 0.005f, 36, 0, 0, 2);
            B(m, 0.23f, 0.57f, 0.76f, 0.03f, 0.08f, 0.62f, M.Iron, 0.005f, 36);
            B(m, -0.23f, 0.57f, 0.76f, 0.03f, 0.08f, 0.62f, M.Iron, 0.005f, 36);
            Crate(m, 0, 1.12f, 0.72f, 0.30f, 0.46f);
            m.Dome(Xf.At(-0.14f, 0.05f, 1.12f), 0.17f, 0.20f, 12, M.Scrap, 0.3f, 5);
            m.Dome(Xf.At(0.15f, 0.05f, 1.12f), 0.16f, 0.17f, 12, M.Scrap, 0.3f, 6);
            B(m, 0.12f, 0.24f, 1.1f, 0.24f, 0.05f, 0.08f, M.Iron, 0.01f, 0, 30, 8);
            B(m, -0.1f, 0.26f, 1.13f, 0.22f, 0.05f, 0.08f, M.Bronze, 0.01f, 0, -20, -6);
            // Runentafel (Disenchant) links vom Maul
            B(m, -0.48f, 0.86f, 0.52f, 0.34f, 0.40f, 0.05f, M.Stone, 0.015f);
            Rune(m, P(-0.48f, 0.86f, 0.55f), 0.30f, 0, M.Azure);
            m.Glow(P(-0.48f, 0.9f, 0.85f), AzureCol, 1.1f);
            return m;
        }
    }
}
