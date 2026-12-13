using UnityEngine;

namespace Chase
{
    public struct CarParts
    {
        public Transform model;
        public Renderer red, blue; // police light bar (null for the player)
    }

    /// <summary>Builds a blocky car from cubes. Its front points along local +Z.</summary>
    public static class CarModel
    {
        static readonly Color Glass = Prims.Hex("#1c2836");
        static readonly Color Tyre = Prims.Hex("#15171a");
        static readonly Color Lamp = Prims.Hex("#fff6c8");
        static readonly Color CopWhite = Prims.Hex("#eef0f3");
        static readonly Color CopBlack = Prims.Hex("#16181c");
        public static readonly Color RedOn = Prims.Hex("#ff3d47"), RedOff = Prims.Hex("#5a1c22");
        public static readonly Color BlueOn = Prims.Hex("#2f86ff"), BlueOff = Prims.Hex("#1d3a66");

        static readonly Color Trim = Prims.Hex("#23262c");
        static readonly Color TailLight = Prims.Hex("#ff2a3a");

        public static CarParts Build(Transform parent, Color body, bool police)
        {
            var model = new GameObject("Model").transform;
            model.SetParent(parent, false);
            var paint = police ? CopWhite : body;

            Prims.Box(model, new Vector3(0f, .52f, 0f), new Vector3(1.6f, .5f, 2.8f), paint);             // body
            Prims.Box(model, new Vector3(0f, 1f, -.12f), new Vector3(1.38f, .48f, 1.5f), Glass);          // cabin windows
            Prims.Box(model, new Vector3(0f, 1.27f, -.15f), new Vector3(1.42f, .1f, 1.3f), paint);        // roof
            Prims.Box(model, new Vector3(0f, .34f, 1.43f), new Vector3(1.64f, .2f, .12f), Trim);          // bumpers
            Prims.Box(model, new Vector3(0f, .34f, -1.43f), new Vector3(1.64f, .2f, .12f), Trim);
            foreach (var x in new[] { -.5f, .5f })
            {
                Prims.GlowBox(model, new Vector3(x, .62f, 1.42f), new Vector3(.38f, .16f, .06f), Lamp, 2.2f);
                Prims.GlowBox(model, new Vector3(x, .62f, -1.42f), new Vector3(.36f, .14f, .06f), TailLight, 1.6f);
            }
            foreach (var x in new[] { -.8f, .8f })
            foreach (var z in new[] { -.9f, .9f })
            {
                var wheel = Prims.Box(model, new Vector3(x, .3f, z), new Vector3(.6f, .12f, .6f), Tyre, PrimitiveType.Cylinder);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // axle along X
            }

            var parts = new CarParts { model = model };
            if (police)
            {
                Prims.Box(model, new Vector3(0f, .55f, .05f), new Vector3(1.62f, .3f, 1.1f), CopBlack);   // doors
                Prims.Box(model, new Vector3(0f, 1.36f, -.15f), new Vector3(1.1f, .08f, .4f), CopBlack);  // light bar base
                parts.red = Prims.GlowBox(model, new Vector3(-.3f, 1.47f, -.15f), new Vector3(.48f, .16f, .32f), RedOn, 4f)
                                 .GetComponent<Renderer>();
                parts.blue = Prims.Box(model, new Vector3(.3f, 1.47f, -.15f), new Vector3(.48f, .16f, .32f), BlueOff)
                                  .GetComponent<Renderer>();
            }
            return parts;
        }

        /// <summary>The material for a police light: glowing when on, dark when off.</summary>
        public static Material LightMat(Color on, Color off, bool lit) => lit ? Prims.Glow(on, 4f) : Prims.Mat(off);
    }
}
