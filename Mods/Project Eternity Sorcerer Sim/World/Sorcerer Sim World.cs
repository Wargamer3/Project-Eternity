using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The world of a game, with the sorcerer who plays it. A new game starts in the middle of its area named Start.
    /// </summary>
    public sealed class SorcererSimWorld : NavMapGameManager
    {
        // Opens the cards of the sorcerer, and closes them.
        public const Keys BookKey = Keys.K;

        private const string StartAreaName = "Start";
        // Where the introduction shows people far from the start. A world without it has nobody to show.
        private const string IntroductionAreaName = "Introduction";
        // Tall pale walls send light back into the shade, so cover takes away less of the sky's light than among houses and trees.
        private const float StoneSkyBlock = 0.3f;
        // The castle and its cliff are seen from all over the city, much farther than a Life Sim town.
        private const int FarTextureSize = 512;
        // The woods are seen from the ground and from the castle, where each tree has to stand on its own.
        private const float FarRoofStart = 40000f;
        private const float FarRoofEnd = 52000f;
        // The sun stands low enough in the morning for the walls and the houses to cast long shadows. At noon the city looks flat.
        private const double ArrivalHour = 10.25d;
        // The cape of a sorcerer streams behind them at a run and hangs again when they stop.
        private const float CapeAirDrag = 2f;
        // Past this distance from the sorcerer, the camera of a scene shows a place whose sounds they do not hear.
        private const float HearingDistance = 640f;
        // How long a beaten creature lies there when no scene follows.
        private const double LyingSeconds = 1.5d;

        private readonly Sorcerer PlayedSorcerer;
        // What the player chose for Life Sim, given back when they leave.
        private readonly bool HadBakedLight;
        private readonly bool HadMsaa;
        private readonly bool HadSoftShade;
        // The favorite creature that walks with them. Null when they are alone. It isn't always in the world.
        private WalkingFavorite Companion;
        // Set by a fight: the weapon then goes back in its place with a gesture. Otherwise it is already there.
        private bool HasDrawnWeapon;
        private double BeatenSeconds;

        public SorcererSimWorld(WorldSlot SelectedWorld, Sorcerer PlayedSorcerer)
            : base(SelectedWorld)
        {
            this.PlayedSorcerer = PlayedSorcerer;
            // The light Life Sim bakes on its own is made for the rooms of a house. On a castle, its edge shows across the walls.
            HadBakedLight = PictureOptions.BakedLight;
            PictureOptions.BakedLight = false;
            // Thousands of roofs and battlements are seen from far away: without smooth edges they flicker as the view moves.
            HadMsaa = PictureOptions.Msaa;
            PictureOptions.Msaa = true;
            // The city is all stone and corners, and its shaded side looks flat without it.
            HadSoftShade = PictureOptions.Shade;
            PictureOptions.Shade = true;
            TownTexture.Size = FarTextureSize;
            ForestCanopy.RoofStart = FarRoofStart;
            ForestCanopy.RoofEnd = FarRoofEnd;
            // The camera follows close behind the sorcerer, so nothing has to leave its way.
            HidesViewBlockers = false;
            Encounters.RealTimeEncounters = true;
        }

        // Puts the sorcerer in the world where they were last saved, or at the start of the world when they never were.
        public void EnterSorcerer()
        {
            Clock.StartAt(ArrivalHour);
            PlayerOverseer SorcererPlayer = ListLocalPlayer[0];
            CharacterSave LastBody = null;
            foreach (CharacterSave SavedBody in CharacterSave.GetCharacters(CharacterSave.GetWorldName(WorldStream.Slot)))
            {
                if (SavedBody.Id == PlayedSorcerer.BodySaveId)
                {
                    LastBody = SavedBody;
                }
            }

            if (LastBody != null)
            {
                SorcererPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelClaimCharacter(SorcererPlayer, this, SorcererPlayer.ActionHolder, LastBody));
            }
            else
            {
                Vector3 StartPosition;
                MapInfo StartChunk = ArenaGround.GetChunkAt(WorldStream.Slot.Logic.GetArea(StartAreaName).GetCenter(), out StartPosition);
                AwakeMap(StartChunk);
                // The cursor keeps its height in the middle, where the ground has it last.
                SorcererPlayer.Cursor.Place(StartChunk, CursorGround.From(StartPosition));
                SorcererPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelClaimCharacter(SorcererPlayer, this, SorcererPlayer.ActionHolder, PlayedSorcerer.BodyTemplate, false));
            }

            SorcererPlayer.Session.View = CameraStyle.Orbit;
            PlayedSorcerer.Body = SorcererPlayer.Session.Controlled;
            PlayedSorcerer.Body.CharacterSaveId = PlayedSorcerer.BodySaveId;
            PlayingSorcerers.Add(PlayedSorcerer);
            LifeSimRenderResources RenderResources = LifeSimRenderResources.Get(GraphicsDevice);
            RenderResources.Shadows.SkyBlock = StoneSkyBlock;
            // The city is seen whole from the castle and in the scenes that fly over it.
            RenderResources.Shadows.CoversCity = true;
            if (LastBody == null)
            {
                FaceNearestBoard();
                // The camera stood behind the body as it was when they took control of it.
                SorcererPlayer.ActionHolder.Remove(SorcererPlayer.ActionHolder.Last());
                SorcererPlayer.ControlCharacter(PlayedSorcerer.Body);
                // The town files the body as soon as it stands there. Without its own save, a game closed during the introduction would find it twice.
                SorcererPlayer.UpdateCharacterSave(true, false);
                OpenIntroductionArea();
            }
        }

        // A new game starts looking toward the first board to play.
        private void FaceNearestBoard()
        {
            IniFile IniPlaces = BoardPlace.ReadPlaces(WorldStream.Slot.Folder);
            Vector3 BodyPosition = ArenaGround.GetWorldPosition(PlayedSorcerer.Body);
            string NearestBoardPath = BoardPlace.GetNearestBoardPath(IniPlaces, BodyPosition);
            if (NearestBoardPath != string.Empty)
            {
                Vector3 TowardBoard = new BoardPlace(IniPlaces, NearestBoardPath).Position - BodyPosition;
                PlayedSorcerer.Body.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(TowardBoard.X, TowardBoard.Y));
            }
        }

        // The world stays open around the cursor, which nothing else needs while the sorcerer walks.
        private void OpenIntroductionArea()
        {
            WorldArea IntroductionArea = WorldStream.Slot.Logic.GetArea(IntroductionAreaName);
            if (IntroductionArea != null)
            {
                Vector3 GroundPosition;
                MapInfo IntroductionChunk = ArenaGround.GetChunkAt(IntroductionArea.GetCenter(), out GroundPosition);
                AwakeMap(IntroductionChunk);
                ListLocalPlayer[0].Cursor.Place(IntroductionChunk, CursorGround.From(GroundPosition));
            }
        }

        // The board nearest to them is the one they are most likely to play first.
        public void PrepareNearestMatch()
        {
            string NearestBoardPath = BoardPlace.GetNearestBoardPath(BoardPlace.ReadPlaces(WorldStream.Slot.Folder), ArenaGround.GetWorldPosition(PlayedSorcerer.Body));
            if (NearestBoardPath != string.Empty)
            {
                PlayedSorcerer.PrepareMatch(NearestBoardPath);
            }
        }

        public override void Update(GameTime gameTime)
        {
            Vector3 BodyPosition = ArenaGround.GetWorldPosition(PlayedSorcerer.Body);
            Ambience.Silent = Vector3.Distance(new Vector3(BodyPosition.X, BodyPosition.Z, BodyPosition.Y), ViewedFrom) > HearingDistance;
            if (PlayedSorcerer.Body.Animation.BodySprings != null)
            {
                PlayedSorcerer.Body.Animation.BodySprings.AirDrag = CapeAirDrag;
            }

            PlayerOverseer SorcererPlayer = ListLocalPlayer[0];
            if (SorcererPlayer.IsPlayingInWorld() && SorcererPlayer.KeyPressed(BookKey))
            {
                PushScreen(new BookScreen(PlayedSorcerer, SorcererPlayer));
            }

            base.Update(gameTime);
            CarryWeapon(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
            BringCompanion(gameTime.ElapsedGameTime.TotalSeconds);
            RemoveBeatenCreature(gameTime.ElapsedGameTime.TotalSeconds);
            if (PlayedSorcerer.HasReadyMatch())
            {
                // The match shows the world from its first frame.
                TownMass.PrepareViewDepth(GraphicsDevice, null);
            }
        }

        // The weapon is in hand for a fight and on the back the rest of the time, where it is out of the way of the cards.
        private void CarryWeapon(float ElapsedSeconds)
        {
            ArmedTraversal Equipment = PlayedSorcerer.Body.Movement.TraversalEquipment;
            if (PlayedSorcerer.Body.Combat.CombatEncounter != null)
            {
                Equipment.Draw(PlayedSorcerer.Body);
                HasDrawnWeapon = true;
                return;
            }

            float WearSeconds = float.MaxValue;
            if (HasDrawnWeapon)
            {
                WearSeconds = ElapsedSeconds;
            }

            Equipment.Wear(PlayedSorcerer.Body, WearSeconds);
            if (Equipment.IsWorn)
            {
                HasDrawnWeapon = false;
            }
        }

        private void BringCompanion(double ElapsedSeconds)
        {
            if (Companion != null && Companion.IsFighting())
            {
                return;
            }

            if (Companion != null && Companion.HasFallen())
            {
                PlayedSorcerer.TireCompanion();
                PlayedSorcerer.Body.Logs.AddLog(Companion.Body.Name + " is worn out and rests in its card until your next match.");
            }

            if (PlayedSorcerer.Body.Movement.BedRest.Active && PlayedSorcerer.HasTiredFavorite())
            {
                PlayedSorcerer.RestFavorites();
                PlayedSorcerer.Save();
            }

            FavoriteCreature CalledFavorite = PlayedSorcerer.Companion;
            if (CalledFavorite != null && CalledFavorite.IsTired)
            {
                CalledFavorite = null;
            }

            if (Companion != null && (Companion.Favorite != CalledFavorite || Companion.IsOutgrown()))
            {
                HideCompanion();
                Companion = null;
            }

            if (CalledFavorite == null)
            {
                return;
            }

            if (Companion == null)
            {
                Companion = new WalkingFavorite(CalledFavorite, this, PlayedSorcerer.Body);
            }

            if (IsCompanionAway())
            {
                HideCompanion();
            }
            else if (!Companion.IsInWorld)
            {
                Companion.EnterWorld();
                PlayedSorcerer.CompanionBody = Companion.Body;
            }
            else
            {
                Companion.Update(ElapsedSeconds);
            }
        }

        private void HideCompanion()
        {
            if (Companion.IsInWorld)
            {
                Companion.LeaveWorld();
                PlayedSorcerer.CompanionBody = null;
            }
        }

        // The scenes and the boards have their own creatures. A scene that is still being read shows the world meanwhile.
        private bool IsCompanionAway()
        {
            return PlayedSorcerer.Body.SceneHold != null || ListLocalPlayer[0].ActionHolder.Last() is ActionPanelPlayMatch;
        }

        // It lies there until the scene that follows its fight takes its place, or for a moment when there is none.
        private void RemoveBeatenCreature(double ElapsedSeconds)
        {
            PlayerCharacter BeatenCreature = PlayedSorcerer.BeatenCreature;
            if (BeatenCreature == null)
            {
                return;
            }

            BeatenSeconds += ElapsedSeconds;
            bool IsSceneOpening = ListLocalPlayer[0].ActionHolder.Last() is ActionPanelPlayScene;
            if (PlayedSorcerer.Body.SceneHold == null && (IsSceneOpening || BeatenSeconds < LyingSeconds))
            {
                return;
            }

            BeatenCreature.SharedMapContex.CurrentMapInfo.Drop(BeatenCreature);
            if (Physics.Drives(BeatenCreature))
            {
                Physics.Release(BeatenCreature);
            }

            PlayedSorcerer.BeatenCreature = null;
            BeatenSeconds = 0d;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
            if (IsOnTop && ListLocalPlayer[0].IsPlayingInWorld())
            {
                // Under the lines Life Sim writes there.
                TextHelper.DrawText(g, BookKey + " shows your cards", new Vector2(40, 96), Color.LightGray);
            }
        }

        public override void Unload()
        {
            PlayedSorcerer.DropReadyMatch();
            PlayingSorcerers.Remove(PlayedSorcerer);
            PictureOptions.BakedLight = HadBakedLight;
            PictureOptions.Msaa = HadMsaa;
            PictureOptions.Shade = HadSoftShade;
            TownTexture.Size = TownTexture.DefaultSize;
            ForestCanopy.RoofStart = ForestCanopy.DefaultRoofStart;
            ForestCanopy.RoofEnd = ForestCanopy.DefaultRoofEnd;
            LifeSimRenderResources RenderResources = LifeSimRenderResources.Get(GraphicsDevice);
            RenderResources.Shadows.SkyBlock = CharacterShadow.DefaultSkyBlock;
            RenderResources.Shadows.CoversCity = false;
            base.Unload();
        }
    }
}
