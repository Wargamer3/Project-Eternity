using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum VillageTheme { Abandoned, Demonic, Tavern }

    internal sealed class VillageProp
    {
        internal readonly string Model;
        internal readonly BoundingBox Bounds;
        // The part that people and their paths go around.
        internal readonly BoundingBox SolidBounds;
        internal readonly float Angle;

        internal VillageProp(string Model, Vector3 Minimum, Vector3 Maximum, float Angle = 0f)
        {
            this.Model = Model;
            Bounds = new BoundingBox(Minimum, Maximum);
            SolidBounds = Bounds;
            this.Angle = Angle;
        }

        internal VillageProp(string Model, BoundingBox Bounds, BoundingBox SolidBounds)
        {
            this.Model = Model;
            this.Bounds = Bounds;
            this.SolidBounds = SolidBounds;
        }

        // Every piece with the model stops people from then on, in the worlds already saved too.
        internal void AddSolidModel()
        {
            if (WallCatalog.FittedModel(Model) != null)
            {
                return;
            }

            SurfaceItem Surface = new SurfaceItem();
            Surface.ModelSize = Bounds.Max - Bounds.Min;
            Surface.ModelStart = Bounds.Min;
            Surface.CollisionBounds = new BoundingBox[] { SolidBounds };
            WallCatalog.AddFittedModel(Model, Surface);
        }
    }

    internal static class VillageProps
    {
        sealed class VillagePalette
        {
            internal readonly VillageProp Well;
            internal readonly VillageProp Barrel;
            internal readonly VillageProp Bench;
            internal readonly VillageProp Lamp;
            internal readonly VillageProp Stall;
            internal readonly VillageProp[] ArrayContainers;
            internal readonly VillageProp[] ArrayCarts;
            internal readonly VillageProp[] ArrayYardProps;

            internal VillagePalette(VillageProp Well, VillageProp Barrel, VillageProp Bench, VillageProp Lamp, VillageProp Stall,
                VillageProp[] ArrayContainers, VillageProp[] ArrayCarts, VillageProp[] ArrayYardProps)
            {
                this.Well = Well;
                this.Barrel = Barrel;
                this.Bench = Bench;
                this.Lamp = Lamp;
                this.Stall = Stall;
                this.ArrayContainers = ArrayContainers;
                this.ArrayCarts = ArrayCarts;
                this.ArrayYardProps = ArrayYardProps;
            }
        }

        const string ImportedModels = "Content/Life Sim/Assets/Models/Imported/";
        const string AbandonedProps = ImportedModels + "Abandoned Village/Props/";
        const string DemonicProps = ImportedModels + "Demonic Village/Props/";
        const string TavernProps = "Content/Life Sim/Assets/Models/Build Mode/Medieval Tavern/";

        static readonly VillagePalette Abandoned;
        static readonly VillagePalette Demonic;
        static readonly VillagePalette Tavern;

        static VillageProps()
        {
            Abandoned = new VillagePalette(
                new VillageProp(AbandonedProps + "Well 01.glb", new Vector3(-1.1680947f, -0.0569000f, -1.1313980f), new Vector3(1.1012344f, 0.9851850f, 1.1646899f)),
                new VillageProp(AbandonedProps + "Barrel 01.glb", new Vector3(-0.4222911f, -0.0010004f, -0.4016458f), new Vector3(0.4016458f, 1.0801999f, 0.4016459f)),
                null,
                // People walk under the arm of the pole.
                new VillageProp(AbandonedProps + "Light Pole.glb", new BoundingBox(new Vector3(-0.1859701f, 0f, -0.5478473f), new Vector3(0.1859701f, 5.0127011f, 1.2086025f)),
                    new BoundingBox(new Vector3(-0.1859701f, 0f, -0.1859701f), new Vector3(0.1859701f, 5.0127011f, 0.1859701f))),
                null,
                new VillageProp[]
                {
                    new VillageProp(AbandonedProps + "Crate 01.glb", new Vector3(-0.5055556f, 0f, -0.3677849f), new Vector3(0.5055556f, 0.7475168f, 0.3397936f)),
                    new VillageProp(AbandonedProps + "Crate 02.glb", new Vector3(-0.4021344f, 0f, -0.2697934f), new Vector3(0.4020662f, 0.3845136f, 0.2681579f)),
                },
                new VillageProp[]
                {
                    new VillageProp(AbandonedProps + "Wooden Cart 01.glb", new Vector3(-1.0114721f, 0.0003201f, -2.7300848f), new Vector3(1.0114721f, 1.8344306f, 1.6852049f)),
                    new VillageProp(AbandonedProps + "Cart 02.glb", new Vector3(-0.7161039f, -0.0031973f, -1.6821297f), new Vector3(0.7122310f, 0.9345567f, 0.6821296f)),
                },
                new VillageProp[]
                {
                    new VillageProp(AbandonedProps + "Tub.glb", new Vector3(-0.0328487f, -0.0051178f, -0.6929816f), new Vector3(0.4855345f, 0.5762239f, 0.6917466f)),
                    new VillageProp(AbandonedProps + "Sac.glb", new Vector3(-0.2651046f, 0.0037844f, -0.3683656f), new Vector3(0.2119887f, 1.0116918f, 0.3547295f)),
                    new VillageProp(AbandonedProps + "Bucket.glb", new Vector3(-0.1748817f, -0.0100000f, -0.1875995f), new Vector3(0.1748816f, 0.3521337f, 0.1875996f)),
                });

            Demonic = new VillagePalette(
                new VillageProp(ImportedModels + "Demonic Village/Well/Well.glb", new Vector3(-1.5513392f, -0.0116459f, -1.0361868f), new Vector3(1.5513389f, 2.9094443f, 1.0361874f)),
                new VillageProp(DemonicProps + "Barrel.glb", new Vector3(-0.3068528f, -0.0008173f, -0.3091165f), new Vector3(0.3086851f, 0.7452601f, 0.3078679f)),
                new VillageProp(DemonicProps + "Bench.glb", new Vector3(-1.0302296f, -0.0000847f, -0.1585048f), new Vector3(0.9658052f, 0.4463925f, 0.1499683f)),
                new VillageProp(DemonicProps + "Lantern.glb", new Vector3(-0.1023946f, -0.0106504f, -0.1092735f), new Vector3(0.1020776f, 0.4939636f, 0.1088249f)),
                new VillageProp(DemonicProps + "Table.glb", new Vector3(-1.4078204f, -0.0015459f, -0.4348871f), new Vector3(1.3744629f, 0.8811491f, 0.4282940f)),
                new VillageProp[]
                {
                    new VillageProp(DemonicProps + "Box 01.glb", new Vector3(-0.6665096f, -0.0085258f, -0.4058000f), new Vector3(0.6607300f, 0.8258631f, 0.4081930f)),
                    new VillageProp(DemonicProps + "Box 02.glb", new Vector3(-0.4586103f, -0.0058627f, -0.4106964f), new Vector3(0.4592317f, 0.8274888f, 0.4096874f)),
                    new VillageProp(DemonicProps + "Sack.glb", new Vector3(-0.2434816f, 0.0199310f, -0.4009993f), new Vector3(0.2480908f, 0.8191081f, 0.2489672f)),
                    new VillageProp(DemonicProps + "Basket 02.glb", new Vector3(-0.2993170f, 0.0000283f, -0.2991804f), new Vector3(0.2991808f, 0.7498409f, 0.2993175f)),
                },
                new VillageProp[]
                {
                    new VillageProp(DemonicProps + "Wagon.glb", new Vector3(-3.9318258f, -0.0026724f, -1.0351256f), new Vector3(1.8945997f, 1.7008934f, 1.0369396f), MathHelper.PiOver2),
                    new VillageProp(DemonicProps + "Wagon Broken.glb", new Vector3(-1.5309857f, -0.0128921f, -0.9410992f), new Vector3(1.8845398f, 1.5496978f, 1.2570953f), MathHelper.PiOver2),
                },
                new VillageProp[]
                {
                    new VillageProp(DemonicProps + "Pot 01.glb", new Vector3(-0.2791881f, -0.0009659f, -0.3278078f), new Vector3(0.2791682f, 0.6350432f, 0.2305484f)),
                    new VillageProp(DemonicProps + "Bucket.glb", new Vector3(-0.1637301f, -0.0074347f, -0.1643694f), new Vector3(0.2094958f, 0.3599709f, 0.1637302f)),
                    new VillageProp(DemonicProps + "Basket 04.glb", new Vector3(-0.3326743f, -0.0018022f, -0.4128206f), new Vector3(0.3119847f, 0.6018963f, 0.2915867f)),
                });

            Tavern = new VillagePalette(
                null,
                new VillageProp(TavernProps + "Tavern Barrel.glb", new Vector3(-0.3077689f, 0f, -0.3084922f), new Vector3(0.3077689f, 0.7460772f, 0.3084922f)),
                new VillageProp(TavernProps + "Tavern Bench.glb", new Vector3(-0.9980174f, 0f, -0.1542366f), new Vector3(0.9980174f, 0.4464772f, 0.1542366f)),
                new VillageProp(TavernProps + "Tavern Lantern.glb", new Vector3(-0.0859055f, 0f, -0.0859311f), new Vector3(0.0859055f, 0.4413687f, 0.0859311f)),
                new VillageProp(TavernProps + "Tavern Table.glb", new Vector3(-1.3911417f, 0f, -0.4315904f), new Vector3(1.3911417f, 0.8826950f, 0.4315904f)),
                new VillageProp[]
                {
                    new VillageProp(TavernProps + "Tavern Large Crate.glb", new Vector3(-0.6636199f, 0f, -0.4069964f), new Vector3(0.6636199f, 0.8343888f, 0.4069964f)),
                    new VillageProp(TavernProps + "Tavern Small Crate.glb", new Vector3(-0.4589210f, 0f, -0.4101918f), new Vector3(0.4589210f, 0.8333514f, 0.4101918f)),
                },
                Array.Empty<VillageProp>(),
                new VillageProp[]
                {
                    new VillageProp(TavernProps + "Tavern Sack.glb", new Vector3(-0.2457862f, 0f, -0.3249832f), new Vector3(0.2457862f, 0.7991769f, 0.3249832f)),
                    new VillageProp(TavernProps + "Tavern Jug.glb", new Vector3(-0.1141592f, 0f, -0.1466861f), new Vector3(0.1141592f, 0.3334184f, 0.1466861f)),
                });
        }

        // Before a world is read, as PieceModel.AddFolder.
        internal static void AddSolidModels()
        {
            foreach (VillagePalette ActivePalette in new VillagePalette[] { Abandoned, Demonic, Tavern })
            {
                List<VillageProp> ListProp = new List<VillageProp>();
                ListProp.Add(ActivePalette.Well);
                ListProp.Add(ActivePalette.Barrel);
                ListProp.Add(ActivePalette.Bench);
                ListProp.Add(ActivePalette.Lamp);
                ListProp.Add(ActivePalette.Stall);
                ListProp.AddRange(ActivePalette.ArrayContainers);
                ListProp.AddRange(ActivePalette.ArrayCarts);
                foreach (VillageProp SquareProp in ListProp)
                {
                    // Not every village has a well, a bench or a stall.
                    if (SquareProp != null)
                    {
                        SquareProp.AddSolidModel();
                    }
                }
            }
        }

        internal static VillageProp Container(VillageTheme Theme, int Salt)
        {
            return Pick(Palette(Theme).ArrayContainers, Salt);
        }

        internal static VillageProp Cart(VillageTheme Theme, int Salt)
        {
            return Pick(Palette(Theme).ArrayCarts, Salt);
        }

        internal static VillageProp Yard(VillageTheme Theme, int Salt)
        {
            return Pick(Palette(Theme).ArrayYardProps, Salt);
        }

        internal static VillageProp Well(VillageTheme Theme)
        {
            return Palette(Theme).Well;
        }

        internal static VillageProp Barrel(VillageTheme Theme)
        {
            return Palette(Theme).Barrel;
        }

        internal static VillageProp Bench(VillageTheme Theme)
        {
            return Palette(Theme).Bench;
        }

        internal static VillageProp Lamp(VillageTheme Theme)
        {
            return Palette(Theme).Lamp;
        }

        internal static VillageProp Stall(VillageTheme Theme)
        {
            return Palette(Theme).Stall;
        }

        static VillagePalette Palette(VillageTheme Theme)
        {
            switch (Theme)
            {
                case VillageTheme.Demonic:
                    return Demonic;

                case VillageTheme.Tavern:
                    return Tavern;

                default:
                    return Abandoned;
            }
        }

        static VillageProp Pick(VillageProp[] ArrayChoices, int Salt)
        {
            if (ArrayChoices.Length == 0)
            {
                return null;
            }

            return ArrayChoices[(Salt & int.MaxValue) % ArrayChoices.Length];
        }
    }
}
