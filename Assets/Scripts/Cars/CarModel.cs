using UnityEngine;

namespace Chase
{
    public enum CopKind { Car, Bike, Swat, Boss }

    public struct CarParts
    {
        public Transform model;
        public Renderer red, blue; // police light bar (null for the player)
    }

    /// <summary>Builds a car: a Kenney low-poly model when present, otherwise blocks. Its front points along local +Z.</summary>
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

        static readonly Color SwatBlue = Prims.Hex("#27324a");
        static readonly Color Rider = Prims.Hex("#1e2738");
        static readonly Color Helmet = Prims.Hex("#eef0f3");

        /// <summary>The Kenney model for each garage car (Resources/Models/Cars).</summary>
        public static string ModelFor(string carId) => carId switch
        {
            "sport" => "sedan-sports",
            "van" => "van",
            "turbo" => "taxi",
            _ => "sedan",
        };

        const string CarsFolder = "Models/Cars/";

        /// <summary>
        /// Which column of the car kit's colour atlas holds each model's body paint (found from the models' UVs:
        /// the swatch with the most surface in the row of paint colours). Used to repaint the body (Core/Paints.cs).
        /// </summary>
        static int BodySwatch(string model) => model switch
        {
            "taxi" => 9,
            "van" => 15,
            _ => 13, // sedan and sedan-sports
        };
        static readonly Color SwatTint = Prims.Hex("#6f7fa8"); // darkens the SUV into an armoured look
        static readonly Color BossTint = Prims.Hex("#8a3a44"); // the interceptor: a big dark-red SUV

        static readonly Color Shade = new Color(.02f, .02f, .05f, .8f);

        /// <summary>A soft dark patch under a car, so it sits on the road instead of floating over it.</summary>
        public static void GroundShade(Transform parent, float width = 2.7f, float length = 4.5f) =>
            Prims.SoftFlat(parent, new Vector3(0f, .03f, 0f), new Vector2(width, length), Prims.SoftMat(Shade, Prims.SoftShape.Box, false));

        public static CarParts Build(Transform parent, Color body, bool police, CopKind kind = CopKind.Car, string carId = "sedan",
                                     string paint = null)
        {
            var parts = BuildCar(parent, body, police, kind, carId, paint);
            bool big = kind == CopKind.Swat || kind == CopKind.Boss;
            GroundShade(parts.model, kind == CopKind.Bike ? 1.3f : big ? 3.3f : 2.7f, kind == CopKind.Bike ? 2.8f : big ? 5.6f : 4.5f);
            return parts;
        }

