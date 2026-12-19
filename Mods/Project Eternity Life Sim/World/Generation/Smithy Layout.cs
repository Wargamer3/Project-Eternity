using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SmithyLayout
    {
        internal const string WorkName = "Blacksmith";
        internal const float Meter = PracticeMath.UnitsPerMeter;
        internal const float Front = -2.5f;

        const float FloorTop = 0.03f;
        const string SmithyModels = "Content/Life Sim/Assets/Models/Blacksmith/";
        const string AnvilModel = "Content/Life Sim/Assets/Models/Town/Anvil.glb";
        const string BucketModel = "Content/Life Sim/Assets/Models/Imported/Demonic Village/Props/Bucket.glb";

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        internal SmithyLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            DemonicWorkshop.Build(Buildings, true);
            AddFixture(SmithyModels + "Stone Hearth.glb", "Tavern Fire Pit", new Vector3(1.37f, FloorTop, 1.56f), new Vector3(-0.64412f, 0f, -0.47f),
                new Vector3(0.64234f, 0.36395f, 0.51234f));

            // The anvil is the existing Forge work station. The hearth supplies the light and fire.
            AddFixture(AnvilModel, "Forge", new Vector3(0.93f, FloorTop, -0.3f), new Vector3(-0.3829f, 0f, -0.308309f), new Vector3(0.36155f, 0.702625f, 0.305659f));
            AddFixture(SmithyModels + "Workbench.glb", null, new Vector3(-1.82f, FloorTop + 0.00764f, 0.75f), new Vector3(-0.37357f, -0.00764f, -0.65103f),
                new Vector3(0.37357f, 0.52391f, 0.64935f));
            AddFixture(BucketModel, null, new Vector3(1.86f, FloorTop + 0.00744f, 0.59f), new Vector3(-0.16373f, -0.00744f, -0.16437f),
                new Vector3(0.20950f, 0.35998f, 0.16373f));

            string Base = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in Buildings)
            {
                if (!File.Exists(Path.Combine(Base, Building.Model)))
                {
                    return false;
                }
            }
            foreach (FurnitureItem Fixture in Furniture)
            {
                if (!File.Exists(Path.Combine(Base, Fixture.Model)))
                {
                    return false;
                }
            }
            return true;
        }

        void AddFixture(string Model, string Interaction, Vector3 Origin, Vector3 Min, Vector3 Max)
        {
            FurnitureItem Piece = new FurnitureItem();
            Piece.Kind = BoxKind.SmallCube;
            Piece.Interaction = Interaction;
            Piece.FitModel(Model, Origin, Min, Max, 0f, new Vector3(0.48f, 0.43f, 0.35f));
            Furniture.Add(Piece);
        }
    }
}

