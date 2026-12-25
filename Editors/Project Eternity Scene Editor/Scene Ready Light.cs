using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A light to start from, made for the way the camera looks: X to the right, Y up, Z toward the viewer.
    /// </summary>
    public sealed class SceneReadyLight
    {
        public readonly string Name;
        public readonly Vector3 Ambient;
        public readonly Vector3 Direction;
        public readonly Vector3 Color;
        public readonly Vector3 SecondDirection;
        public readonly Vector3 SecondColor;

        private SceneReadyLight(string Name, Vector3 Ambient, Vector3 Direction, Vector3 Color, Vector3 SecondDirection, Vector3 SecondColor)
        {
            this.Name = Name;
            this.Ambient = Ambient;
            this.Direction = Vector3.Normalize(Direction);
            this.Color = Color;
            this.SecondDirection = Vector3.Normalize(SecondDirection);
            this.SecondColor = SecondColor;
        }

        /// <summary>
        /// Those that suit a group: the scenery of a game world, or people. The first one suits most scenes.
        /// </summary>
        public static List<SceneReadyLight> GetAll(string LightingGroup)
        {
            List<SceneReadyLight> ListReadyLight = new List<SceneReadyLight>();
            if (LightingGroup == SceneLight.WorldGroup)
            {
                AddWorldLights(ListReadyLight);
            }
            else
            {
                AddPeopleLights(ListReadyLight);
            }

            return ListReadyLight;
        }

        private static void AddPeopleLights(List<SceneReadyLight> ListReadyLight)
        {
            ListReadyLight.Add(new SceneReadyLight("Portrait", new Vector3(0.46f, 0.46f, 0.54f), new Vector3(-0.3f, 0.45f, 0.85f), new Vector3(0.92f, 0.8f, 0.68f),
                new Vector3(0.7f, 0.5f, -0.5f), new Vector3(0.7f, 0.84f, 1.15f)));
            ListReadyLight.Add(new SceneReadyLight("Soft daylight", new Vector3(0.68f, 0.69f, 0.74f), new Vector3(-0.25f, 0.8f, 0.55f), new Vector3(0.58f, 0.55f, 0.5f),
                new Vector3(0.7f, 0.2f, 0.4f), new Vector3(0.16f, 0.18f, 0.22f)));
            ListReadyLight.Add(new SceneReadyLight("Sunset behind", new Vector3(0.44f, 0.37f, 0.42f), new Vector3(0.7f, 0.35f, -0.6f), new Vector3(1.5f, 0.85f, 0.45f),
                new Vector3(-0.4f, 0.3f, 0.85f), new Vector3(0.5f, 0.44f, 0.48f)));
            ListReadyLight.Add(new SceneReadyLight("Night", new Vector3(0.17f, 0.21f, 0.34f), new Vector3(0.65f, 0.65f, 0.1f), new Vector3(0.45f, 0.6f, 1f),
                new Vector3(-0.5f, 0.2f, 0.8f), new Vector3(0.12f, 0.14f, 0.22f)));
            ListReadyLight.Add(new SceneReadyLight("Fire below", new Vector3(0.22f, 0.17f, 0.18f), new Vector3(-0.15f, -0.6f, 0.75f), new Vector3(1.3f, 0.7f, 0.3f),
                new Vector3(0.6f, 0.5f, -0.6f), new Vector3(0.2f, 0.26f, 0.5f)));
            ListReadyLight.Add(new SceneReadyLight("Film noir", new Vector3(0.01f, 0.01f, 0.014f), new Vector3(-0.95f, 0.22f, 0.12f), new Vector3(1.75f, 1.6f, 1.4f),
                new Vector3(0.5f, 0.4f, -0.8f), new Vector3(0.1f, 0.13f, 0.22f)));
            ListReadyLight.Add(new SceneReadyLight("Silhouette", Vector3.Zero, new Vector3(0.5f, 0.45f, -0.85f), new Vector3(1.5f, 1.3f, 1.1f),
                new Vector3(-0.5f, 0.45f, -0.85f), new Vector3(0.6f, 0.52f, 0.44f)));
            ListReadyLight.Add(new SceneReadyLight("Neon", new Vector3(0.03f, 0.012f, 0.05f), new Vector3(-1f, 0.12f, 0.25f), new Vector3(1.5f, 0.12f, 0.85f),
                new Vector3(1f, 0.1f, 0.2f), new Vector3(0.05f, 0.95f, 1.5f)));
        }

        private static void AddWorldLights(List<SceneReadyLight> ListReadyLight)
        {
            ListReadyLight.Add(new SceneReadyLight("Clear day", new Vector3(0.4f, 0.43f, 0.5f), new Vector3(-0.5f, 0.75f, 0.45f), new Vector3(1.45f, 1.32f, 1.1f),
                new Vector3(0.4f, 0.85f, 0.2f), new Vector3(0.16f, 0.18f, 0.22f)));
            ListReadyLight.Add(new SceneReadyLight("Sunset facing us", new Vector3(0.13f, 0.07f, 0.09f), new Vector3(0.1f, 0.16f, -1f), new Vector3(2.4f, 1f, 0.38f),
                new Vector3(0f, 0.6f, 0.8f), new Vector3(0.06f, 0.05f, 0.1f)));
            ListReadyLight.Add(new SceneReadyLight("Moonlight", new Vector3(0.02f, 0.032f, 0.075f), new Vector3(0.5f, 0.6f, -0.4f), new Vector3(0.18f, 0.32f, 0.66f),
                new Vector3(0f, 1f, 0f), Vector3.Zero));
            ListReadyLight.Add(new SceneReadyLight("Storm", new Vector3(0.12f, 0.15f, 0.17f), new Vector3(-0.4f, 0.8f, -0.3f), new Vector3(0.24f, 0.28f, 0.3f),
                new Vector3(0f, 1f, 0f), new Vector3(0.05f, 0.06f, 0.07f)));
            ListReadyLight.Add(new SceneReadyLight("Black", Vector3.Zero, new Vector3(0f, 1f, 0f), Vector3.Zero, new Vector3(0f, 1f, 0f), Vector3.Zero));
        }
    }
}