        static CarParts BuildCar(Transform parent, Color body, bool police, CopKind kind, string carId, string paint)
        {
            if (police && kind == CopKind.Bike) return BuildBike(parent);

            // real low-poly models when they are there; the box cars below are the fallback
            // models are drawn a little larger than the collision circle so they read well from the camera
            var fit = police
                ? kind == CopKind.Boss ? ModelLibrary.Spawn(CarsFolder + "suv", parent, 4.7f, BossTint)
                : kind == CopKind.Swat ? ModelLibrary.Spawn(CarsFolder + "suv", parent, 4.1f, SwatTint)
                                       : ModelLibrary.Spawn(CarsFolder + "police", parent, 3.4f)
                : ModelLibrary.Spawn(CarsFolder + ModelFor(carId), parent, 3.4f);
            // a paint redraws the body colour only (windows, tyres and lights stay)
            if (fit.root && !police && !string.IsNullOrEmpty(paint) && paint != Paints.Stock)
                ModelLibrary.Paint(fit.root, BodySwatch(ModelFor(carId)), paint);
            if (fit.root) return WithLights(fit, police, kind == CopKind.Swat || kind == CopKind.Boss);

            if (police && (kind == CopKind.Swat || kind == CopKind.Boss)) return BuildSwat(parent);

            var model = new GameObject("Model").transform;
            model.SetParent(parent, false);
            var bodyColor = police ? CopWhite : !string.IsNullOrEmpty(paint) && paint != Paints.Stock ? Prims.Hex(Paints.Get(paint).Hex) : body;

            Prims.Box(model, new Vector3(0f, .52f, 0f), new Vector3(1.6f, .5f, 2.8f), bodyColor);             // body
            Prims.Box(model, new Vector3(0f, 1f, -.12f), new Vector3(1.38f, .48f, 1.5f), Glass);          // cabin windows
            Prims.Box(model, new Vector3(0f, 1.27f, -.15f), new Vector3(1.42f, .1f, 1.3f), bodyColor);        // roof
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

        /// <summary>A police motorbike: narrow, with a rider and one flashing light on each side.</summary>
        static CarParts BuildBike(Transform parent)
        {
            var model = new GameObject("Model").transform;
            model.SetParent(parent, false);
            Prims.Box(model, new Vector3(0f, .55f, 0f), new Vector3(.5f, .4f, 1.9f), CopWhite);           // frame
            Prims.Box(model, new Vector3(0f, .62f, .25f), new Vector3(.62f, .3f, .6f), CopBlack);         // tank
            Prims.Box(model, new Vector3(0f, 1.05f, -.2f), new Vector3(.55f, .7f, .45f), Rider);          // rider
            Prims.Box(model, new Vector3(0f, 1.55f, -.15f), new Vector3(.42f, .38f, .42f), Helmet);       // helmet
            Prims.Box(model, new Vector3(0f, .85f, .7f), new Vector3(.8f, .08f, .1f), Trim);              // handlebar
            foreach (var z in new[] { -.75f, .75f })
            {
                var wheel = Prims.Box(model, new Vector3(0f, .32f, z), new Vector3(.64f, .1f, .64f), Tyre, PrimitiveType.Cylinder);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Prims.GlowBox(model, new Vector3(0f, .7f, .98f), new Vector3(.3f, .16f, .06f), Lamp, 2.2f);
            var parts = new CarParts { model = model };
            parts.red = Prims.GlowBox(model, new Vector3(-.22f, .82f, -.9f), new Vector3(.2f, .2f, .2f), RedOn, 4f).GetComponent<Renderer>();
            parts.blue = Prims.Box(model, new Vector3(.22f, .82f, -.9f), new Vector3(.2f, .2f, .2f), BlueOff).GetComponent<Renderer>();
            return parts;
        }

        /// <summary>An armoured SWAT van: big, dark and heavy.</summary>
        static CarParts BuildSwat(Transform parent)
        {
            var model = new GameObject("Model").transform;
            model.SetParent(parent, false);
            Prims.Box(model, new Vector3(0f, .95f, 0f), new Vector3(2.1f, 1.3f, 3.6f), SwatBlue);         // body
            Prims.Box(model, new Vector3(0f, 1.25f, 1.55f), new Vector3(1.9f, .45f, .25f), Glass);        // windscreen
            Prims.Box(model, new Vector3(0f, .45f, 1.86f), new Vector3(2.2f, .35f, .18f), Trim);          // ram bar
            Prims.Box(model, new Vector3(0f, .4f, -1.86f), new Vector3(2.15f, .25f, .14f), Trim);
            Prims.Box(model, new Vector3(0f, 1.62f, -.3f), new Vector3(1.7f, .06f, 2.4f), Prims.Hex("#36425e")); // roof panel
            foreach (var x in new[] { -.6f, .6f })
            {
                Prims.GlowBox(model, new Vector3(x, .78f, 1.81f), new Vector3(.4f, .18f, .06f), Lamp, 2.2f);
                Prims.GlowBox(model, new Vector3(x, .78f, -1.81f), new Vector3(.38f, .16f, .06f), TailLight, 1.6f);
            }
            foreach (var x in new[] { -1.02f, 1.02f })
            foreach (var z in new[] { -1.15f, 1.15f })
            {
                var wheel = Prims.Box(model, new Vector3(x, .4f, z), new Vector3(.8f, .16f, .8f), Tyre, PrimitiveType.Cylinder);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Prims.Box(model, new Vector3(0f, 1.66f, .9f), new Vector3(1.5f, .1f, .4f), CopBlack);
            var parts = new CarParts { model = model };
            parts.red = Prims.GlowBox(model, new Vector3(-.4f, 1.78f, .9f), new Vector3(.62f, .18f, .34f), RedOn, 4f).GetComponent<Renderer>();
            parts.blue = Prims.Box(model, new Vector3(.4f, 1.78f, .9f), new Vector3(.62f, .18f, .34f), BlueOff).GetComponent<Renderer>();
            return parts;
        }

        /// <summary>Adds the flashing light bar on the roof of a police model.</summary>
        static CarParts WithLights(ModelLibrary.Fitted fit, bool police, bool swat)
        {
            // a holder for the extra parts so the fitted model's scale does not apply to them
            var model = new GameObject("Model").transform;
            model.SetParent(fit.root.parent, false);
            fit.root.SetParent(model, true);
            var parts = new CarParts { model = model };
            if (!police) return parts;

            float y = fit.height - (swat ? -.04f : .1f), z = swat ? .7f : -.1f, w = swat ? .55f : .42f;
            Prims.Box(model, new Vector3(0f, y - .05f, z), new Vector3(w * 2.3f, .06f, .34f), CopBlack);
            parts.red = Prims.GlowBox(model, new Vector3(-w / 1.6f, y, z), new Vector3(w, .14f, .28f), RedOn, 4f).GetComponent<Renderer>();
            parts.blue = Prims.Box(model, new Vector3(w / 1.6f, y, z), new Vector3(w, .14f, .28f), BlueOff).GetComponent<Renderer>();
            return parts;
        }

        /// <summary>
        /// The material for a police light: glowing when on, dark when off. At night the lights are much brighter
        /// (bloom spreads them into a halo) and the "off" side keeps a dim glow, so police stay easy to see.
        /// </summary>
        public static Material LightMat(Color on, Color off, bool lit)
        {
            bool night = Weather.Current == WeatherKind.Night;
            if (lit) return Prims.Glow(on, night ? 14f : 4f);
            return night ? Prims.Glow(on, 1.6f) : Prims.Mat(off);
        }
    }
}
