using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SawmillLayout
    {
        internal const string WorkName = "Sawmill";
        internal const float Front = -2.5f;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float FloorTop = 0.03f;
        const string Models = "Content/Life Sim/Assets/Models/";
        const string Workbench = Models + "Blacksmith/Workbench.glb";
        const string LogPile = Models + "Sawmill/Log Pile.glb";
        const string TimberLog = Models + "Sawmill/Timber Log.glb";
        const string Saw = Models + "Sawmill/Mill Saw.glb";

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        internal SawmillLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            DemonicWorkshop.Build(Buildings, false);
            AddFixture(Workbench, new Vector3(1.25f, FloorTop + 0.00764f, 0.1f), new Vector3(-0.37357f, -0.00764f, -0.65103f),
                new Vector3(0.37357f, 0.52391f, 0.64935f), 0f);
            AddFixture(Saw, new Vector3(1.25f, FloorTop + 0.53155f, 0.1f), new Vector3(-0.205f, 0f, -0.693f),
                new Vector3(0.205f, 0.479f, 0.693f), 0f);
            AddFixture(LogPile, new Vector3(-1.63f, FloorTop + 0.0138f, 0.94f), new Vector3(-0.6044f, -0.0138f, -1.0821f),
                new Vector3(0.6044f, 0.9259f, 1.0839f), 0f);
            AddFixture(TimberLog, new Vector3(2.05f, FloorTop + 0.0944f, 1.99f), new Vector3(-3.2222f, -0.0944f, -0.0845f),
                new Vector3(0.0011f, 0.077f, 0.096f), MathHelper.PiOver2);

            string Root = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in Buildings)
            {
                if (!File.Exists(Path.Combine(Root, Building.Model)))
                {
                    return false;
                }
            }
            foreach (FurnitureItem Fixture in Furniture)
            {
                if (!File.Exists(Path.Combine(Root, Fixture.Model)))
                {
                    return false;
                }
            }
            return true;
        }

        void AddFixture(string Model, Vector3 Origin, Vector3 Min, Vector3 Max, float Angle)
        {
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = BoxKind.SmallCube;
            Fixture.FitModel(Model, Origin, Min, Max, Angle, new Vector3(0.48f, 0.43f, 0.35f));
            Furniture.Add(Fixture);
        }
    }
}
