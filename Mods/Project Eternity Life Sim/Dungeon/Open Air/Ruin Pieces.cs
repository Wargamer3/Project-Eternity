using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The models the walls of an open floor are built with, in their own meters. The walls of a kind go together: any of them may stand next to any other.
    public sealed class RuinPieces
    {
        const string PlainFolder = "Content/Life Sim/Assets/Models/Dungeon Plain/";
        const string BeachFolder = "Content/Life Sim/Assets/Models/Dungeon Beach/";
        const string SkyFolder = "Content/Life Sim/Assets/Models/Dungeon Sky/";
        // How long the walls are before they take the length of their place, and how thick.
        public const float WallMeters = 4f;
        public const float ShortWallMeters = 2f;
        const float WallDepth = 0.7f;
        const float PostMeters = 1.7f;
        // The way through an arch, and how high its walls go up on each side of it.
        const float ArchHalfWay = 0.95f;
        const float ArchHeight = 6.9f;
        const float ArchJambHeight = 3.1f;

        // Tall and whole: nobody gets over them.
        public static readonly RuinPieces Keep = CreateKeep();
        // What is left of others.
        public static readonly RuinPieces Broken = CreateBroken();
        // The logs some creatures put up around their camp.
        public static readonly RuinPieces Palisade = CreatePalisade();
        // What pirates make of the planks of ships: as good as a keep.
        public static readonly RuinPieces Stockade = CreateStockade();
        // The pale walls of a city in the sky, and what is left of its terraces.
        public static readonly RuinPieces Cloister = CreateCloister();
        public static readonly RuinPieces Colonnade = CreateColonnade();

        public readonly List<DungeonPiece> ListWall;
        public readonly List<DungeonPiece> ListShortWall;
        // For the end of a wall. Whoever sees their front sees them fall away to the left.
        public readonly List<DungeonPiece> ListSlope;
        // For the end of a wall as well: one side of an arch whose rest is gone, on the left.
        public readonly List<DungeonPiece> ListBrokenArch;
        // For the corners.
        public readonly List<DungeonPiece> ListPost;
        // Over a way in.
        public readonly List<DungeonPiece> ListArch;
        // How wide an arch is next to its way, and how far apart the walls beside it end.
        public readonly float ArchShare;
        public readonly float WallShare;
        // Whether torches hang on the walls.
        public readonly bool HasTorches;
        readonly List<DungeonPiece> ListPiece;
        readonly string ModelFolder;

        RuinPieces(string ModelFolder, float ArchShare, float WallShare, bool HasTorches)
        {
            this.ModelFolder = ModelFolder;
            this.ArchShare = ArchShare;
            this.WallShare = WallShare;
            this.HasTorches = HasTorches;
            ListWall = new List<DungeonPiece>();
            ListShortWall = new List<DungeonPiece>();
            ListSlope = new List<DungeonPiece>();
            ListBrokenArch = new List<DungeonPiece>();
            ListPost = new List<DungeonPiece>();
            ListArch = new List<DungeonPiece>();
            ListPiece = new List<DungeonPiece>();
        }

        public static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            foreach (DungeonPiece Piece in Keep.ListPiece)
            {
                Piece.Register(DicFittedModels);
            }

            foreach (DungeonPiece Piece in Broken.ListPiece)
            {
                Piece.Register(DicFittedModels);
            }

            foreach (DungeonPiece Piece in Palisade.ListPiece)
            {
                Piece.Register(DicFittedModels);
            }

            foreach (DungeonPiece Piece in Stockade.ListPiece)
            {
                Piece.Register(DicFittedModels);
            }

            foreach (DungeonPiece Piece in Cloister.ListPiece)
            {
                Piece.Register(DicFittedModels);
            }

            foreach (DungeonPiece Piece in Colonnade.ListPiece)
            {
                Piece.Register(DicFittedModels);
            }
        }

        static RuinPieces CreateKeep()
        {
            // Wide enough for people to go through both cells of the way.
            RuinPieces NewKeep = new RuinPieces(PlainFolder, 2f, 2f, true);
            NewKeep.ListWall.Add(NewKeep.AddPiece("Ruin Tall Wall 1", WallMeters, 5.8f, WallDepth));
            NewKeep.ListWall.Add(NewKeep.AddPiece("Ruin Tall Wall 2", WallMeters, 6.6f, WallDepth));
            NewKeep.ListWall.Add(NewKeep.AddPiece("Ruin Tall Wall 3", WallMeters, 7.2f, WallDepth));
            NewKeep.ListWall.Add(NewKeep.AddPiece("Ruin Tall Wall 4", WallMeters, 6.8f, WallDepth));
            NewKeep.ListShortWall.Add(NewKeep.AddPiece("Ruin Short Tall Wall", ShortWallMeters, 6.1f, WallDepth));
            NewKeep.ListPost.Add(NewKeep.AddPiece("Ruin Tall Post 1", PostMeters, 5.5f, PostMeters));
            NewKeep.ListPost.Add(NewKeep.AddPiece("Ruin Tall Post 2", PostMeters, 5.5f, PostMeters));
            NewKeep.ListArch.Add(NewKeep.AddPiece("Ruin Arch", WallMeters, ArchHeight, WallDepth));
            NewKeep.ListArch[0].AddBarrier(new Vector3(WallMeters * -0.5f, 0f, WallDepth * -0.5f), new Vector3(-ArchHalfWay, ArchHeight, WallDepth * 0.5f));
            NewKeep.ListArch[0].AddBarrier(new Vector3(ArchHalfWay, 0f, WallDepth * -0.5f), new Vector3(WallMeters * 0.5f, ArchHeight, WallDepth * 0.5f));
            NewKeep.ListArch[0].AddBarrier(new Vector3(-ArchHalfWay, ArchJambHeight, WallDepth * -0.5f), new Vector3(ArchHalfWay, ArchHeight, WallDepth * 0.5f));
            return NewKeep;
        }

        static RuinPieces CreateBroken()
        {
            RuinPieces NewBroken = new RuinPieces(PlainFolder, 1f, 1f, false);
            NewBroken.ListWall.Add(NewBroken.AddPiece("Ruin Low Wall 1", WallMeters, 2.8f, WallDepth));
            NewBroken.ListWall.Add(NewBroken.AddPiece("Ruin Low Wall 2", WallMeters, 2.3f, WallDepth));
            NewBroken.ListWall.Add(NewBroken.AddPiece("Ruin Low Wall 3", WallMeters, 2.8f, WallDepth));
            NewBroken.ListWall.Add(NewBroken.AddPiece("Ruin Low Wall 4", WallMeters, 1.4f, WallDepth));
            NewBroken.ListWall.Add(NewBroken.AddPiece("Ruin Low Wall 5", WallMeters, 2.1f, WallDepth));
            NewBroken.ListWall.Add(NewBroken.AddPiece("Ruin Window Wall", WallMeters, 6.9f, WallDepth));
            NewBroken.ListShortWall.Add(NewBroken.AddPiece("Ruin Short Wall", ShortWallMeters, 2.1f, WallDepth));
            NewBroken.ListSlope.Add(NewBroken.AddPiece("Ruin Slope 1", WallMeters, 4f, WallDepth));
            NewBroken.ListSlope.Add(NewBroken.AddPiece("Ruin Slope 2", WallMeters, 6f, WallDepth));
            for (int B = 1; B <= 2; B++)
            {
                DungeonPiece BrokenArch = NewBroken.AddPiece("Ruin Broken Arch " + B, WallMeters, ArchHeight, WallDepth);
                BrokenArch.AddBarrier(new Vector3(ArchHalfWay, 0f, WallDepth * -0.5f), new Vector3(WallMeters * 0.5f, ArchHeight, WallDepth * 0.5f));
                NewBroken.ListBrokenArch.Add(BrokenArch);
            }

            NewBroken.ListPost.Add(NewBroken.AddPiece("Ruin Low Post 1", PostMeters, 2.1f, PostMeters));
            NewBroken.ListPost.Add(NewBroken.AddPiece("Ruin Low Post 2", PostMeters, 2.1f, PostMeters));
            return NewBroken;
        }

        static RuinPieces CreatePalisade()
        {
            const float LogDepth = 0.4f;
            const float LogHeight = 4f;
            const float PalisadeMeters = 3.42f;
            const float GatewayMeters = 4.4f;
            const float GatewayHeight = 4.5f;
            const float GatewayHalfWay = 1.5f;
            const float BeamHeight = 3.3f;
            RuinPieces NewPalisade = new RuinPieces(PlainFolder, 1.5f, 1.2f, false);
            NewPalisade.ListWall.Add(NewPalisade.AddPiece("Camp Palisade", PalisadeMeters, LogHeight, LogDepth));
            NewPalisade.ListShortWall.Add(NewPalisade.AddPiece("Camp Short Palisade", PalisadeMeters * 0.5f, LogHeight, LogDepth));
            DungeonPiece Gateway = NewPalisade.AddPiece("Camp Gateway", GatewayMeters, GatewayHeight, LogDepth);
            Gateway.AddBarrier(new Vector3(GatewayMeters * -0.5f, 0f, LogDepth * -0.5f), new Vector3(-GatewayHalfWay, GatewayHeight, LogDepth * 0.5f));
            Gateway.AddBarrier(new Vector3(GatewayHalfWay, 0f, LogDepth * -0.5f), new Vector3(GatewayMeters * 0.5f, GatewayHeight, LogDepth * 0.5f));
            Gateway.AddBarrier(new Vector3(-GatewayHalfWay, BeamHeight, LogDepth * -0.5f), new Vector3(GatewayHalfWay, GatewayHeight, LogDepth * 0.5f));
            NewPalisade.ListArch.Add(Gateway);
            return NewPalisade;
        }

        static RuinPieces CreateStockade()
        {
            const float PlankDepth = 0.42f;
            const float PlankHeight = 4.3f;
            const float PostWidth = 0.95f;
            const float PostHeight = 5f;
            // As wide as two cells of way and the wall on each side of them.
            const float GateMeters = 6f;
            const float GateHeight = 6.6f;
            const float GateHalfWay = 1.5f;
            const float GateJambHeight = 3.15f;
            const float GateDepth = 1f;
            RuinPieces NewStockade = new RuinPieces(BeachFolder, 2f, 2f, true);
            NewStockade.ListWall.Add(NewStockade.AddPiece("Stockade Wall 1", WallMeters, PlankHeight, PlankDepth));
            NewStockade.ListWall.Add(NewStockade.AddPiece("Stockade Wall 2", WallMeters, PlankHeight, PlankDepth));
            NewStockade.ListShortWall.Add(NewStockade.AddPiece("Stockade Short Wall", ShortWallMeters, PlankHeight, PlankDepth));
            NewStockade.ListPost.Add(NewStockade.AddPiece("Stockade Post", PostWidth, PostHeight, PostWidth));
            DungeonPiece Gatehouse = NewStockade.AddPiece("Stockade Gatehouse", GateMeters, GateHeight, GateDepth);
            Gatehouse.AddBarrier(new Vector3(GateMeters * -0.5f, 0f, GateDepth * -0.5f), new Vector3(-GateHalfWay, GateHeight, GateDepth * 0.5f));
            Gatehouse.AddBarrier(new Vector3(GateHalfWay, 0f, GateDepth * -0.5f), new Vector3(GateMeters * 0.5f, GateHeight, GateDepth * 0.5f));
            Gatehouse.AddBarrier(new Vector3(-GateHalfWay, GateJambHeight, GateDepth * -0.5f), new Vector3(GateHalfWay, GateHeight, GateDepth * 0.5f));
            NewStockade.ListArch.Add(Gatehouse);
            return NewStockade;
        }

        static RuinPieces CreateCloister()
        {
            const float StoneHeight = 6.4f;
            const float StoneDepth = 0.6f;
            const float PortalHalfWay = 1.02f;
            const float PortalHeight = 4.4f;
            RuinPieces NewCloister = new RuinPieces(SkyFolder, 2f, 2f, true);
            NewCloister.ListWall.Add(NewCloister.AddPiece("Cloister Wall 1", WallMeters, StoneHeight, StoneDepth));
            NewCloister.ListWall.Add(NewCloister.AddPiece("Cloister Wall 2", WallMeters, StoneHeight, StoneDepth));
            NewCloister.ListWall.Add(NewCloister.AddPiece("Cloister Wall 3", WallMeters, StoneHeight, StoneDepth));
            NewCloister.ListShortWall.Add(NewCloister.AddPiece("Cloister Short Wall", ShortWallMeters, StoneHeight, StoneDepth));
            NewCloister.ListPost.Add(NewCloister.AddPiece("Cloister Post", PostMeters, StoneHeight, PostMeters));
            DungeonPiece Portal = NewCloister.AddPiece("Cloister Arch", WallMeters, StoneHeight, StoneDepth);
            Portal.AddBarrier(new Vector3(WallMeters * -0.5f, 0f, StoneDepth * -0.5f), new Vector3(-PortalHalfWay, StoneHeight, StoneDepth * 0.5f));
            Portal.AddBarrier(new Vector3(PortalHalfWay, 0f, StoneDepth * -0.5f), new Vector3(WallMeters * 0.5f, StoneHeight, StoneDepth * 0.5f));
            Portal.AddBarrier(new Vector3(-PortalHalfWay, PortalHeight, StoneDepth * -0.5f), new Vector3(PortalHalfWay, StoneHeight, StoneDepth * 0.5f));
            NewCloister.ListArch.Add(Portal);
            return NewCloister;
        }

        static RuinPieces CreateColonnade()
        {
            const float RailHeight = 1.05f;
            const float RailDepth = 0.42f;
            const float RemainsHeight = 6f;
            const float JambWay = 0.95f;
            RuinPieces NewColonnade = new RuinPieces(SkyFolder, 1f, 1f, false);
            NewColonnade.ListWall.Add(NewColonnade.AddPiece("Colonnade Rail 1", WallMeters, RailHeight, RailDepth));
            NewColonnade.ListWall.Add(NewColonnade.AddPiece("Colonnade Rail 2", WallMeters, RailHeight, RailDepth));
            NewColonnade.ListWall.Add(NewColonnade.AddPiece("Colonnade Rail 3", WallMeters, RailHeight, RailDepth));
            NewColonnade.ListWall.Add(NewColonnade.AddPiece("Colonnade Remains 1", WallMeters, RemainsHeight, WallDepth));
            NewColonnade.ListWall.Add(NewColonnade.AddPiece("Colonnade Remains 2", WallMeters, RemainsHeight, WallDepth));
            NewColonnade.ListShortWall.Add(NewColonnade.AddPiece("Colonnade Short Rail", ShortWallMeters, RailHeight, RailDepth));
            NewColonnade.ListSlope.Add(NewColonnade.AddPiece("Colonnade Slope 1", WallMeters, RemainsHeight, WallDepth));
            NewColonnade.ListSlope.Add(NewColonnade.AddPiece("Colonnade Slope 2", WallMeters, RemainsHeight, WallDepth));
            for (int B = 1; B <= 2; B++)
            {
                DungeonPiece BrokenArch = NewColonnade.AddPiece("Colonnade Broken Arch " + B, WallMeters, RemainsHeight, WallDepth);
                BrokenArch.AddBarrier(new Vector3(JambWay, 0f, WallDepth * -0.5f), new Vector3(WallMeters * 0.5f, RemainsHeight, WallDepth * 0.5f));
                NewColonnade.ListBrokenArch.Add(BrokenArch);
            }

            NewColonnade.ListPost.Add(NewColonnade.AddPiece("Colonnade Post 1", PostMeters, 4.5f, PostMeters));
            NewColonnade.ListPost.Add(NewColonnade.AddPiece("Colonnade Post 2", PostMeters, 3.1f, PostMeters));
            return NewColonnade;
        }

        DungeonPiece AddPiece(string Name, float Width, float Height, float Length)
        {
            DungeonPiece NewPiece = new DungeonPiece(ModelFolder + Name + ".glb", Width, Height, Length);
            ListPiece.Add(NewPiece);
            return NewPiece;
        }
    }
}
