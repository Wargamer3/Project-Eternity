using System;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelTransportAnimation : ActionPanelSorcererStreet, IDisposable
    {
        private const string AnimationFolder = "Animations/Sorcerer Street";

        public readonly Player ActivePlayer;
        public readonly bool CrossingBridge;
        public Vector3 DisplayPosition { get; private set; }
        public Vector3 DisplayScale
        {
            get
            {
                Vector2 Scale = Animation.AnimationOrigin.ScaleFactor;
                return new Vector3(Scale.X, Scale.Y, Scale.X);
            }
        }

        private readonly int ActivePlayerIndex;
        private readonly Vector3 SourcePosition;
        private readonly Vector3 DestinationPosition;
        private readonly float ExitHeading;
        private readonly string DepartureAnimation;
        private readonly string ArrivalAnimation;
        private bool Arriving;
        private double Seconds;
        private WorldAnimation Animation;

        public ActionPanelTransportAnimation(SorcererStreetMap Map, int ActivePlayerIndex, Vector3 DestinationPosition, float ExitHeading, string DepartureAnimation, string ArrivalAnimation)
            : base("Terrain Transport", Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SourcePosition = ActivePlayer.GamePiece.Position;
            DisplayPosition = SourcePosition;
            this.DestinationPosition = DestinationPosition;
            this.ExitHeading = ExitHeading;
            this.DepartureAnimation = DepartureAnimation;
            this.ArrivalAnimation = ArrivalAnimation;
            CrossingBridge = ArrivalAnimation == null;
        }

        public override void OnSelect()
        {
            if (CrossingBridge)
            {
                ActivePlayer.GamePiece.Direction = ExitHeading;
            }

            LoadAnimation(DepartureAnimation);
            Map.ActiveTransportAnimation = this;
        }

        private void LoadAnimation(string AnimationName)
        {
            string AnimationPath = Path.Combine(Map.Content.RootDirectory, AnimationFolder, AnimationName + ".pea");
            Animation = new WorldAnimation(ContentPaths.GetReadPath(AnimationPath), Map.Content);
            Seconds = 0;
            Animation.AdvanceTo(0);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            Seconds += gameTime.ElapsedGameTime.TotalSeconds;
            Animation.AdvanceTo(Seconds);

            if (CrossingBridge)
            {
                float TilesTraveled = Convert.ToSingle(Seconds * 120 / 39.370079);
                float HeightTraveled = Convert.ToSingle(Seconds * 40 * Map.LayerHeight / 7.874016);
                DisplayPosition = new Vector3(MoveAxis(SourcePosition.X, DestinationPosition.X, TilesTraveled * Map.TileSize.X),
                    MoveAxis(SourcePosition.Y, DestinationPosition.Y, TilesTraveled * Map.TileSize.Y), MoveAxis(SourcePosition.Z, DestinationPosition.Z, HeightTraveled));
                if (DisplayPosition != DestinationPosition)
                {
                    return;
                }
            }

            if (Seconds < Animation.Duration || Animation.IsOneShotSoundPlaying())
            {
                return;
            }

            if (!Arriving)
            {
                ActivePlayer.GamePiece.Direction = ExitHeading;
                ActivePlayer.GamePiece.SetPosition(DestinationPosition);
                DisplayPosition = DestinationPosition;
                if (!CrossingBridge && !(Map.GetTerrain(DestinationPosition) is BridgeTerrain))
                {
                    Arriving = true;
                    Animation.Unload();
                    LoadAnimation(ArrivalAnimation);
                    return;
                }
            }

            RemoveFromPanelList(this);
            Dispose();
            if (!Map.ListActionMenuChoice.HasMainPanel)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        private static float MoveAxis(float Start, float Destination, float Distance)
        {
            float Difference = Destination - Start;
            if (Math.Abs(Difference) <= Distance)
            {
                return Destination;
            }

            return Start + Math.Sign(Difference) * Distance;
        }

        public void Dispose()
        {
            Animation.Unload();
            Map.ActiveTransportAnimation = null;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTransportAnimation(Map, ActivePlayerIndex, DestinationPosition, ExitHeading, DepartureAnimation, ArrivalAnimation);
        }
    }
}
