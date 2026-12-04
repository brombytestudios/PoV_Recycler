// Laufzeit-Texturen fuer das eigene Recycler-Modell: selbst erzeugt, kachelbar, mit Mipmaps. Die Pixel rechnet
// model\src\Surfaces.cs (dieselbe Datei rendert die "Ingame"-Vorschau). Kein fremdes Bildmaterial.
// Farbe: sRGB, 512 px (Holz, Stein) bzw. 256 px. Normalmap (ab 1.2.0): linear, R = x, G = y, B = z, A = 1 - so liest
// Unitys UnpackNormal (RG oder AG) sie richtig; abschaltbar per Config [Model] Normal maps.
// Nur mit Grafik (nicht auf dem dedizierten Server).
using RecyclerModel;
using UnityEngine;

namespace Senfdeckel.PoVRecycler
{
    static class RecyclerTextures
    {
        public static void Make(int mat, bool withNormal, out Texture2D color, out Texture2D normal)
        {
            int n = Surfaces.SizeOf(mat);
            byte[] rgb, nrm;
            Surfaces.Bake(mat, out rgb, out nrm);
            color = Create(n, rgb, false, "senf_recycler_" + Surfaces.Name(mat));
            normal = withNormal ? Create(n, nrm, true, "senf_recycler_" + Surfaces.Name(mat) + "_n") : null;
        }

        static Texture2D Create(int n, byte[] rgb, bool linear, string name)
        {
            Color32[] px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(rgb[i * 3], rgb[i * 3 + 1], rgb[i * 3 + 2], 255);
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true, linear);
            t.name = name;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
