using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class Enchant
    {
        public BaseAutomaticSkill Skill;
        public Player SourcePlayer;
        public Texture2D sprIcon;
        public UnitMap3D Unit3DSprite;
        public AnimatedModel Unit3DModel;

        public Enchant(BaseAutomaticSkill Skill)
        {
            this.Skill = Skill;
        }

        public Enchant(BaseAutomaticSkill Skill, Texture2D sprIcon)
        {
            this.Skill = Skill;
            this.sprIcon = sprIcon;
            if (sprIcon == null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            Unit3DSprite = new UnitMap3D(GameScreen.GraphicsDevice, GameScreen.ContentFallback.Load<Effect>("Shaders/Billboard 3D"), sprIcon, 1, 0f);
            Unit3DSprite.SetScale(new Microsoft.Xna.Framework.Vector2(16, 16));
        }
    }

    public static class EnchantHelper
    {
        public const string RemoveEnchantEffectName = "Sorcerer Street Remove Enchant";

        public static bool RemovesEnchantments(ManualSkill Spell)
        {
            if (Spell == null || Spell.ListEffect.Count == 0)
            {
                return false;
            }
            foreach (BaseEffect Effect in Spell.ListEffect)
            {
                if (Effect.EffectTypeName != RemoveEnchantEffectName)
                {
                    return false;
                }
            }
            return true;
        }

        public static CreatureCard GetCreatureEnchantTarget(SorcererStreetBattleContext Context, bool SelfAtCreaturePhase = false, bool DefenderInBattle = false)
        {
            Context.RequireCreatureContext();
            if (Context.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                return Context.SelfCreature.Creature;
            }
            if (DefenderInBattle)
            {
                if (Context.DefenderCreature == null || Context.DefenderCreature.Creature == null)
                {
                    throw new InvalidOperationException("Territory enchant requires an initialized battle defender.");
                }
                return Context.DefenderCreature.Creature;
            }
            if (SelfAtCreaturePhase && Context.ActiveSkillActivation != null)
            {
                foreach (BaseSkillRequirement Requirement in Context.ActiveSkillActivation.ListRequirement)
                {
                    if (Requirement.SkillRequirementName == BattleAttackRules.CreatureModifierRequirement)
                    {
                        return Context.SelfCreature.Creature;
                    }
                }
            }
            return Context.OpponentCreature.Creature;
        }

        public static void ActivateOnTerrain(SorcererStreetMap Map, SorcererStreetBattleContext Context, ManualSkill Spell, TerrainSorcererStreet Terrain, int PlayerIndex,
            SpellActivationContext Selection = null)
        {
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Context);
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            try
            {
                if (Terrain.DefendingCreature != null)
                {
                    ActivateEnchantOnCreature(Map, Context, Spell, PlayerIndex, Terrain.DefendingCreature, Selection);
                    return;
                }
                Context.SetMapEffectTarget(Map, null, PlayerIndex, Terrain, null, PlayerIndex);
                Context.Selection = Selection;
                for (int E = Spell.ListEffect.Count - 1; E >= 0; --E)
                {
                    Spell.ListEffect[E].Copy().ExecuteEffect();
                }

            }
            finally
            {
                Context.RestoreActivation(PreviousContext);
                Map.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        public static void ActivateEnchantOnCreature(SorcererStreetMap Map, SorcererStreetBattleContext GlobalContext, ManualSkill Spell, int PlayerIndex, CreatureCard SelfCreature,
            SpellActivationContext Selection = null)
        {
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(GlobalContext);
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            SpellActivationContext PreviousSpell = Map.SorcererStreetParams.GlobalSpellContext;
            try
            {
                if (SelfCreature == null)
                {
                    throw new ArgumentNullException(nameof(SelfCreature));
                }
                GlobalContext.SetMapEffectTarget(Map, SelfCreature, PlayerIndex, Map.GetTerrain(SelfCreature.GamePiece.Position), SelfCreature, PlayerIndex);
                GlobalContext.Selection = Selection;
                Map.SorcererStreetParams.GlobalSpellContext = Selection;

                bool IsValid = Spell.CanActivateEffectsOnTarget(SelfCreature.Effects);

                if (!IsValid)
                {
                    return;
                }
                for (int E = Spell.ListEffect.Count - 1; E >= 0; --E)
                {
                    BaseEffect ActiveEffect = Spell.ListEffect[E].Copy();

                    ActiveEffect.ExecuteEffect();
                }

                if (GlobalContext.ActiveTerrain.DefendingCreature != SelfCreature)
                {
                    return;
                }

                if (SelfCreature.Enchant != null)
                {
                    foreach (BaseSkillActivation Activation in SelfCreature.Enchant.Skill.CurrentSkillLevel.ListActivation)
                    {
                        for (int E = Activation.ListEffect.Count - 1; E >= 0; --E)
                        {
                            BaseEffect ActiveEffect = Activation.ListEffect[E];

                            foreach (BaseEffectLifetime ActiveLifetime in ActiveEffect.Lifetime)
                            {
                                if (ActiveLifetime.LifetimeType == SkillEffect.LifetimeTypeTurns)
                                {
                                    ActiveLifetime.LifetimeType = SkillEffect.LifetimeTypeTurns + GlobalContext.SelfCreature.PlayerIndex;
                                }

                                ActiveLifetime.Lifetime = ActiveLifetime.LifetimeTypeValue;
                            }
                        }
                    }

                    GlobalContext.ActivateCreatureEnchant(SelfCreature.Enchant, BattleAttackRules.EnchantModifierRequirement, false);
                }

            }
            finally
            {
                GlobalContext.RestoreActivation(PreviousContext);
                Map.SorcererStreetParams.GlobalSpellContext = PreviousSpell;
                Map.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        /// <summary>
        /// Bypass skill activation to not store any effect.
        /// </summary>
        /// <param name="Context"></param>
        /// <param name="Spell"></param>
        /// <param name="Invader"></param>
        /// <param name="Defender"></param>
        public static void ActivateOnPlayer(SorcererStreetMap Map, SorcererStreetBattleContext GlobalContext, ManualSkill Spell, int PlayerIndex, CreatureCard SelfCreature,
            SpellActivationContext Selection = null)
        {
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(GlobalContext);
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            SpellActivationContext PreviousSpell = Map.SorcererStreetParams.GlobalSpellContext;
            try
            {
                Player ActivePlayer = Map.ListPlayer[PlayerIndex];
                Map.GlobalPlayerContext.SetPlayer(PlayerIndex, ActivePlayer);

                if (ActivePlayer.Enchant != null && !RemovesEnchantments(Spell) && ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).NeutralizeNextSpell)
                {
                    ActivePlayer.Enchant = null;
                    return;
                }

                TerrainSorcererStreet TargetTerritory = null;
                if (Selection != null)
                {
                    TargetTerritory = Selection.Terrain;
                }
                if (TargetTerritory != null)
                {
                    SelfCreature = TargetTerritory.DefendingCreature;
                }
                GlobalContext.SetMapEffectTarget(Map, SelfCreature, PlayerIndex, TargetTerritory, SelfCreature, PlayerIndex);
                GlobalContext.Selection = Selection;
                Map.SorcererStreetParams.GlobalSpellContext = Selection;

                bool IsValid = Spell.CanActivateEffectsOnTarget(ActivePlayer.Effects);

                if (!IsValid)
                {
                    return;
                }

                for (int E = Spell.ListEffect.Count - 1; E >= 0; --E)
                {
                    BaseEffect ActiveEffect = Spell.ListEffect[E].Copy();

                    ActiveEffect.ExecuteEffect();
                }

                if (ActivePlayer.Enchant != null)
                {
                    foreach (BaseSkillActivation Activation in ActivePlayer.Enchant.Skill.CurrentSkillLevel.ListActivation)
                    {
                        for (int E = Activation.ListEffect.Count - 1; E >= 0; --E)
                        {
                            BaseEffect ActiveEffect = Activation.ListEffect[E];

                            foreach (BaseEffectLifetime ActiveLifetime in ActiveEffect.Lifetime)
                            {
                                if (ActiveLifetime.LifetimeType == SkillEffect.LifetimeTypeTurns)
                                {
                                    ActiveLifetime.LifetimeType = SkillEffect.LifetimeTypeTurns + PlayerIndex;
                                }

                                ActiveLifetime.Lifetime = ActiveLifetime.LifetimeTypeValue;
                            }
                        }
                    }

                    List<BaseSkillActivation> ListActivation = ActivePlayer.Enchant.Skill.GetAvailableActivation(SorcererStreetOnCreateRequirement.Name);

                    foreach (BaseSkillActivation ActiveSkill in ListActivation)
                    {
                        ActiveSkill.Activate(ActivePlayer.Enchant.Skill.Name);
                    }
                }

            }
            finally
            {
                GlobalContext.RestoreActivation(PreviousContext);
                Map.SorcererStreetParams.GlobalSpellContext = PreviousSpell;
                Map.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        public static void ReapplyPlayerEnchant(SorcererStreetMap Map, Player ActivePlayer)
        {
            ActivePlayer.ClearAbilities();
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Map.GlobalSorcererStreetBattleContext);
            int PreviousIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int Index = Map.ListPlayer.IndexOf(ActivePlayer);
            Map.GlobalSorcererStreetBattleContext.SetMapEffectTarget(Map, null, Index, null, null, Index);
            Map.GlobalPlayerContext.SetPlayer(Index, ActivePlayer);
            try
            {
                SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
                ActivateOnPlayer(Context, ActivePlayer, Context.SelfCreature, Context.OpponentCreature);
            }
            finally
            {
                Map.GlobalSorcererStreetBattleContext.RestoreActivation(PreviousContext);
                Map.GlobalPlayerContext.SetPlayer(PreviousIndex, PreviousPlayer);
            }
        }

        public static void ActivateOnPlayer(SorcererStreetBattleContext GlobalContext, Player ActivePlayer, BattleCreatureInfo Invader, BattleCreatureInfo Defender)
        {
            if (ActivePlayer.Enchant == null)
            {
                return;
            }

            GlobalContext.EffectActivationPhase = EffectActivationPhases.Enchant;

            GlobalContext.SelfCreature = Invader;
            GlobalContext.OpponentCreature = Defender;

            List<BaseSkillActivation> ListActivation = ActivePlayer.Enchant.Skill.GetAvailableActivation(SorcererStreetOnCreateRequirement.Name);

            foreach (BaseSkillActivation ActiveSkill in ListActivation)
            {
                ActiveSkill.Activate(ActivePlayer.Enchant.Skill.Name);
            }
        }

        public static void ReapplyCreatureAbilities(SorcererStreetBattleContext Context, BattleCreatureInfo CreatureToRefresh)
        {
            SorcererStreetBattleContext Previous = new SorcererStreetBattleContext(Context);
            try
            {
                Context.SelfCreature = CreatureToRefresh;
                Context.OpponentCreature = CreatureToRefresh;
                Context.EffectActivationPhase = EffectActivationPhases.None;
                Context.ActivateSkill(CreatureToRefresh.Creature.GetAvailableActivation("Sorcerer Street On Load"));
                CreatureToRefresh.Creature.ClearAbilities();
                Context.EffectActivationPhase = EffectActivationPhases.Enchant;
                CardAbilities Abilities = CreatureToRefresh.Creature.GetCurrentAbilities(EffectActivationPhases.Enchant);
                Abilities.EffectLimit = false;
                if (CreatureToRefresh.Creature.Enchant != null && CreatureToRefresh.Creature.Enchant.Skill != null)
                {
                    Enchant CreatureEnchant = CreatureToRefresh.Creature.Enchant;
                    Context.ActivateCreatureEnchant(CreatureEnchant, SorcererStreetOnCreateRequirement.Name, true);
                    Context.ActivateCreatureEnchant(CreatureEnchant, BattleAttackRules.EnchantModifierRequirement, true);
                }
                if (CreatureToRefresh.Creature.IsParalyzed(EffectActivationPhases.Enchant))
                {
                    Abilities.LandLevelLock = false;
                    Abilities.LandLevelDowngradeLock = false;
                }
            }
            finally
            {
                Context.RestoreActivation(Previous);
            }
        }

        public static void ActivateOnCreatures(SorcererStreetMap Map, SorcererStreetBattleContext Context, List<TerrainSorcererStreet> ListSummonedCreature)
        {
            SorcererStreetBattleContext Previous = new SorcererStreetBattleContext(Context);
            try
            {
                List<TerrainSorcererStreet> ListTerrain = new List<TerrainSorcererStreet>();
                foreach (TerrainSorcererStreet Terrain in ListSummonedCreature)
                {
                    ListTerrain.Add(Terrain);
                }
                foreach (TerrainSorcererStreet Terrain in ListTerrain)
                {
                    if (Terrain.DefendingCreature == null || Terrain.PlayerOwner == null)
                    {
                        continue;
                    }
                    int OwnerIndex = Map.ListPlayer.IndexOf(Terrain.PlayerOwner);
                    Context.SetMapEffectTarget(Map, Terrain.DefendingCreature, OwnerIndex, Terrain, Terrain.DefendingCreature, OwnerIndex);
                    ReapplyCreatureAbilities(Context, Context.SelfCreature);
                }
            }
            finally
            {
                Context.RestoreActivation(Previous);
            }
        }

        public static void ActivateLapBonusEnchants(SorcererStreetMap Map, Player Recipient, int Amount)
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Context);
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            try
            {
                for (int P = 0; P < Map.ListPlayer.Count; ++P)
                {
                    Player Owner = Map.ListPlayer[P];
                    Enchant Enchant = Owner.Enchant;
                    if (Enchant == null || Enchant.Skill == null)
                    {
                        continue;
                    }
                    Context.SetMapEffectTarget(Map, null, P, null, null, Map.ListPlayer.IndexOf(Recipient));
                    Context.LapBonusAmount = Amount;
                    Context.EnchantmentSourcePlayer = Enchant.SourcePlayer;
                    Map.GlobalPlayerContext.SetPlayer(P, Owner);
                    string Requirement = "Sorcerer Street Other Player Lap Bonus";
                    if (Owner == Recipient)
                    {
                        Requirement = "Sorcerer Street On Lap Bonus";
                    }
                    foreach (BaseSkillActivation Activation in Enchant.Skill.GetAvailableActivation(Requirement))
                    {
                        Activation.Activate(Enchant.Skill.Name);
                    }
                }
            }
            finally
            {
                Context.RestoreActivation(PreviousContext);
                Map.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        public static void ActivateCreaturePlacement(SorcererStreetMap Map, TerrainSorcererStreet Terrain, bool ActivateSummonEffects)
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Context);
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            try
            {
                CreatureCard Creature = Terrain.DefendingCreature;
                int OwnerIndex = Map.ListPlayer.IndexOf(Terrain.PlayerOwner);
                Context.SetMapEffectTarget(Map, Creature, OwnerIndex, Terrain, Creature, OwnerIndex);
                Map.GlobalPlayerContext.SetPlayer(OwnerIndex, Terrain.PlayerOwner);
                if (ActivateSummonEffects)
                {
                    Context.ActivateSkill(Creature.GetAvailableActivation("Sorcerer Street On Summoned"));
                }
                if (Terrain.DefendingCreature != Creature)
                {
                    return;
                }
                Enchant CreatureEnchant = Creature.Enchant;
                if (CreatureEnchant != null && CreatureEnchant.Skill != null)
                {
                    Context.ActivateCreatureEnchant(CreatureEnchant, SorcererStreetOnCreateRequirement.Name, true);
                    Context.ActivateCreatureEnchant(CreatureEnchant, BattleAttackRules.EnchantModifierRequirement, true);
                }
            }
            finally
            {
                Context.RestoreActivation(PreviousContext);
                Map.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        public static bool ActivateCreatureWalkedOver(SorcererStreetMap Map, TerrainSorcererStreet Terrain, Player Visitor)
        {
            CreatureCard Creature = Terrain.DefendingCreature;
            if (Creature == null || Terrain.PlayerOwner == null || Creature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
            {
                return false;
            }
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Context);
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            bool PreviousStopRequest = Map.GlobalPlayerContext.MovementStopRequested;
            try
            {
                int OwnerIndex = Map.ListPlayer.IndexOf(Terrain.PlayerOwner);
                int VisitorIndex = Map.ListPlayer.IndexOf(Visitor);
                Context.SetMapEffectTarget(Map, Creature, OwnerIndex, Terrain, null, VisitorIndex);
                Map.GlobalPlayerContext.SetPlayer(VisitorIndex, Visitor);
                Map.GlobalPlayerContext.MovementStopRequested = false;
                Context.ActivateSkill(Creature.GetAvailableActivation("Sorcerer Street On Walked Over"));
                return Map.GlobalPlayerContext.MovementStopRequested;
            }
            finally
            {
                Context.RestoreActivation(PreviousContext);
                Map.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
                Map.GlobalPlayerContext.MovementStopRequested = PreviousStopRequest;
            }
        }

        public static void ActivateCreatureDestroyedOutsideBattle(SorcererStreetMap Map, TerrainSorcererStreet Terrain, SpellActivationContext SpellContext)
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            CreatureCard Creature = Terrain.DefendingCreature;
            if (Context.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle || Creature == null)
            {
                return;
            }
            Enchant CreatureEnchant = Creature.Enchant;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Context);
            Player PreviousPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            try
            {
                int OwnerIndex = Map.ListPlayer.IndexOf(Terrain.PlayerOwner);
                Context.SetMapEffectTarget(Map, Terrain.DefendingCreature, OwnerIndex, Terrain, Terrain.DefendingCreature, OwnerIndex);
                if (SpellContext != null)
                {
                    Context.Selection = SpellContext;
                }
                else
                {
                    Context.Selection = PreviousContext.Selection;
                }
                if (CreatureEnchant != null)
                {
                    Context.EnchantmentSourcePlayer = CreatureEnchant.SourcePlayer;
                }
                else
                {
                    Context.EnchantmentSourcePlayer = null;
                }
                Map.GlobalPlayerContext.SetPlayer(OwnerIndex, Terrain.PlayerOwner);
                if (!Creature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
                {
                    Context.ActivateSkill(Creature.GetAvailableActivation("Sorcerer Street Destroyed By Spell"));
                }
                if (CreatureEnchant != null && CreatureEnchant.Skill != null)
                {
                    foreach (BaseSkillActivation Activation in CreatureEnchant.Skill.GetAvailableActivation("Sorcerer Street Destroyed Outside Battle"))
                    {
                        Activation.Activate(CreatureEnchant.Skill.Name);
                    }
                }
            }
            finally
            {
                Context.RestoreActivation(PreviousContext);
                Map.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        public static void OnCreatureMoved(SorcererStreetMap Map, TerrainSorcererStreet Source, TerrainSorcererStreet Destination)
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            SorcererStreetBattleContext Previous = new SorcererStreetBattleContext(Context);
            CreatureCard Creature = Destination.DefendingCreature;
            int OwnerIndex = Map.ListPlayer.IndexOf(Destination.PlayerOwner);
            try
            {
                Context.SetMapEffectTarget(Map, Creature, OwnerIndex, Destination, Creature, OwnerIndex);
                Context.PreviousTerrain = Source;
                Context.ActivateSkill(Creature.GetAvailableActivation("Sorcerer Street On Move"));
            }
            finally
            {
                Context.RestoreActivation(Previous);
            }
        }

        public static void UpdateLifetime(Player ActivePlayer, string LifetimeType)
        {
            if (ActivePlayer.Enchant != null && !UpdateLifetime(ActivePlayer.Enchant, LifetimeType))
            {
                ActivePlayer.Enchant = null;
                ActivePlayer.ClearAbilities();
            }
        }

        public static void UpdateCreaturesLifetime(List<TerrainSorcererStreet> ListSummonedCreature, string LifetimeType)
        {
            foreach (TerrainSorcererStreet Terrain in ListSummonedCreature)
            {
                CreatureCard Creature = Terrain.DefendingCreature;
                if (Creature == null || Creature.Enchant == null)
                {
                    continue;
                }
                if (!UpdateLifetime(Creature.Enchant, LifetimeType))
                {
                    Creature.Enchant = null;
                    Creature.ClearAbilities();
                }
            }
        }

        private static bool UpdateLifetime(Enchant Enchant, string LifetimeType)
        {
            bool HasEffects = false;
            foreach (BaseSkillActivation Activation in Enchant.Skill.CurrentSkillLevel.ListActivation)
            {
                for (int E = Activation.ListEffect.Count - 1; E >= 0; --E)
                {
                    BaseEffect Effect = Activation.ListEffect[E];
                    bool Expired = false;
                    foreach (BaseEffectLifetime Lifetime in Effect.Lifetime)
                    {
                        if (Lifetime.LifetimeType != LifetimeType)
                        {
                            continue;
                        }
                        --Lifetime.Lifetime;
                        Effect.ResetState();
                        if (Lifetime.Lifetime <= 0)
                        {
                            Expired = true;
                        }
                    }
                    if (Expired)
                    {
                        Activation.ListEffect.RemoveAt(E);
                        Activation.ListEffectTarget.RemoveAt(E);
                        Activation.ListEffectTargetReal.RemoveAt(E);
                    }
                    else
                    {
                        HasEffects = true;
                    }
                }
            }
            return HasEffects;
        }

        public static Enchant CreateEnchant(ManualSkill ActiveSkill)
        {
            BaseAutomaticSkill NewEnchant = new BaseAutomaticSkill();

            NewEnchant.CurrentLevel = 1;
            NewEnchant.Name = ActiveSkill.Name;

            BaseSkillLevel DefaultSkillLevel = new BaseSkillLevel();
            NewEnchant.ListSkillLevel.Add(DefaultSkillLevel);
            BaseSkillActivation DefaultActivation = new BaseSkillActivation();
            DefaultSkillLevel.ListActivation.Add(DefaultActivation);

            DefaultActivation.ListRequirement.Add(new SorcererStreetEnchantPhaseRequirement());
            foreach (BaseEffect Effect in ActiveSkill.ListEffect)
            {
                BaseEffect NewEffect = Effect.Copy();
                foreach (BaseEffectLifetime Lifetime in NewEffect.Lifetime)
                {
                    Lifetime.Lifetime = Lifetime.LifetimeTypeValue;
                }
                DefaultActivation.ListEffect.Add(NewEffect);
                DefaultActivation.ListEffectTarget.Add(new List<string>() { EffectActivationExecuteOnly.Name });
                DefaultActivation.ListEffectTargetReal.Add(new List<AutomaticSkillTargetType>() { new EffectActivationExecuteOnly() });
            }

            return new Enchant(NewEnchant);
        }

        public static Enchant CreatePassiveEnchant(string EnchantName, BaseEffect EffectToUse, Texture2D sprIcon = null)
        {
            BaseAutomaticSkill NewEnchant = new BaseAutomaticSkill();

            NewEnchant.CurrentLevel = 1;
            NewEnchant.Name = EnchantName;

            BaseSkillLevel DefaultSkillLevel = new BaseSkillLevel();
            NewEnchant.ListSkillLevel.Add(DefaultSkillLevel);
            BaseSkillActivation DefaultActivation = new BaseSkillActivation();
            DefaultSkillLevel.ListActivation.Add(DefaultActivation);

            DefaultActivation.ListRequirement.Add(new SorcererStreetOnCreateRequirement());
            DefaultActivation.ListEffect.Add(EffectToUse);

            DefaultActivation.ListEffectTarget.Add(new List<string>() { EffectActivationExecuteOnly.Name });
            DefaultActivation.ListEffectTargetReal.Add(new List<AutomaticSkillTargetType>() { new EffectActivationExecuteOnly() });

            return new Enchant(NewEnchant, sprIcon);
        }

        public static Enchant CreatePassiveEnchant(string EnchantName, List<BaseEffect> ListEffectToUse, Texture2D sprIcon = null)
        {
            BaseAutomaticSkill NewEnchant = new BaseAutomaticSkill();

            NewEnchant.CurrentLevel = 1;
            NewEnchant.Name = EnchantName;

            BaseSkillLevel DefaultSkillLevel = new BaseSkillLevel();
            NewEnchant.ListSkillLevel.Add(DefaultSkillLevel);
            BaseSkillActivation DefaultActivation = new BaseSkillActivation();
            DefaultSkillLevel.ListActivation.Add(DefaultActivation);

            DefaultActivation.ListRequirement.Add(new SorcererStreetOnCreateRequirement());
            foreach (BaseEffect Effect in ListEffectToUse)
            {
                BaseEffect NewEffect = Effect.Copy();
                foreach (BaseEffectLifetime Lifetime in NewEffect.Lifetime)
                {
                    Lifetime.Lifetime = Lifetime.LifetimeTypeValue;
                }
                DefaultActivation.ListEffect.Add(NewEffect);
                DefaultActivation.ListEffectTarget.Add(new List<string>() { EffectActivationExecuteOnly.Name });
                DefaultActivation.ListEffectTargetReal.Add(new List<AutomaticSkillTargetType>() { new EffectActivationExecuteOnly() });
            }

            return new Enchant(NewEnchant, sprIcon);
        }

        public static Enchant CreateEnchant(string EnchantName, BaseSkillRequirement Requirement, List<BaseEffect> ListEffect, Texture2D sprIcon = null)
        {
            BaseAutomaticSkill NewEnchant = new BaseAutomaticSkill();

            NewEnchant.CurrentLevel = 1;
            NewEnchant.Name = EnchantName;

            BaseSkillLevel DefaultSkillLevel = new BaseSkillLevel();
            NewEnchant.ListSkillLevel.Add(DefaultSkillLevel);
            BaseSkillActivation DefaultActivation = new BaseSkillActivation();
            DefaultSkillLevel.ListActivation.Add(DefaultActivation);

            DefaultActivation.ListRequirement.Add(Requirement);
            foreach (BaseEffect Effect in ListEffect)
            {
                BaseEffect NewEffect = Effect.Copy();
                foreach (BaseEffectLifetime Lifetime in NewEffect.Lifetime)
                {
                    Lifetime.Lifetime = Lifetime.LifetimeTypeValue;
                }
                DefaultActivation.ListEffect.Add(NewEffect);
                DefaultActivation.ListEffectTarget.Add(new List<string>() { EffectActivationExecuteOnly.Name });
                DefaultActivation.ListEffectTargetReal.Add(new List<AutomaticSkillTargetType>() { new EffectActivationExecuteOnly() });
            }

            return new Enchant(NewEnchant, sprIcon);
        }

        public static Enchant CreateEnchant(string EnchantName, BaseSkillRequirement Requirement, BaseEffect EffectToUse, Texture2D sprIcon = null)
        {
            BaseAutomaticSkill NewEnchant = new BaseAutomaticSkill();

            NewEnchant.CurrentLevel = 1;
            NewEnchant.Name = EnchantName;

            BaseSkillLevel DefaultSkillLevel = new BaseSkillLevel();
            NewEnchant.ListSkillLevel.Add(DefaultSkillLevel);
            BaseSkillActivation DefaultActivation = new BaseSkillActivation();
            DefaultSkillLevel.ListActivation.Add(DefaultActivation);

            DefaultActivation.ListRequirement.Add(Requirement);
            DefaultActivation.ListEffect.Add(EffectToUse);

            DefaultActivation.ListEffectTarget.Add(new List<string>() { EffectActivationExecuteOnly.Name });
            DefaultActivation.ListEffectTargetReal.Add(new List<AutomaticSkillTargetType>() { new EffectActivationExecuteOnly() });

            return new Enchant(NewEnchant, sprIcon);
        }
    }

    public sealed class SorcererStreetOnCreateRequirement : SorcererStreetRequirement
    {
        public const string Name = "Sorcerer Street On Load";
        public SorcererStreetOnCreateRequirement()
            : this(null)
        {
        }

        public SorcererStreetOnCreateRequirement(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetOnCreateRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }

    public sealed class SorcererStreetEnchantPhaseRequirement : SorcererStreetRequirement
    {
        public SorcererStreetEnchantPhaseRequirement()
            : this(null)
        {
        }

        public SorcererStreetEnchantPhaseRequirement(SorcererStreetBattleParams Params)
            : base(BattleAttackRules.EnchantModifierRequirement, Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetEnchantPhaseRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }

    public sealed class SorcererStreetBeforeBattleStartRequirement : SorcererStreetRequirement
    {
        public SorcererStreetBeforeBattleStartRequirement()
            : this(null)
        {
        }

        public SorcererStreetBeforeBattleStartRequirement(SorcererStreetBattleParams Params)
            : base(BattleAttackRules.BeforeBattleStartRequirement, Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetBeforeBattleStartRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
