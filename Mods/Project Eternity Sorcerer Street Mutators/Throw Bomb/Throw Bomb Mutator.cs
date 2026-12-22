using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ThrowBombMutator : SorcererStreetMutator
    {
        private const int BlastWidth = 2 * ThrownBomb.BlastRadius + 1;
        private readonly SorcererStreetMap Map;
        private readonly List<ThrownBomb> ListBomb;
        private readonly HashSet<int> PlayersWhoThrew;
        private Model BombModel;
        private Texture2D ExplosionSprite;

        public ThrowBombMutator()
            : base("Throw Bomb", $"Throw once per turn. Deals {ThrownBomb.Damage} spell damage to all creatures in a {BlastWidth} by {BlastWidth} area. On empty land it explodes on summoning or after {ThrownBomb.FuseTurns} of your turns.",
                  "Sorcerer Street/Ressources/Menus/Cards/Throw Bomb")
        {
            ListBomb = new List<ThrownBomb>();
            PlayersWhoThrew = new HashSet<int>();
        }

        public ThrowBombMutator(SorcererStreetMap Map)
            : this()
        {
            this.Map = Map;
        }

        public override SorcererStreetMutator CreateForMap(SorcererStreetMap Map)
        {
            return new ThrowBombMutator(Map);
        }

        public override void LoadContent(SorcererStreetMap Map)
        {
            base.LoadContent(Map);
            ExplosionSprite = Map.Content.Load<Texture2D>("Animations/Bitmap Animations/Explosion_strip12");
            BombModel = Map.Content.Load<Model>("Deathmatch/Attacks/Models/Bomb");
        }

        public override void Save(BinaryWriter BW)
        {
            List<ThrownBomb> ListPlacedBomb = new List<ThrownBomb>();
            foreach (ThrownBomb PlacedBomb in ListBomb)
            {
                if (!PlacedBomb.HasExploded)
                {
                    ListPlacedBomb.Add(PlacedBomb);
                }
            }

            BW.Write(ListPlacedBomb.Count);
            foreach (ThrownBomb PlacedBomb in ListPlacedBomb)
            {
                PlacedBomb.Save(BW);
            }

            BW.Write(PlayersWhoThrew.Count);
            foreach (int ThrowerIndex in PlayersWhoThrew)
            {
                BW.Write(ThrowerIndex);
            }
        }

        public override void Load(BinaryReader BR)
        {
            int BombCount = BR.ReadInt32();
            for (int B = 0; B < BombCount; ++B)
            {
                ListBomb.Add(new ThrownBomb(BR, Map));
            }

            int ThrowerCount = BR.ReadInt32();
            for (int P = 0; P < ThrowerCount; ++P)
            {
                PlayersWhoThrew.Add(BR.ReadInt32());
            }
        }

        public override bool CanUseCommand(int ActivePlayerIndex)
        {
            return !PlayersWhoThrew.Contains(ActivePlayerIndex);
        }

        public override ActionPanelSorcererStreet OpenCommand(int ActivePlayerIndex)
        {
            return new ActionPanelThrowBomb(Map, this, ActivePlayerIndex);
        }

        public ThrownBomb ThrowBomb(int ActivePlayerIndex, TerrainSorcererStreet TargetTerritory)
        {
            if (TargetTerritory == null || TargetTerritory.TerrainTypeIndex == 0 || !PlayersWhoThrew.Add(ActivePlayerIndex))
            {
                return null;
            }
            ThrownBomb FlyingBomb = new ThrownBomb(Map, ActivePlayerIndex, TargetTerritory);
            ListBomb.Add(FlyingBomb);
            return FlyingBomb;
        }

        public override void StartPlayerTurn(int ActivePlayerIndex)
        {
            PlayersWhoThrew.Remove(ActivePlayerIndex);
            foreach (ThrownBomb PlacedBomb in ListBomb)
            {
                if (PlacedBomb.ThrowerIndex == ActivePlayerIndex)
                {
                    PlacedBomb.AdvanceFuse();
                }
            }
        }

        public override void UpdateBoard(GameTime gameTime)
        {
            for (int B = ListBomb.Count - 1; B >= 0; --B)
            {
                ThrownBomb ActiveBomb = ListBomb[B];
                ActiveBomb.Update(gameTime);
                if (ActiveBomb.ExplosionFrame >= ThrownBomb.ExplosionFrameCount)
                {
                    ListBomb.RemoveAt(B);
                }
            }
        }

        public override void OnCreatureSummoned(TerrainSorcererStreet Territory)
        {
            foreach (ThrownBomb PlacedBomb in ListBomb)
            {
                if (PlacedBomb.HasLanded && PlacedBomb.TargetTerritory == Territory)
                {
                    PlacedBomb.Explode();
                }
            }
        }

        public override void DrawBoardModels(Matrix View, Matrix Projection)
        {
            foreach (ThrownBomb VisibleBomb in ListBomb)
            {
                if (!VisibleBomb.HasExploded)
                {
                    Vector3 Position = VisibleBomb.Position;
                    BombModel.Draw(Matrix.CreateTranslation(Position.X, Position.Z, Position.Y), View, Projection);
                }
            }
        }

        public override void DrawBoard(CustomSpriteBatch g)
        {
            Camera3D Camera = Map.Camera3DOverride;
            if (Camera == null)
            {
                Camera = Map.Camera3D;
            }
            Viewport BoardViewport = new Viewport(0, 0, Constants.Width, Constants.Height);
            foreach (ThrownBomb ExplodedBomb in ListBomb)
            {
                if (!ExplodedBomb.HasExploded)
                {
                    continue;
                }
                Vector3 Position = ExplodedBomb.Position;
                Vector3 WorldPosition = new Vector3(Position.X, Position.Z, Position.Y);
                Vector3 ScreenPosition = BoardViewport.Project(WorldPosition, Camera.Projection, Camera.View, Matrix.Identity);
                if (ScreenPosition.Z < 0 || ScreenPosition.Z > 1)
                {
                    continue;
                }
                Vector3 Right = Matrix.Invert(Camera.View).Right;
                Vector3 Edge = BoardViewport.Project(WorldPosition + Right * Map.TileSize.X, Camera.Projection, Camera.View, Matrix.Identity);
                int Size = Math.Max(1, Convert.ToInt32(Math.Abs(Edge.X - ScreenPosition.X) * 0.8f));
                int FrameSize = ExplosionSprite.Height;
                int FrameStride = (ExplosionSprite.Width + 1) / ThrownBomb.ExplosionFrameCount;
                Rectangle Frame = new Rectangle(ExplodedBomb.ExplosionFrame * FrameStride, 0, FrameSize, FrameSize);
                Size *= BlastWidth;
                Rectangle Blast = new Rectangle(Convert.ToInt32(ScreenPosition.X) - Size / 2, Convert.ToInt32(ScreenPosition.Y) - Size / 2, Size, Size);
                g.Draw(ExplosionSprite, Blast, Frame, Color.White);
            }
        }
    }
}
