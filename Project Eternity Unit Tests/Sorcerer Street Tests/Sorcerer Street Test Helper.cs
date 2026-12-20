using System.Reflection;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.UnitTests.SorcererStreetTests
{
    static class SorcererStreetTestHelper
    {
        // The steps of a battle's result, in the order they are played, for tests that wait for one of them.
        public enum ResultStages
        {
            NotStarted, BattleEndFirstCreature, BattleEndSecondCreature, EarlyEffects, ItemDefeatDamage, Regeneration, PostRegenerationDeath,
            PostRecoveryDefeatDamage, PostRecoveryInvaderEnchants, PostRecoveryDefenderEnchants, DefeatRewards, ItemDefeatRewards, Victory,
            AfterBattleRewards, LateDefeat, CardDeaths, DefeatedItemDiscards, RestoreInvader, RestoreDefender, ItemDiscards, Complete
        }

        // The spell context constructors the game no longer has, kept here so the tests still build the contexts they were written with.
        public static SpellActivationContext CreateSpellContext(Player SpellUser, SpellCard HandSpell)
        {
            return new SpellActivationContext(SpellUser, HandSpell);
        }

        public static SpellActivationContext CreateSpellContext(TerritoryAbilitySource TerritoryAbility)
        {
            return new SpellActivationContext(TerritoryAbility);
        }

        public static SpellActivationContext CreateSpellContext(Player SpellUser, Player Target, Card CastingCard, Card SelectedCard, SpellActivationContext.CardLocations Location,
            TerrainSorcererStreet Terrain = null, TerrainSorcererStreet SecondaryTerrain = null, string TerrainType = null)
        {
            SpellActivationContext NewSpellContext = (SpellActivationContext)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(SpellActivationContext));
            NewSpellContext.SpellType = SpellCard.SpellTypes.SingleFlash;
            NewSpellContext.SpellUser = SpellUser;
            NewSpellContext.Target = Target;
            NewSpellContext.CastingCard = CastingCard;
            NewSpellContext.SelectedCard = SelectedCard;
            NewSpellContext.Location = Location;
            NewSpellContext.Terrain = Terrain;
            NewSpellContext.SecondaryTerrain = SecondaryTerrain;
            NewSpellContext.TerrainType = TerrainType;
            return NewSpellContext;
        }

        public static SpellActivationContext CreateSpellContext(Player SpellUser, Player Target, Card CastingCard, SpellActivationContext.CardLocations Location, string SelectedCardType)
        {
            SpellActivationContext NewSpellContext = CreateSpellContext(SpellUser, Target, CastingCard, null, Location);
            NewSpellContext.SelectedCardType = SelectedCardType;
            return NewSpellContext;
        }

        public static SpellActivationContext CreateSpellContext(SpellActivationContext SourceSpellContext, Player Target, Card SelectedCard, SpellActivationContext.CardLocations Location,
            TerrainSorcererStreet Terrain = null, TerrainSorcererStreet SecondaryTerrain = null, string TerrainType = null)
        {
            SpellActivationContext NewSpellContext = new SpellActivationContext(SourceSpellContext);
            NewSpellContext.Target = Target;
            NewSpellContext.SelectedCard = SelectedCard;
            NewSpellContext.Location = Location;
            NewSpellContext.Terrain = Terrain;
            NewSpellContext.SecondaryTerrain = SecondaryTerrain;
            NewSpellContext.TerrainType = TerrainType;
            NewSpellContext.SelectedCardType = null;
            return NewSpellContext;
        }

        public static SpellActivationContext CreateSpellContext(SpellActivationContext SourceSpellContext, Area TargetArea)
        {
            SpellActivationContext NewSpellContext = new SpellActivationContext(SourceSpellContext);
            NewSpellContext.TargetArea = TargetArea;
            return NewSpellContext;
        }

        public static SpellActivationContext CreateSpellContext(SpellActivationContext SourceSpellContext, Player TargetPlayer)
        {
            SpellActivationContext NewSpellContext = new SpellActivationContext(SourceSpellContext);
            NewSpellContext.Target = TargetPlayer;
            return NewSpellContext;
        }

        public static SpellActivationContext CreateSpellContext(SpellActivationContext SourceSpellContext, TerrainSorcererStreet TargetTerritory)
        {
            SpellActivationContext NewSpellContext = CreateSpellContext(SourceSpellContext, TargetTerritory.PlayerOwner, null, SourceSpellContext.Location, TargetTerritory);
            if (NewSpellContext.Target == null)
            {
                NewSpellContext.Target = NewSpellContext.SpellUser;
            }

            return NewSpellContext;
        }

        public static SpellActivationContext CreateSpellContext(SpellActivationContext SourceSpellContext, SpellActivationContext.CardLocations Location, string SelectedCardType)
        {
            SpellActivationContext NewSpellContext = CreateSpellContext(SourceSpellContext, SourceSpellContext.Target, null, Location);
            NewSpellContext.SelectedCardType = SelectedCardType;
            return NewSpellContext;
        }

        public static ResultStages GetResultStage(SimulatedBattleResult Sequence)
        {
            if (Sequence == null)
            {
                return ResultStages.NotStarted;
            }

            if (Sequence.IsComplete)
            {
                return ResultStages.Complete;
            }

            switch (Sequence.NextStep)
            {
                case SimulatedBattleResult.ResultSteps.End:
                    if (Sequence.NextStepAttackOrderIndex == 0)
                    {
                        return ResultStages.BattleEndFirstCreature;
                    }

                    return ResultStages.BattleEndSecondCreature;

                case SimulatedBattleResult.ResultSteps.EarlyResult:
                    return ResultStages.EarlyEffects;

                case SimulatedBattleResult.ResultSteps.ItemDefeatDamageAfterRecovery:
                    return ResultStages.PostRecoveryDefeatDamage;

                case SimulatedBattleResult.ResultSteps.ItemDefeatDamage:
                    return ResultStages.ItemDefeatDamage;

                case SimulatedBattleResult.ResultSteps.Regeneration:
                    return ResultStages.Regeneration;

                case SimulatedBattleResult.ResultSteps.AfterOpponentRegeneration:
                    return ResultStages.PostRegenerationDeath;

                case SimulatedBattleResult.ResultSteps.AfterRecovery:
                    if (Sequence.NextStepAttackOrderIndex == 0)
                    {
                        return ResultStages.PostRecoveryInvaderEnchants;
                    }

                    return ResultStages.PostRecoveryDefenderEnchants;

                case SimulatedBattleResult.ResultSteps.ItemDefeatRewards:
                    return ResultStages.ItemDefeatRewards;

                case SimulatedBattleResult.ResultSteps.DefeatRewards:
                    return ResultStages.DefeatRewards;

                case SimulatedBattleResult.ResultSteps.Victory:
                    return ResultStages.Victory;

                case SimulatedBattleResult.ResultSteps.VictoryEnd:
                    return ResultStages.Victory;

                case SimulatedBattleResult.ResultSteps.AfterBattleRewards:
                    return ResultStages.AfterBattleRewards;

                case SimulatedBattleResult.ResultSteps.LateDefeat:
                    return ResultStages.LateDefeat;

                case SimulatedBattleResult.ResultSteps.CardDeath:
                    return ResultStages.CardDeaths;

                case SimulatedBattleResult.ResultSteps.DefeatedItemDiscard:
                    return ResultStages.DefeatedItemDiscards;

                case SimulatedBattleResult.ResultSteps.InvaderTransformationRestore:
                    return ResultStages.RestoreInvader;

                case SimulatedBattleResult.ResultSteps.DefenderTransformationRestore:
                    return ResultStages.RestoreDefender;

                default:
                    return ResultStages.ItemDiscards;
            }
        }

        public static System.Collections.Generic.List<SkillActivationContext> GetAvailableActivation(SorcererStreetBattleContext Context, string RequirementName)
        {
            System.Collections.Generic.List<SkillActivationContext> ListSkillActivation = new System.Collections.Generic.List<SkillActivationContext>();
            ListSkillActivation.AddRange(Context.SkillActivation.GetAvailableActivation(RequirementName, BattleSkillActivation.AbilitySources.Creature));
            ListSkillActivation.AddRange(Context.SkillActivation.GetAvailableActivation(RequirementName, BattleSkillActivation.AbilitySources.CreatureEnchant));
            ListSkillActivation.AddRange(Context.SkillActivation.GetAvailableActivation(RequirementName, BattleSkillActivation.AbilitySources.PlayerEnchant));
            ListSkillActivation.AddRange(Context.SkillActivation.GetAvailableActivation(RequirementName, BattleSkillActivation.AbilitySources.Item));
            return ListSkillActivation;
        }

        // Each of these plays one step of the battle's result for one creature, the way the AI's forecast does, and tells whether it queued an animation.
        public static bool ApplyEarlyResultAbilities(SorcererStreetBattleContext Context, BattleCreatureInfo Combatant)
        {
            ResultStepPlayback Playback = new ResultStepPlayback(Context);
            ActionPanelBattleEarlyResultPhase.StartEarlyResultAbilities(Context, GetAttackOrderIndex(Context, Combatant));
            return Playback.Finish();
        }

        public static bool ApplyItemDefeatDamageAbilities(SorcererStreetBattleContext Context, BattleCreatureInfo Combatant)
        {
            ResultStepPlayback Playback = new ResultStepPlayback(Context);
            Context.StartDefeatedCreatureAbilities(Combatant, ActionPanelBattleItemDefeatDamagePhase.RequirementName);
            return Playback.Finish();
        }

        public static bool ApplyCreatureDefeatRewards(SorcererStreetBattleContext Context, BattleCreatureInfo Combatant)
        {
            ResultStepPlayback Playback = new ResultStepPlayback(Context);
            Context.StartDefeatedCreatureAbilities(Combatant, ActionPanelBattleDefeatRewardsPhase.RequirementName);
            return Playback.Finish();
        }

        public static bool ApplyItemDefeatRewards(SorcererStreetBattleContext Context, BattleCreatureInfo Combatant)
        {
            ResultStepPlayback Playback = new ResultStepPlayback(Context);
            Context.StartDefeatedCreatureAbilities(Combatant, ActionPanelBattleItemDefeatRewardsPhase.RequirementName);
            return Playback.Finish();
        }

        public static bool ApplyAfterRewardsAbilities(SorcererStreetBattleContext Context, BattleCreatureInfo Combatant)
        {
            ResultStepPlayback Playback = new ResultStepPlayback(Context);
            Context.StartCreatureAbilities(Combatant, ActionPanelBattleAfterBattleRewardsPhase.RequirementName);
            return Playback.Finish();
        }

        public static bool ApplyLateDefeatAbilities(SorcererStreetBattleContext Context, BattleCreatureInfo Combatant)
        {
            ResultStepPlayback Playback = new ResultStepPlayback(Context);
            Context.StartDefeatedCreatureAbilities(Combatant, ActionPanelBattleLateDefeatPhase.RequirementName);
            return Playback.Finish();
        }

        // Gives every creature the regeneration a creature on the board grants, the way the Opal Idol does.
        public static void GrantBattleRegeneration(SorcererStreetBattleContext Context)
        {
            foreach (TerrainSorcererStreet Territory in Context.ListSummonedCreature)
            {
                if (Territory != null && Territory.DefendingCreature != null && !Territory.DefendingCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
                {
                    Territory.DefendingCreature.GlobalAbilities.BattleRegeneration = true;
                    return;
                }
            }
        }

        // Plays, for both creatures, what their opponent does once they have regenerated, and tells whether a creature died of it.
        public static bool ApplyPostRegenerationDeaths(SorcererStreetBattleContext Context)
        {
            bool InvaderDied = ApplyPostRegenerationDeaths(Context, Context.InvaderCreature);
            bool DefenderDied = ApplyPostRegenerationDeaths(Context, Context.DefenderCreature);
            return InvaderDied || DefenderDied;
        }

        public static bool ApplyPostRegenerationDeaths(SorcererStreetBattleContext Context, BattleCreatureInfo Regenerator)
        {
            bool AliveBeforePhase = Regenerator.FinalHP > 0;
            ResultStepPlayback Playback = new ResultStepPlayback(Context);
            ActionPanelBattleAfterOpponentRegenerationPhase.StartAfterOpponentRegenerationAbilities(Context, GetAttackOrderIndex(Context, Regenerator));
            Playback.Finish();
            return AliveBeforePhase && Regenerator.FinalHP <= 0;
        }

        // Plays every step of one attack the way the AI's forecast does. False when the attack cannot be made because a creature is dead or gone.
        public static bool ApplyAttack(SimulatedBattleAttack Attack)
        {
            if (!BattleAttackSequence.CanAttack(Attack.Attacker, Attack.Defender))
            {
                return false;
            }

            SorcererStreetBattleContext Context = Attack.Battle;
            BattleCreatureInfo PreviousSelfCreature = Context.SelfCreature;
            BattleCreatureInfo PreviousOpponentCreature = Context.OpponentCreature;
            Context.AbilitySequence.Reset();
            while (!Attack.IsComplete)
            {
                Attack.StartNextPhase();
                Context.AbilitySequence.ApplyPendingAbilities();
            }

            Context.SetCreatures(PreviousSelfCreature, PreviousOpponentCreature);
            return true;
        }

        private static int GetAttackOrderIndex(SorcererStreetBattleContext Context, BattleCreatureInfo Combatant)
        {
            if (Context.GetCreatureInAttackOrder(0) == Combatant)
            {
                return 0;
            }

            return 1;
        }

        // Plays the panels of a battle's result from the first one, the way the attack panel opens them, for the tests that advance the result frame by frame.
        public sealed class ResultPanelPlayback
        {
            private readonly SorcererStreetMap Map;
            private ActionPanel FirstPanel;
            // True once the first step of the result has finished and opened the next one.
            public bool Started;
            public bool VictoryStarted;

            public ResultPanelPlayback(SorcererStreetMap Map)
            {
                this.Map = Map;
            }

            public void OnSelect()
            {
                FirstPanel = new ActionPanelBattleEndPhase(Map, null, 0);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(FirstPanel);
            }

            public void DoUpdate(GameTime gameTime)
            {
                if (FirstPanel == null)
                {
                    OnSelect();
                }

                ActionPanel TopPanel = Map.ListActionMenuChoice.Last();
                if (TopPanel is ActionPanelBattle)
                {
                    TopPanel.DoUpdate(gameTime);
                }

                TopPanel = Map.ListActionMenuChoice.Last();
                if (TopPanel != FirstPanel)
                {
                    Started = true;
                }

                if (TopPanel is ActionPanelBattleVictoryPhase)
                {
                    VictoryStarted = true;
                }
            }

            public void BeginDraw(CustomSpriteBatch g)
            {
                Map.ListActionMenuChoice.Last().BeginDraw(g);
            }

            public void Draw(CustomSpriteBatch g)
            {
                Map.ListActionMenuChoice.Last().Draw(g);
            }

            // The stage the result will play next, as the result sequence of the tester names it.
            public ResultStages GetResultStage()
            {
                if (FirstPanel == null)
                {
                    return ResultStages.NotStarted;
                }

                ActionPanel TopPanel = Map.ListActionMenuChoice.Last();
                if (TopPanel is ActionPanelBattleEndPhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.BattleEndSecondCreature;
                    }

                    return ResultStages.EarlyEffects;
                }

                if (TopPanel is ActionPanelBattleEarlyResultPhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.EarlyEffects;
                    }

                    return ResultStages.ItemDefeatDamage;
                }

                if (TopPanel is ActionPanelBattleItemDefeatDamagePhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.ItemDefeatDamage;
                    }

                    return ResultStages.Regeneration;
                }

                if (TopPanel is ActionPanelBattleRegenerationPhase)
                {
                    return ResultStages.PostRegenerationDeath;
                }

                if (TopPanel is ActionPanelBattleAfterOpponentRegenerationPhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.Regeneration;
                    }

                    return ResultStages.PostRecoveryDefeatDamage;
                }

                if (TopPanel is ActionPanelBattleItemDefeatDamageAfterRecoveryPhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.PostRecoveryDefeatDamage;
                    }

                    return ResultStages.PostRecoveryInvaderEnchants;
                }

                if (TopPanel is ActionPanelBattleAfterRecoveryPhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.PostRecoveryDefenderEnchants;
                    }

                    return ResultStages.DefeatRewards;
                }

                if (TopPanel is ActionPanelBattleDefeatRewardsPhase)
                {
                    return ResultStages.ItemDefeatRewards;
                }

                if (TopPanel is ActionPanelBattleItemDefeatRewardsPhase)
                {
                    return ResultStages.Victory;
                }

                if (TopPanel is ActionPanelBattleVictoryPhase)
                {
                    return ResultStages.AfterBattleRewards;
                }

                if (TopPanel is ActionPanelBattleAfterBattleRewardsPhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.DefeatRewards;
                    }

                    return ResultStages.LateDefeat;
                }

                if (TopPanel is ActionPanelBattleLateDefeatPhase)
                {
                    if (GetAttackOrderIndex(TopPanel) == 0)
                    {
                        return ResultStages.LateDefeat;
                    }

                    return ResultStages.CardDeaths;
                }

                if (TopPanel is ActionPanelBattleCardDeathPhase)
                {
                    return ResultStages.RestoreInvader;
                }

                if (TopPanel is ActionPanelBattleTransformationRestorePhase)
                {
                    FieldInfo IsInvaderTurn = typeof(ActionPanelBattleTransformationRestorePhase).GetField("IsInvaderTurn", BindingFlags.Instance | BindingFlags.NonPublic);
                    if ((bool)IsInvaderTurn.GetValue(TopPanel))
                    {
                        return ResultStages.RestoreDefender;
                    }

                    return ResultStages.ItemDiscards;
                }

                return ResultStages.Complete;
            }

            private static int GetAttackOrderIndex(ActionPanel StepPanel)
            {
                return (int)StepPanel.GetType().GetField("AttackOrderIndex", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(StepPanel);
            }
        }

        // Plays the abilities one result step started, then gives the battle back the creatures it was aimed at.
        private sealed class ResultStepPlayback
        {
            private readonly SorcererStreetBattleContext Context;
            private readonly BattleCreatureInfo PreviousSelfCreature;
            private readonly BattleCreatureInfo PreviousOpponentCreature;
            private readonly int AnimationCountBeforeStep;

            public ResultStepPlayback(SorcererStreetBattleContext Context)
            {
                this.Context = Context;
                PreviousSelfCreature = Context.SelfCreature;
                PreviousOpponentCreature = Context.OpponentCreature;
                AnimationCountBeforeStep = Context.AbilityPlayback.PendingAnimationCount;
                Context.AbilitySequence.Reset();
            }

            public bool Finish()
            {
                Context.AbilitySequence.ApplyPendingAbilities();
                Context.SetCreatures(PreviousSelfCreature, PreviousOpponentCreature);
                return Context.AbilityPlayback.PendingAnimationCount > AnimationCountBeforeStep;
            }
        }

        public static ContentManager CreateRenderingContent(GraphicsDevice Device, string ContentRoot)
        {
            GameServiceContainer Services = new GameServiceContainer();
            Services.AddService(typeof(IGraphicsDeviceService), new TestGraphicsService(Device));
            return new ContentManager(Services, ContentRoot);
        }

        // Writes a one-level Color texture as a compiled asset, so a test can load its own pixels through Content.Load.
        public static void SaveCompiledTexture(string AssetFile, int Width, Color[] ArrayPixel)
        {
            using System.IO.MemoryStream Body = new System.IO.MemoryStream();
            using System.IO.BinaryWriter BodyWriter = new System.IO.BinaryWriter(Body);
            BodyWriter.Write((byte)1);
            BodyWriter.Write("Microsoft.Xna.Framework.Content.Texture2DReader");
            BodyWriter.Write(0);
            BodyWriter.Write((byte)0);
            BodyWriter.Write((byte)1);
            BodyWriter.Write((int)SurfaceFormat.Color);
            BodyWriter.Write(Width);
            BodyWriter.Write(ArrayPixel.Length / Width);
            BodyWriter.Write(1);
            BodyWriter.Write(ArrayPixel.Length * 4);
            foreach (Color Pixel in ArrayPixel)
            {
                BodyWriter.Write(Pixel.PackedValue);
            }
            BodyWriter.Flush();

            using System.IO.FileStream Output = System.IO.File.Create(AssetFile);
            using System.IO.BinaryWriter OutputWriter = new System.IO.BinaryWriter(Output);
            OutputWriter.Write(new byte[] { (byte)'X', (byte)'N', (byte)'B', (byte)'w', 5, 1 });
            OutputWriter.Write((int)(10 + Body.Length));
            OutputWriter.Write(Body.ToArray());
        }

        // Saves a timeline and loads it back with a ContentManager, the way an animation file gives its timelines their Content.
        public static ProjectEternity.GameScreens.AnimationScreen.Timeline ReloadTimeline(ProjectEternity.GameScreens.AnimationScreen.Timeline SourceTimeline, ContentManager Content)
        {
            using System.IO.MemoryStream Data = new System.IO.MemoryStream();
            using System.IO.BinaryWriter BW = new System.IO.BinaryWriter(Data);
            SourceTimeline.Save(BW);
            BW.Flush();
            Data.Position = 0;
            using System.IO.BinaryReader BR = new System.IO.BinaryReader(Data);
            System.Collections.Generic.Dictionary<string, ProjectEternity.GameScreens.AnimationScreen.Timeline> DicTimelineByType = new System.Collections.Generic.Dictionary<string, ProjectEternity.GameScreens.AnimationScreen.Timeline>();
            DicTimelineByType.Add(SourceTimeline.TimelineEventType, SourceTimeline);
            return ProjectEternity.GameScreens.AnimationScreen.Timeline.Load(BR, Content, null, DicTimelineByType);
        }

        public static CreatureCardAnimation LoadCreatureCardAnimation(bool AnimationOnRight, string AnimationPath, BattleCreatureInfo AnimatedCreature, bool LoopsAnimation, ContentManager Content,
            Card DisplayedCard, BattleCreatureInfo OpponentCreature, bool OrientedForSide)
        {
            CreatureCardAnimation LoadedAnimation = new CreatureCardAnimation(AnimationPath, AnimatedCreature, AnimationOnRight, LoopsAnimation, OrientedForSide, Content);
            LoadedAnimation.SetPresentedCard(DisplayedCard, OpponentCreature);
            LoadedAnimation.LoadOnBattleCard();
            return LoadedAnimation;
        }

        public static Card GetPresentationItem(AnimationScreen Screen)
        {
            if (Screen.PresentedCard == null)
            {
                return null;
            }

            return Screen.PresentedCard.Card;
        }

        public static CreatureCard CreateCreature(string Path, int MaxHP, int MaxST)
        {
            CreatureCard Card = new CreatureCard(MaxHP, MaxST);
            typeof(Card).GetField("Path").SetValue(Card, Path);
            PrepareCreature(Card);
            return Card;
        }

        public static void PrepareCreature(CreatureCard Card)
        {
            CardAbilities Abilities = Card.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            Abilities.ArrayElementAffinity = new CreatureCard.ElementalAffinity[] { CreatureCard.ElementalAffinity.Neutral };
        }

        public static void UseDeathmatchRule(SorcererStreetMap Map)
        {
            Map.GameRule = new DeathmatchGameInfo(true, null).GetRule(Map);
        }

        public static void GiveCharacter(Player ActivePlayer)
        {
            PlayerCharacter LoadedCharacter = new PlayerCharacter("Begins/Gantz", null, null, null, null, null);
            ActivePlayer.Inventory.Character = new PlayerCharacterInfo(LoadedCharacter);
        }

        // Asks a spell's target type whether the spell can be cast on these targets. Each target type has its own check.
        public static bool CanCastOn(ProjectEternity.Core.Skill.ManualSkillTarget SpellTarget, ProjectEternity.Core.Skill.ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            if (SpellTarget is SorcererStreetPlayerTargetType PlayerTargetType)
            {
                return PlayerTargetType.CanCastOnPlayer(Spell, TargetSpellContext);
            }

            if (SpellTarget is SorcererStreetCardSpellTarget CardSpellTarget)
            {
                return CardSpellTarget.CanCastOnPlayer(Spell, TargetSpellContext);
            }

            if (SpellTarget is SorcererStreetPlayerCreatureTarget PlayerCreatureTarget)
            {
                if (TargetSpellContext.Terrain == null)
                {
                    return PlayerCreatureTarget.GetTargetTerritories(Spell, TargetSpellContext, TargetSpellContext.Target).Count > 0;
                }

                return PlayerCreatureTarget.CanCastOnTerritory(Spell, TargetSpellContext);
            }

            if (SpellTarget is SorcererStreetCreaturePairTarget CreaturePairTarget)
            {
                if (TargetSpellContext.Terrain == null)
                {
                    return CreaturePairTarget.GetCreaturePairs(Spell, TargetSpellContext, TargetSpellContext.Target).Count > 0;
                }

                return CreaturePairTarget.CanCastOnCreaturePair(Spell, TargetSpellContext);
            }

            if (SpellTarget is SorcererStreetTerritoryReplacementTarget ReplacementTarget)
            {
                if (TargetSpellContext.Terrain == null)
                {
                    return ReplacementTarget.GetTargetTerritories(Spell, TargetSpellContext, TargetSpellContext.Target).Count > 0;
                }

                return ReplacementTarget.CanReplaceCreatureOnTerritory(Spell, TargetSpellContext);
            }

            if (SpellTarget is SorcererStreetTerritoryInvasionTarget InvasionTarget)
            {
                if (TargetSpellContext.Terrain == null)
                {
                    return TargetSpellContext.Target == TargetSpellContext.SpellUser && InvasionTarget.GetTargetTerritories(Spell, TargetSpellContext).Count > 0;
                }

                return InvasionTarget.CanInvadeTerritory(Spell, TargetSpellContext);
            }

            if (SpellTarget is SorcererStreetCreatureMovementTarget MovementTarget)
            {
                if (TargetSpellContext.SecondaryTerrain == null)
                {
                    return MovementTarget.CanMoveCreature(Spell, TargetSpellContext);
                }

                return MovementTarget.CanMoveCreatureToDestination(Spell, TargetSpellContext);
            }

            MethodInfo TerritoryCheck = SpellTarget.GetType().GetMethod("CanCastOnTerritory");
            return (bool)TerritoryCheck.Invoke(SpellTarget, new object[] { Spell, TargetSpellContext });
        }

        public static bool TargetsTerritory(ProjectEternity.Core.Skill.ManualSkillTarget SpellTarget)
        {
            return SpellTarget.GetType().GetMethod("CanCastOnTerritory") != null && !(SpellTarget is SorcererStreetPlayerCreatureTarget);
        }

        public static System.Collections.Generic.List<TerrainSorcererStreet> GetAffectedTerritories(ProjectEternity.Core.Skill.ManualSkillTarget SpellTarget, ProjectEternity.Core.Skill.ManualSkill Spell,
            SpellActivationContext SpellContext)
        {
            if (SpellTarget is SorcererStreetAllCreaturesAreaTargetType AreaTargetType)
            {
                return AreaTargetType.GetAffectedTerritoriesByArea(Spell, SpellContext)[SpellContext.TargetArea];
            }

            return ((SorcererStreetAllCreaturesTargetType)SpellTarget).GetAffectedTerritories(Spell, SpellContext);
        }

        // The targets a spell's target type gives the AI to choose from.
        public static System.Collections.Generic.List<SpellActivationContext> GetAISpellTargets(SorcererStreetMap Map, ProjectEternity.Core.Skill.ManualSkill Spell, SpellActivationContext SpellContext)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            Params.GlobalSpellContext = SpellContext;
            Params.AIEffectPreview = new AIEffectPreview(SpellContext);
            Spell.Target.PreviewForAI(Spell);
            System.Collections.Generic.List<SpellActivationContext> ListTargetSpellContext = Params.AIEffectPreview.ListTargetSpellContext;
            Params.AIEffectPreview = null;
            return ListTargetSpellContext;
        }

        public static MapSpellCast CreateSpellCast(SorcererStreetMap Map, ProjectEternity.Core.Skill.ManualSkill Spell, SpellActivationContext TargetSpellContext,
            System.Collections.Generic.IReadOnlyList<Card> ListDiscardedCard)
        {
            if (Spell.Target is SorcererStreetPlayerTargetType PlayerTargetType)
            {
                return new PlayerSpellCast(Map, PlayerTargetType, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetNoTargetTargetType)
            {
                return new NoTargetSpellCast(Map, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetAllPlayerTargetType)
            {
                return new AllPlayersSpellCast(Map, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetAllCreaturesTargetType || Spell.Target is SorcererStreetAllCreaturesAreaTargetType)
            {
                return new CreatureGroupSpellCast(Map, Spell, TargetSpellContext, GetAffectedTerritories(Spell.Target, Spell, TargetSpellContext), ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetCardSpellTarget CardSpellTarget)
            {
                return new CardSpellCast(Map, CardSpellTarget, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetPlayerCreatureTarget PlayerCreatureTarget)
            {
                return new PlayerCreatureSpellCast(Map, PlayerCreatureTarget, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetCreaturePairTarget CreaturePairTarget)
            {
                return new CreaturePairSpellCast(Map, CreaturePairTarget, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetTerritoryReplacementTarget ReplacementTarget)
            {
                return new TerritoryReplacementSpellCast(Map, ReplacementTarget, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetTerritoryInvasionTarget InvasionTarget)
            {
                return new TerritoryInvasionSpellCast(Map, InvasionTarget, Spell, TargetSpellContext, ListDiscardedCard);
            }

            if (Spell.Target is SorcererStreetCreatureMovementTarget MovementTarget)
            {
                return new CreatureMovementSpellCast(Map, MovementTarget, Spell, TargetSpellContext, ListDiscardedCard);
            }

            return new CreatureSpellCast(Map, Spell, TargetSpellContext, ListDiscardedCard);
        }

        // The name of the PlayerTarget setting of a target type that has one. The others are always cast by the spell user on their own behalf.
        public static string GetPlayerTargetName(ProjectEternity.Core.Skill.ManualSkillTarget SpellTarget)
        {
            PropertyInfo PlayerTargetProperty = SpellTarget.GetType().GetProperty("PlayerTarget");
            if (PlayerTargetProperty == null)
            {
                return "Self";
            }

            return PlayerTargetProperty.GetValue(SpellTarget).ToString();
        }
    }
    internal sealed class TestGraphicsService : IGraphicsDeviceService
    {
        public GraphicsDevice GraphicsDevice { get; }
        public event EventHandler<EventArgs> DeviceCreated
        {
            add { }
            remove { }
        }
        public event EventHandler<EventArgs> DeviceDisposing
        {
            add { }
            remove { }
        }
        public event EventHandler<EventArgs> DeviceReset
        {
            add { }
            remove { }
        }
        public event EventHandler<EventArgs> DeviceResetting
        {
            add { }
            remove { }
        }

        public TestGraphicsService(GraphicsDevice Device)
        {
            GraphicsDevice = Device;
        }
    }
}
