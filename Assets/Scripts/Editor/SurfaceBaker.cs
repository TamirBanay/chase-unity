using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Makes the city's photo textures (Resources/World) from ambientCG materials (CC0) and sets up the car models.
    /// The source files are not in the repository. To run it again, unzip the 1K-JPG downloads named below into one folder:
    ///   CHASE_TEXTURES=/that/folder Unity -batchmode -quit -projectPath . -executeMethod Chase.EditorTools.SurfaceBaker.Bake
    /// </summary>
    public static class SurfaceBaker
    {
        const string Out = "Assets/Resources/World/";
        static readonly string[] Facades = { "Facade021A", "Facade022A", "Facade023A", "Facade024A", "Facade025A" };

        public static void Bake()
        {
            for (int i = 0; i < Facades.Length; i++)
            {
                // alpha marks the window glass: the only perfectly smooth part of the wall
                var c = Source(Facades[i], "Color"); var rough = Source(Facades[i], "Roughness").GetPixels();
                var px = c.GetPixels();
                for (int k = 0; k < px.Length; k++) px[k].a = 1f - Mathf.SmoothStep(0f, 1f, (rough[k].r - .06f) / .12f);
                Save("Facade" + (i + 1), px, c.width, c.height, 1024);
            }
            foreach (var (name, src) in new[] { ("Concrete", "Concrete034"), ("Grass", "Grass005"), ("Stones", "PavingStones153"), ("Bricks", "Bricks097"), ("Asphalt", "Asphalt033") })
            {
                var t = Source(src, "Color");
                Save(name, t.GetPixels(), t.width, t.height, 512);
            }
            var normal = Source("Asphalt033", "NormalGL");
            Save("AsphaltNormal", normal.GetPixels(), normal.width, normal.height, 512, false);
            RoadBaker.Asphalt = Source("Asphalt033", "Color");
            RoadBaker.Bake();

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Models/Vehicles" }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                imp.isReadable = true; // Cars/VehicleMesh merges the parts into one mesh
                imp.importAnimation = false;
                imp.SaveAndReimport();
            }
            Debug.Log("SurfaceBaker done");
        }

        static Texture2D Source(string material, string map)
        {
            string dir = System.Environment.GetEnvironmentVariable("CHASE_TEXTURES");
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(System.IO.File.ReadAllBytes($"{dir}/{material}/x/{material}_1K-JPG_{map}.jpg"));
            return t;
        }

        static void Save(string name, Color[] px, int w, int h, int size, bool colour = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels(px);
            System.IO.Directory.CreateDirectory(Out);
            string path = Out + name + ".png";
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.mipmapEnabled = true;
            imp.sRGBTexture = colour;
            imp.anisoLevel = 4;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.maxTextureSize = size;
            imp.alphaIsTransparency = false;
            imp.SaveAndReimport();
        }
    }
}
