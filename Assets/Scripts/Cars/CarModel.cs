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

        public static CarParts Build(Transform parent, Color body, bool police)
        {
            var model = new GameObject("Model").transform;
            model.SetParent(parent, false);

            Prims.Box(model, new Vector3(0f, .55f, 0f), new Vector3(1.6f, .6f, 2.8f), police ? CopWhite : body);
            Prims.Box(model, new Vector3(0f, 1.05f, -.15f), new Vector3(1.4f, .45f, 1.4f), Glass);
            Prims.Box(model, new Vector3(-.5f, .6f, 1.41f), new Vector3(.35f, .18f, .05f), Lamp);
            Prims.Box(model, new Vector3(.5f, .6f, 1.41f), new Vector3(.35f, .18f, .05f), Lamp);
            foreach (var x in new[] { -.82f, .82f })
            foreach (var z in new[] { -.9f, .9f })
                Prims.Box(model, new Vector3(x, .3f, z), new Vector3(.2f, .5f, .6f), Tyre);

            var parts = new CarParts { model = model };
            if (police)
            {
                Prims.Box(model, new Vector3(0f, .86f, 1.05f), new Vector3(1.62f, .04f, .7f), CopBlack);
                Prims.Box(model, new Vector3(0f, .86f, -1.15f), new Vector3(1.62f, .04f, .5f), CopBlack);
                parts.red = Prims.Box(model, new Vector3(-.35f, 1.36f, -.15f), new Vector3(.5f, .18f, .3f), RedOn).GetComponent<Renderer>();
                parts.blue = Prims.Box(model, new Vector3(.35f, 1.36f, -.15f), new Vector3(.5f, .18f, .3f), BlueOff).GetComponent<Renderer>();
            }
            return parts;
        }
    }
}
