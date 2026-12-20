using ProjectEternity.Core.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellAnimationContent
    {
        public const double DeathDuration = 29.0 / 60;

        private readonly SorcererStreetMap Map;

        public readonly Player SpellUser;
        private readonly CreatureCard EffectCreature;
        private readonly Vector3 EffectPosition;
        public readonly SpellAnimationSettings ActiveSpellAnimationSettings;
        private readonly Player ReactionPlayer;
        private readonly Player TargetedPlayer;
        private PlayerSpellReaction PlayerReaction;
        public readonly CreatureCard TargetCreature;
        public readonly List<SpellCreatureResult> ListCreatureResult;
        public readonly MapSpellCast SpellCast;
        public SpellCamera SpellCamera;
        public readonly SpellGroupControllerRumble GroupControllerRumble;
        private ProjectEternity.Core.Rendering.EffectPlayer Visual;
        private WorldAnimation WorldVisual;
        private AlphaTestEffect VisualEffect;
        private FMODSound Announcement;
        private FMODSound Sound;
        private FMODSound DeathSound;
        public SpellVisualPlayback ActiveSpellVisualPlayback;
        public bool SpellApplied;
        public int ResultHP;
        private bool CreatureReactionStarted;
        private double CreatureReactionDuration;
        public double CreatureReactionSeconds { get; private set; }
        public bool IsCreatureReactionPlaying => CreatureReactionStarted && CreatureReactionSeconds < CreatureReactionDuration;
        private readonly Camera3D PreviousCamera;
        private bool Disposed;

        public SpellAnimationContent(SorcererStreetMap Map, TerrainSorcererStreet Target, SpellAnimationSettings ActiveSpellAnimationSettings, MapSpellCast SpellCast)
            : this(Map, Target, null, ActiveSpellAnimationSettings, SpellCast, false)
        {
        }

        public SpellAnimationContent(SorcererStreetMap Map, Player TargetPlayer, SpellAnimationSettings ActiveSpellAnimationSettings, MapSpellCast SpellCast)
            : this(Map, null, TargetPlayer, ActiveSpellAnimationSettings, SpellCast, true)
        {
            TargetedPlayer = TargetPlayer;
            if (ActiveSpellAnimationSettings.TargetMotion == SpellAnimationSettings.TargetMotions.PlayerSpellReaction)
            {
                ReactionPlayer = TargetPlayer;
            }
        }

        public SpellAnimationContent(SorcererStreetMap Map, SpellAnimationSettings ActiveSpellAnimationSettings, MapSpellCast SpellCast, Vector3 GroupPosition, List<Player> ListAffectedPlayer)
            : this(Map, null, SpellCast.SpellUser, ActiveSpellAnimationSettings, SpellCast, true)
        {
            EffectPosition = new Vector3(GroupPosition.X, GroupPosition.Z, GroupPosition.Y);
            List<int> ListRumbleController = new List<int>();
            foreach (Player AffectedPlayer in ListAffectedPlayer)
            {
                int ControllerIndex = AffectedPlayer.GetLocalControllerIndex();
                if (ControllerIndex >= 0 && !ListRumbleController.Contains(ControllerIndex)
                    && (ActiveSpellAnimationSettings.TargetMotion != SpellAnimationSettings.TargetMotions.SymbolHolders || OwnsSymbols(AffectedPlayer)))
                {
                    ListRumbleController.Add(ControllerIndex);
                }
            }

            GroupControllerRumble = new SpellGroupControllerRumble(ListRumbleController);
        }

        public SpellAnimationContent(SorcererStreetMap Map, SpellAnimationSettings ActiveSpellAnimationSettings, MapSpellCast SpellCast, List<TerrainSorcererStreet> ListTargetTerritory)
            : this(Map, ActiveSpellAnimationSettings, SpellCast, ListTargetTerritory[0].WorldPosition, GetAffectedOwners(ListTargetTerritory))
        {
            if (ActiveSpellAnimationSettings.TargetMotion == SpellAnimationSettings.TargetMotions.HitFirstCreature)
            {
                TargetCreature = ListTargetTerritory[0].DefendingCreature;
            }

            foreach (TerrainSorcererStreet TargetTerritory in ListTargetTerritory)
            {
                ListCreatureResult.Add(new SpellCreatureResult(TargetTerritory));
            }
        }

        private SpellAnimationContent(SorcererStreetMap Map, TerrainSorcererStreet Target, Player TargetPlayer, SpellAnimationSettings ActiveSpellAnimationSettings, MapSpellCast SpellCast, bool TargetsPlayer)
        {
            this.Map = Map;
            PreviousCamera = Map.Camera3DOverride;
            ListCreatureResult = new List<SpellCreatureResult>();
            SpellUser = SpellCast.SpellUser;
            this.ActiveSpellAnimationSettings = ActiveSpellAnimationSettings;

            if (TargetsPlayer)
            {
                Vector3 PlayerPosition = TargetPlayer.GamePiece.Position;
                EffectPosition = new Vector3(PlayerPosition.X, PlayerPosition.Z, PlayerPosition.Y);
            }
            else
            {
                TargetCreature = Target.DefendingCreature;
                if (TargetCreature == null)
                {
                    Vector3 TerritoryCenter = Map.GetTerritoryCenter(Target);
                    EffectPosition = new Vector3(TerritoryCenter.X, TerritoryCenter.Z, TerritoryCenter.Y);
                }
                else
                {
                    EffectCreature = TargetCreature;
                    ListCreatureResult.Add(new SpellCreatureResult(Target));
                    ResultHP = TargetCreature.CurrentHP;
                }
            }

            this.SpellCast = SpellCast;
        }

        public SpellAnimationContent(SorcererStreetMap Map, List<SpellCreatureResult> ListCreatureResult)
        {
            this.Map = Map;
            SpellUser = Map.ListPlayer[Map.ActivePlayerIndex];
            this.ListCreatureResult = new List<SpellCreatureResult>(ListCreatureResult);
            PreviousCamera = Map.Camera3DOverride;
            SpellApplied = true;
        }

        public void ShowCreatureHPChanges()
        {
            int FirstCreatureIndex = GetNextCreatureHPChangeIndex(0);
            if (FirstCreatureIndex < ListCreatureResult.Count)
            {
                if (Map.Camera3D != null && GameScreen.GraphicsDevice != null)
                {
                    Vector3 Position = Map.GetTerritoryCenter(ListCreatureResult[FirstCreatureIndex].Territory);
                    SpellCamera = new SpellCamera(Map, new Vector3(Position.X, Position.Z, Position.Y), 0);
                }
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellCreatureHPChangePhase(Map, this, FirstCreatureIndex));
            }
        }

        private static bool OwnsSymbols(Player AffectedPlayer)
        {
            foreach (int SymbolCount in AffectedPlayer.DicOwnedSymbols.Values)
            {
                if (SymbolCount > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<Player> GetAffectedOwners(List<TerrainSorcererStreet> ListTargetTerritory)
        {
            List<Player> ListAffectedOwner = new List<Player>();
            foreach (TerrainSorcererStreet TargetTerritory in ListTargetTerritory)
            {
                if (!ListAffectedOwner.Contains(TargetTerritory.PlayerOwner))
                {
                    ListAffectedOwner.Add(TargetTerritory.PlayerOwner);
                }
            }

            return ListAffectedOwner;
        }

        public bool ControlsAnimation(CreatureCard Creature)
        {
            return !Disposed && !UsesCreatureDepartureAnimation && IsCreatureReactionPlaying && Creature == TargetCreature;
        }

        public bool UsesCreatureDepartureAnimation
        {
            get
            {
                return ActiveSpellAnimationSettings != null && ActiveSpellAnimationSettings.TargetMotion == SpellAnimationSettings.TargetMotions.Depart;
            }
        }

        public void Load()
        {
            if (ActiveSpellVisualPlayback != null)
            {
                return;
            }
            double VisualDuration;
            if (ActiveSpellAnimationSettings.UsesWorldAnimation)
            {
                WorldVisual = Map.SpellVisuals.StartWorldAnimation(ActiveSpellAnimationSettings.Visual);
                VisualDuration = WorldVisual.Duration;
            }
            else
            {
                Visual = Map.SpellVisuals.GetVisual(ActiveSpellAnimationSettings);
                VisualEffect = new AlphaTestEffect(GameScreen.GraphicsDevice);
                Visual.IsLooping = false;
                Visual.PlayAnimation(ActiveSpellAnimationSettings.Animation);
                Visual.RestartAnimation();
                VisualDuration = Visual.AnimationDuration(ActiveSpellAnimationSettings.Animation);
            }

            ActiveSpellVisualPlayback = new SpellVisualPlayback(VisualDuration, ActiveSpellAnimationSettings.SoundFrame / ActiveSpellAnimationSettings.FramesPerSecond);
            if (!string.IsNullOrEmpty(ActiveSpellAnimationSettings.Announcement))
            {
                Announcement = new FMODSound(GameScreen.FMODSystem, ActiveSpellAnimationSettings.Announcement);
                Announcement.SetLoop(false);
            }

            if (!string.IsNullOrEmpty(ActiveSpellAnimationSettings.Sound))
            {
                Sound = new FMODSound(GameScreen.FMODSystem, ActiveSpellAnimationSettings.Sound);
                Sound.SetLoop(false);
            }

            if (Map.Camera3D != null)
            {
                if (GroupControllerRumble != null)
                {
                    SpellCamera = new SpellCamera(Map, EffectPosition, 3 * Map.TileSize.X);
                }
                else if (ReactionPlayer != null)
                {
                    SpellCamera = new SpellCamera(Map, EffectPosition, -3 * Map.TileSize.X);
                }
                else if (TargetedPlayer != null)
                {
                    SpellCamera = new SpellCamera(Map, EffectPosition, 0);
                }
                else if (EffectCreature != null)
                {
                    Vector3 CreaturePosition = Map3DDrawable.GetCreatureBoardPosition(Map, EffectCreature);
                    SpellCamera = new SpellCamera(Map, new Vector3(CreaturePosition.X, CreaturePosition.Z, CreaturePosition.Y), 0);
                }
            }

            if (Announcement != null)
            {
                Announcement.Play();
            }
        }

        public int GetNextCreatureHPChangeIndex(int FirstCreatureIndex)
        {
            for (int C = FirstCreatureIndex; C < ListCreatureResult.Count; ++C)
            {
                if (ListCreatureResult[C].ShouldDisplayHP)
                {
                    return C;
                }
            }

            return ListCreatureResult.Count;
        }

        public void StartPlayerReaction(double SecondsSinceImpact)
        {
            if (ReactionPlayer != null && PlayerReaction == null)
            {
                PlayerReaction = new PlayerSpellReaction(ReactionPlayer.GamePiece.UnitGltfModel, SecondsSinceImpact);
                if (!PlayerReaction.IsComplete)
                {
                    ReactionPlayer.GamePiece.SpellReaction = PlayerReaction;
                }
            }
        }

        public void UpdateCreatureReaction(double SecondsSinceImpact)
        {
            BoardModelAnimation CreatureAnimation = TargetCreature.GamePiece.BoardAnimation;
            if (!CreatureReactionStarted)
            {
                CreatureReactionStarted = true;
                if (UsesCreatureDepartureAnimation)
                {
                    CreatureReactionDuration = CreatureAction.DepartureTime;
                    Map.CreatureActions.StartAction(TargetCreature, new CreatureAction(CreatureAction.Animations.VanishFromLand));
                }
                else if (CreatureAnimation != null && TargetCreature.GamePiece.UnitGltfModel.AnimationNames.Count > 0)
                {
                    Animated3DModel Model = TargetCreature.GamePiece.UnitGltfModel;
                    CreatureReactionDuration = Model.AnimationDuration(Model.AnimationNames[0]);
                    CreatureAnimation.PlaySpellReaction();
                }
                else
                {
                    return;
                }
            }
            else if (!IsCreatureReactionPlaying)
            {
                return;
            }

            CreatureReactionSeconds = Math.Min(SecondsSinceImpact, CreatureReactionDuration);
            if (!UsesCreatureDepartureAnimation)
            {
                CreatureAnimation.SetAnimationSeconds(CreatureReactionSeconds);
                if (!IsCreatureReactionPlaying)
                {
                    CreatureAnimation.PlayCreatureIdle();
                }
            }
        }

        public bool HasSoundPlaying()
        {
            return (Sound != null && Sound.IsPlaying()) || (DeathSound != null && DeathSound.IsPlaying()) || (WorldVisual != null && WorldVisual.IsOneShotSoundPlaying());
        }

        public bool IsAnnouncementPlaying()
        {
            return Announcement != null && Announcement.IsPlaying();
        }

        public void PlaySpellSound()
        {
            if (Sound != null)
            {
                Sound.Play();
            }
        }

        public void SetVisualSeconds(double Seconds)
        {
            if (WorldVisual != null)
            {
                WorldVisual.AdvanceTo(Seconds);
            }
            else
            {
                Visual.SetAnimationSeconds(Seconds);
            }
        }

        public void ApplySpell()
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            List<CreatureCard> ListSpellTargetCreature = new List<CreatureCard>();
            foreach (SpellCreatureResult TargetCreatureResult in ListCreatureResult)
            {
                ListSpellTargetCreature.Add(TargetCreatureResult.Creature);
            }
            Context.ListDeferredSpellDeathCreature = ListSpellTargetCreature;
            SpellApplied = SpellCast.PayCostsAndApplyEffects();
            Context.ListDeferredSpellDeathCreature = null;
        }

        public void PlayDeathSound(CreatureCard DyingCreature)
        {
            string DeathSoundPath = DyingCreature.GetDeathSoundPath();
            if (DeathSoundPath != null)
            {
                ReleaseDeathSound();
                DeathSound = new FMODSound(GameScreen.FMODSystem, DeathSoundPath);
                DeathSound.SetLoop(false);
                DeathSound.Play();
            }
        }

        public void FinalizeDeath(SpellCreatureResult CreatureResult)
        {
            CreatureCard Creature = CreatureResult.Creature;
            TerrainSorcererStreet Territory = CreatureResult.Territory;
            if (Creature.CurrentHP > 0 || Territory.DefendingCreature != Creature)
            {
                return;
            }

            if (SpellCast == null)
            {
                Map.SorcererStreetParams.GlobalSpellContext = null;
                Map.GlobalSorcererStreetBattleContext.SpellContext = null;
                Map.KillCreature(Territory);
                Map.UpdateTotalMagic();
                return;
            }
            SpellCast.FinishCreatureDeath(Territory);
        }

        private void ReleaseDeathSound()
        {
            if (DeathSound != null)
            {
                DeathSound.Stop();
                SoundSystem.ReleaseSound(DeathSound);
                DeathSound = null;
            }
        }

        public void DrawEffect(Matrix View, Matrix Projection)
        {
            if (Disposed || ActiveSpellVisualPlayback == null || !ActiveSpellVisualPlayback.VisualStarted || ActiveSpellVisualPlayback.IsComplete)
            {
                return;
            }
            GraphicsDevice Device = GameScreen.GraphicsDevice;
            BlendState Blend = Device.BlendState;
            DepthStencilState Depth = Device.DepthStencilState;
            RasterizerState Rasterizer = Device.RasterizerState;
            SamplerState Sampler = Device.SamplerStates[0];
            Matrix World;
            if (EffectCreature != null)
            {
                World = Map3DDrawable.GetCreatureWorld(Map, EffectCreature, Map.GetNativeToBoardScale() * ActiveSpellAnimationSettings.Scale);
            }
            else
            {
                World = Matrix.CreateScale(Map.GetNativeToBoardScale() * ActiveSpellAnimationSettings.Scale) * Matrix.CreateTranslation(EffectPosition);
            }
            if (WorldVisual != null)
            {
                WorldVisual.Draw(Device, World, View, Projection);
            }
            else
            {
                Visual.Draw(Device, new GameTime(), VisualEffect, View, Projection, Matrix.CreateScale(1, 1, -1) * World);
            }
            Device.BlendState = Blend;
            Device.DepthStencilState = Depth;
            Device.RasterizerState = Rasterizer;
            Device.SamplerStates[0] = Sampler;
        }

        public void Cancel()
        {
            if (UsesCreatureDepartureAnimation && TargetCreature != null)
            {
                Map.CreatureActions.StopAction(TargetCreature);
            }
            if (PlayerReaction != null && ReactionPlayer.GamePiece.SpellReaction == PlayerReaction)
            {
                ReactionPlayer.GamePiece.SpellReaction = null;
            }
            Unload();
        }

        public void Unload()
        {
            if (Disposed)
            {
                return;
            }
            Disposed = true;
            if (PlayerReaction != null && PlayerReaction.AnimationIndex < 0 && ReactionPlayer.GamePiece.SpellReaction == PlayerReaction)
            {
                ReactionPlayer.GamePiece.SpellReaction = null;
            }
            if (GroupControllerRumble != null)
            {
                GroupControllerRumble.Stop();
            }
            if (!UsesCreatureDepartureAnimation && IsCreatureReactionPlaying)
            {
                TargetCreature.GamePiece.BoardAnimation.PlayCreatureIdle();
            }
            if (SpellApplied)
            {
                foreach (SpellCreatureResult TargetCreatureResult in ListCreatureResult)
                {
                    FinalizeDeath(TargetCreatureResult);
                }
            }

            if (SpellCamera != null)
            {
                Map.Camera3DOverride = PreviousCamera;
            }
            if (WorldVisual != null)
            {
                Map.SpellVisuals.StopWorldAnimation(WorldVisual);
            }

            if (VisualEffect != null)
            {
                VisualEffect.Dispose();
            }
            if (Announcement != null)
            {
                Announcement.Stop();
            }
            if (Sound != null)
            {
                Sound.Stop();
            }
            ReleaseDeathSound();
            SoundSystem.ReleaseSound(Announcement);
            SoundSystem.ReleaseSound(Sound);
        }
    }
}
