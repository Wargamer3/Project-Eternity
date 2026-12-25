using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class Enchant
    {
        public BaseAutomaticSkill Skill;
        public Player SourcePlayer;
        public string SourceName;//Card or shrine event that placed the enchantment
        public string SourceDescription;
        public Texture2D sprIcon;
        public UnitMap3D Unit3DSprite;

        public Enchant(BaseAutomaticSkill Skill)
        {
            this.Skill = Skill;
            SourceName = Skill.Name;
            SourceDescription = string.Empty;
        }

        public Enchant(BaseAutomaticSkill Skill, Texture2D sprIcon)
        {
            this.Skill = Skill;
            SourceName = Skill.Name;
            SourceDescription = string.Empty;
            this.sprIcon = sprIcon;
            if (sprIcon == null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            Unit3DSprite = new UnitMap3D(GameScreen.GraphicsDevice, GameScreen.ContentFallback.Load<Effect>("Shaders/Billboard 3D"), sprIcon, 1, 0f);
            Unit3DSprite.SetScale(new Microsoft.Xna.Framework.Vector2(16, 16));
        }

        public Enchant(BinaryReader BR, SorcererStreetMap Map)
            : this(LoadSkill(BR, Map.SorcererStreetParams), LoadIcon(BR, Map.Content))
        {
            int SourcePlayerIndex = BR.ReadInt32();
            if (SourcePlayerIndex >= 0)
            {
                SourcePlayer = Map.ListPlayer[SourcePlayerIndex];
            }

            SourceName = BR.ReadString();
            SourceDescription = BR.ReadString();
        }

        public Enchant Copy()
        {
            Enchant NewEnchant = new Enchant(new BaseAutomaticSkill(Skill), sprIcon);
            NewEnchant.SourcePlayer = SourcePlayer;
            NewEnchant.SourceName = SourceName;
            NewEnchant.SourceDescription = SourceDescription;
            return NewEnchant;
        }

        private static BaseAutomaticSkill LoadSkill(BinaryReader BR, SorcererStreetBattleParams Params)
        {
            string SkillName = BR.ReadString();
            BaseAutomaticSkill LoadedSkill = new BaseAutomaticSkill(BR, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget);
            LoadedSkill.Name = SkillName;
            foreach (BaseEffectLifetime LoadedLifetime in GetSkillLifetimes(LoadedSkill))
            {
                LoadedLifetime.Lifetime = BR.ReadInt32();
            }

            return LoadedSkill;
        }

        private static Texture2D LoadIcon(BinaryReader BR, ContentManager Content)
        {
            string IconPath = BR.ReadString();
            if (IconPath.Length == 0)
            {
                return null;
            }

            return Content.Load<Texture2D>(IconPath);
        }

        public List<BaseEffectLifetime> GetLifetimes()
        {
            return GetSkillLifetimes(Skill);
        }

        public bool HasTurnLimit()
        {
            foreach (BaseEffectLifetime EnchantLifetime in GetLifetimes())
            {
                if (EnchantLifetime.LifetimeType.StartsWith(SkillEffect.LifetimeTypeTurns))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetRemainingTurns()
        {
            int RemainingTurns = 0;
            foreach (BaseEffectLifetime EnchantLifetime in GetLifetimes())
            {
                if (EnchantLifetime.LifetimeType.StartsWith(SkillEffect.LifetimeTypeTurns))
                {
                    RemainingTurns = Math.Max(RemainingTurns, EnchantLifetime.Lifetime);
                }
            }

            return RemainingTurns;
        }

        private static List<BaseEffectLifetime> GetSkillLifetimes(BaseAutomaticSkill EnchantSkill)
        {
            List<BaseEffectLifetime> ListLifetime = new List<BaseEffectLifetime>();
            foreach (BaseSkillActivation Activation in EnchantSkill.CurrentSkillLevel.ListActivation)
            {
                foreach (BaseEffect EnchantEffect in Activation.ListEffect)
                {
                    ListLifetime.AddRange(EnchantEffect.Lifetime);
                }
            }

            return ListLifetime;
        }

        public void Save(BinaryWriter BW, SorcererStreetMap Map)
        {
            BW.Write(Skill.Name);
            Skill.Save(BW);
            foreach (BaseEffectLifetime RemainingLifetime in GetLifetimes())
            {
                BW.Write(RemainingLifetime.Lifetime);
            }

            if (sprIcon != null)
            {
                BW.Write(sprIcon.Name);
            }
            else
            {
                BW.Write(string.Empty);
            }

            BW.Write(Map.ListPlayer.IndexOf(SourcePlayer));
            BW.Write(SourceName);
            BW.Write(SourceDescription);
        }
    }

    public static class EnchantHelper
    {
        public const string RemoveEnchantEffectName = "Sorcerer Street Remove Enchant";
        public const string RecycleToBookEffectName = "Sorcerer Street Recycle To Book";
        public const string NextMoveLifetimeType = "Next Move";

        public static bool RemovesEnchantments(ManualSkill Spell)
        {
            if (Spell == null)
            {
                return false;
            }

            bool HasRemoveEnchant = false;
            foreach (BaseEffect SpellEffect in Spell.ListEffect)
            {
                if (SpellEffect.EffectTypeName == RemoveEnchantEffectName)
                {
                    HasRemoveEnchant = true;
                }
                else if (SpellEffect.EffectTypeName != RecycleToBookEffectName)
                {
                    return false;
                }
            }
            return HasRemoveEnchant;
        }

        public static bool NeutralizesSpell(Player TargetPlayer, ManualSkill Spell)
        {
            if (TargetPlayer.Enchant == null || RemovesEnchantments(Spell))
            {
                return false;
            }

            return TargetPlayer.GetCurrentAbilities(EffectActivationPhases.Enchant).NeutralizeNextSpell;
        }

        public static CreatureCard GetCreatureEnchantTarget(SorcererStreetBattleContext Context, bool SelfAtCreaturePhase = false, bool DefenderInBattle = false)
        {
            if (Context.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                return Context.SelfCreature.Creature;
            }
            if (DefenderInBattle)
            {
                return Context.DefenderCreature.Creature;
            }
            if (SelfAtCreaturePhase && Context.ActiveSkillActivation != null)
            {
                foreach (BaseSkillRequirement Requirement in Context.ActiveSkillActivation.ListRequirement)
                {
                    if (Requirement.SkillRequirementName == ActionPanelBattleCreatureModifierPhase.RequirementName)
                    {
                        return Context.SelfCreature.Creature;
                    }
                }
            }
            return Context.OpponentCreature.Creature;
        }

        public static void ActivateOnTerrain(SorcererStreetMap Map, SorcererStreetBattleContext Context, ManualSkill Spell, TerrainSorcererStreet Terrain, int PlayerIndex,
            SpellActivationContext SpellContext = null)
        {
            if (Terrain.DefendingCreature != null)
            {
                ActivateEnchantOnCreature(Map, Context, Spell, PlayerIndex, Terrain.DefendingCreature, SpellContext);
            }
            else
            {
                Player EffectPlayer = Map.GlobalPlayerContext.ActivePlayer;
                int EffectPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
                for (int E = Spell.ListEffect.Count - 1; E >= 0; --E)
                {
                    Map.GlobalPlayerContext.SetPlayer(EffectPlayerIndex, EffectPlayer);
                    Context.SetMapEffectTarget(Map, null, PlayerIndex, Terrain, null, PlayerIndex);
                    Context.SpellContext = SpellContext;
                    Spell.ListEffect[E].Copy().ExecuteEffect();
                }
            }
        }

        public static List<TerrainSorcererStreet> GetEnchantedLands(SorcererStreetMap Map)
        {
            List<TerrainSorcererStreet> ListEnchantedLand = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet BoardSquare in Map.GetBoardSquares())
            {
                if (BoardSquare.Enchant != null)
                {
                    ListEnchantedLand.Add(BoardSquare);
                }
            }

            return ListEnchantedLand;
        }

        public static void EnchantLandUnderPlayer(SorcererStreetMap Map, SorcererStreetBattleContext Context, Player SpellUser, Enchant LandEnchant)
        {
            TerrainSorcererStreet EnchantedLand = Map.GetTerrain(SpellUser.GamePiece.Position);
            EnchantedLand.Enchant = LandEnchant;
            StartEnchantLifetimes(LandEnchant, Map.ListPlayer.IndexOf(SpellUser));
            if (EnchantedLand.DefendingCreature != null && EnchantedLand.DefendingCreature.Enchant != null)
            {
                //A creature and its land share one enchantment, a new one replaces the other.
                EnchantedLand.DefendingCreature.Enchant = null;
                ActivateOnCreatures(Map, Context, Map.ListSummonedCreature);
            }
        }

        /// <summary>
        /// A land enchantment with a turn limit takes effect when its turns run out, any other one when a player stops on the land.
        /// </summary>
        public static bool WaitsForVisitor(Enchant LandEnchant)
        {
            return LandEnchant != null && !LandEnchant.HasTurnLimit();
        }

        public static void ActivateLandEnchant(SorcererStreetMap Map, TerrainSorcererStreet EnchantedLand, int StoppingPlayerIndex)
        {
            Player StoppingPlayer = Map.ListPlayer[StoppingPlayerIndex];
            Enchant LandEnchant = EnchantedLand.Enchant;
            EnchantedLand.Enchant = null;
            List<int> ListGoldBefore = new List<int>();
            foreach (Player BoardPlayer in Map.ListPlayer)
            {
                ListGoldBefore.Add(BoardPlayer.Gold);
            }

            foreach (BaseSkillActivation LandActivation in LandEnchant.Skill.CurrentSkillLevel.ListActivation)
            {
                foreach (BaseEffect LandEffect in LandActivation.ListEffect)
                {
                    Map.GlobalPlayerContext.SetPlayer(StoppingPlayerIndex, StoppingPlayer);
                    Map.GlobalSorcererStreetBattleContext.SetMapEffectTarget(Map, null, StoppingPlayerIndex, EnchantedLand, null, StoppingPlayerIndex);
                    Map.GlobalSorcererStreetBattleContext.SpellContext = new SpellActivationContext(StoppingPlayer);
                    LandEffect.Copy().ExecuteEffect();
                }
            }

            string EnchantMessage = "This land's enchantment takes effect";
            for (int P = 0; P < Map.ListPlayer.Count; ++P)
            {
                Player AffectedPlayer = Map.ListPlayer[P];
                int GoldChange = AffectedPlayer.Gold - ListGoldBefore[P];
                if (GoldChange == 0)
                {
                    continue;
                }

                EnchantMessage += "\n";
                if (AffectedPlayer != StoppingPlayer)
                {
                    EnchantMessage += AffectedPlayer.Name + ": ";
                }

                if (GoldChange > 0)
                {
                    EnchantMessage += "Acquired " + GoldChange + "G";
                }
                else
                {
                    EnchantMessage += "Lost " + -GoldChange + "G";
                }
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, StoppingPlayerIndex, EnchantMessage, null));
        }

        public static void ActivateEnchantOnCreature(SorcererStreetMap Map, SorcererStreetBattleContext GlobalContext, ManualSkill Spell, int PlayerIndex, CreatureCard SelfCreature,
            SpellActivationContext SpellContext = null)
        {
            Player EffectPlayer = Map.GlobalPlayerContext.ActivePlayer;
            int EffectPlayerIndex = Map.GlobalPlayerContext.ActivePlayerIndex;
            TerrainSorcererStreet CreatureTerritory = Map.GetTerrain(SelfCreature.GamePiece.Position);
            Enchant PreviousEnchant = SelfCreature.Enchant;
            Enchant PreviousLandEnchant = CreatureTerritory.Enchant;
            GlobalContext.SetMapEffectTarget(Map, SelfCreature, PlayerIndex, CreatureTerritory, SelfCreature, PlayerIndex);
            GlobalContext.SpellContext = SpellContext;
            Map.SorcererStreetParams.GlobalSpellContext = SpellContext;

            if (Spell.CanActivateEffectsOnTarget(SelfCreature.Effects))
            {
                for (int E = Spell.ListEffect.Count - 1; E >= 0; --E)
                {
                    Map.GlobalPlayerContext.SetPlayer(EffectPlayerIndex, EffectPlayer);
                    GlobalContext.SetMapEffectTarget(Map, SelfCreature, PlayerIndex, CreatureTerritory, SelfCreature, PlayerIndex);
                    GlobalContext.SpellContext = SpellContext;
                    Map.SorcererStreetParams.GlobalSpellContext = SpellContext;
                    BaseEffect ActiveEffect = Spell.ListEffect[E].Copy();

                    ActiveEffect.ExecuteEffect();
                }

                //A creature and its land share one enchantment, a new one replaces the other.
                if (CreatureTerritory.Enchant != null && CreatureTerritory.Enchant != PreviousLandEnchant)
                {
                    SelfCreature.Enchant = null;
                }
                else if (SelfCreature.Enchant != PreviousEnchant || RemovesEnchantments(Spell))
                {
                    CreatureTerritory.Enchant = null;
                }

                GlobalContext.SetMapEffectTarget(Map, SelfCreature, PlayerIndex, CreatureTerritory, SelfCreature, PlayerIndex);
                GlobalContext.SpellContext = SpellContext;
                if (GlobalContext.ActiveTerrain.DefendingCreature == SelfCreature && SelfCreature.Enchant != PreviousEnchant)
                {
                    if (SelfCreature.Enchant != null)
                    {
                        StartEnchantLifetimes(SelfCreature.Enchant, PlayerIndex);
                    }

                    ReapplyCreatureAbilities(GlobalContext, GlobalContext.SelfCreature);
                }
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
            SpellActivationContext SpellContext = null)
        {

            ApplySpellOnPlayer(Map, GlobalContext, Spell, PlayerIndex, SelfCreature, SpellContext);

        }

        private static void ApplySpellOnPlayer(SorcererStreetMap Map, SorcererStreetBattleContext GlobalContext, ManualSkill Spell, int PlayerIndex, CreatureCard SelfCreature,
            SpellActivationContext SpellContext)
        {
            Player ActivePlayer = Map.ListPlayer[PlayerIndex];
            Map.GlobalPlayerContext.SetPlayer(PlayerIndex, ActivePlayer);

            if (NeutralizesSpell(ActivePlayer, Spell))
            {
                ActivePlayer.Enchant = null;
                ActivePlayer.ClearAbilities();
                return;
            }

            Enchant PreviousEnchant = ActivePlayer.Enchant;
            TerrainSorcererStreet TargetTerritory = null;
            if (SpellContext != null)
            {
                TargetTerritory = SpellContext.Terrain;
            }
            if (TargetTerritory != null)
            {
                SelfCreature = TargetTerritory.DefendingCreature;
            }
            GlobalContext.SetMapEffectTarget(Map, SelfCreature, PlayerIndex, TargetTerritory, SelfCreature, PlayerIndex);
            GlobalContext.SpellContext = SpellContext;
            Map.SorcererStreetParams.GlobalSpellContext = SpellContext;

            bool IsValid = Spell.CanActivateEffectsOnTarget(ActivePlayer.Effects);

            if (!IsValid)
            {
                return;
            }

            for (int E = Spell.ListEffect.Count - 1; E >= 0; --E)
            {
                Map.GlobalPlayerContext.SetPlayer(PlayerIndex, ActivePlayer);
                GlobalContext.SetMapEffectTarget(Map, SelfCreature, PlayerIndex, TargetTerritory, SelfCreature, PlayerIndex);
                GlobalContext.SpellContext = SpellContext;
                Map.SorcererStreetParams.GlobalSpellContext = SpellContext;
                BaseEffect ActiveEffect = Spell.ListEffect[E].Copy();

                ActiveEffect.ExecuteEffect();
            }

            if (ActivePlayer.Enchant != PreviousEnchant)
            {
                if (ActivePlayer.Enchant != null)
                {
                    ActivePlayer.Enchant.SourceName = SpellContext.CastingCard.Name;
                    ActivePlayer.Enchant.SourceDescription = SpellContext.CastingCard.Description;
                    StartEnchantLifetimes(ActivePlayer.Enchant, PlayerIndex);
                }

                ReapplyPlayerEnchant(Map, ActivePlayer);
            }
        }

        /// <summary>
        /// Enchants the creature of a land without casting a spell on it.
        /// </summary>
        public static void EnchantCreature(SorcererStreetMap Map, TerrainSorcererStreet Territory, Enchant NewEnchant)
        {
            CreatureCard EnchantedCreature = Territory.DefendingCreature;
            int CreatureOwnerIndex = Map.ListPlayer.IndexOf(Territory.PlayerOwner);
            EnchantedCreature.Enchant = NewEnchant;
            Territory.Enchant = null;
            StartEnchantLifetimes(NewEnchant, CreatureOwnerIndex);
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            Context.SetMapEffectTarget(Map, EnchantedCreature, CreatureOwnerIndex, Territory, EnchantedCreature, CreatureOwnerIndex);
            ReapplyCreatureAbilities(Context, Context.SelfCreature);
        }

        /// <summary>
        /// The new enchantment of the board replaces the one it already has.
        /// </summary>
        public static void EnchantWorld(SorcererStreetMap Map, SpellActivationContext SpellContext, string EnchantName, GlobalCreatureAbilities WorldAbilities, Enchant BattleEnchant)
        {
            int SpellUserIndex = Map.ListPlayer.IndexOf(SpellContext.SpellUser);
            Map.ActiveWorldEnchant = new WorldEnchant(EnchantName, SpellContext.CastingCard, SpellUserIndex, WorldAbilities, BattleEnchant);
            string EnchantMessage = "The world gained " + EnchantName + ".\n(" + SpellContext.CastingCard.Name + ")";
            SpellContext.FollowUp.EndMessage = new ActionPanelSystemMessage(Map, SpellUserIndex, EnchantMessage, null);
        }

        public static void StartEnchantLifetimes(Enchant StartedEnchant, int EnchantOwnerIndex)
        {
            foreach (BaseEffectLifetime ActiveLifetime in StartedEnchant.GetLifetimes())
            {
                if (ActiveLifetime.LifetimeType == SkillEffect.LifetimeTypeTurns)
                {
                    ActiveLifetime.LifetimeType = SkillEffect.LifetimeTypeTurns + EnchantOwnerIndex;
                }

                ActiveLifetime.Lifetime = ActiveLifetime.LifetimeTypeValue;
            }
        }

        public static void StartNextMoveLifetimes(Player MovingPlayer, int MovingPlayerIndex)
        {
            if (MovingPlayer.Enchant == null)
            {
                return;
            }

            foreach (BaseEffectLifetime ActiveLifetime in MovingPlayer.Enchant.GetLifetimes())
            {
                if (ActiveLifetime.LifetimeType == NextMoveLifetimeType)
                {
                    ActiveLifetime.LifetimeType = SkillEffect.LifetimeTypeTurns + MovingPlayerIndex;
                }
            }
        }

        public static void ReapplyPlayerEnchant(SorcererStreetMap Map, Player ActivePlayer)
        {
            ActivePlayer.ClearAbilities();
            int Index = Map.ListPlayer.IndexOf(ActivePlayer);
            Map.GlobalSorcererStreetBattleContext.SetMapEffectTarget(Map, null, Index, null, null, Index);
            Map.GlobalPlayerContext.SetPlayer(Index, ActivePlayer);
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            ActivateOnPlayer(Context, ActivePlayer, Context.SelfCreature, Context.OpponentCreature);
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
            Context.SelfCreature = CreatureToRefresh;
            Context.OpponentCreature = CreatureToRefresh;
            Context.EffectActivationPhase = EffectActivationPhases.None;
            CreatureToRefresh.Creature.ClearOnLoadAbilities();
            Context.SkillActivation.ActivateSkill(CreatureToRefresh.Creature.GetAvailableActivation("Sorcerer Street On Load"));
            CreatureToRefresh.Creature.ClearAbilities();
            Context.EffectActivationPhase = EffectActivationPhases.Enchant;
            CardAbilities Abilities = CreatureToRefresh.Creature.GetCurrentAbilities(EffectActivationPhases.Enchant);
            Abilities.EffectLimit = false;
            if (CreatureToRefresh.Creature.Enchant != null && CreatureToRefresh.Creature.Enchant.Skill != null)
            {
                Enchant CreatureEnchant = CreatureToRefresh.Creature.Enchant;
                Context.SkillActivation.ActivateCreatureEnchant(CreatureEnchant, SorcererStreetOnCreateRequirement.Name, true);
                Context.SkillActivation.ActivateCreatureEnchant(CreatureEnchant, SorcererStreetEnchantPhaseRequirement.Name, true);
            }
            if (CreatureToRefresh.Creature.IsParalyzed(EffectActivationPhases.Enchant))
            {
                Abilities.LandLevelLock = false;
                Abilities.LandLevelDowngradeLock = false;
            }
        }

        public static void ActivateOnCreatures(SorcererStreetMap Map, SorcererStreetBattleContext Context, List<TerrainSorcererStreet> ListSummonedCreature)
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

        public static void CountDownTurnLifetimes(SorcererStreetMap Map, int EndingTurnPlayerIndex)
        {
            string TurnLifetime = SkillEffect.LifetimeTypeTurns + EndingTurnPlayerIndex;
            foreach (TerrainSorcererStreet CreatureTerritory in Map.ListSummonedCreature)
            {
                if (CreatureTerritory.DefendingCreature != null && CreatureTerritory.DefendingCreature.Enchant != null)
                {
                    CountDownLifetimes(CreatureTerritory.DefendingCreature.Enchant, TurnLifetime);
                }
            }

            foreach (Player EnchantedPlayer in Map.ListPlayer)
            {
                if (EnchantedPlayer.Enchant != null)
                {
                    CountDownLifetimes(EnchantedPlayer.Enchant, TurnLifetime);
                }
            }

            if (Map.ActiveWorldEnchant != null && Map.ActiveWorldEnchant.SourcePlayerIndex == EndingTurnPlayerIndex)
            {
                --Map.ActiveWorldEnchant.RemainingRounds;
            }

            foreach (TerrainSorcererStreet EnchantedLand in GetEnchantedLands(Map))
            {
                CountDownLifetimes(EnchantedLand.Enchant, TurnLifetime);
                if (EnchantedLand.Enchant.HasTurnLimit() && EnchantedLand.Enchant.GetRemainingTurns() == 0)
                {
                    ActivateLandEnchant(Map, EnchantedLand, EndingTurnPlayerIndex);
                }
            }
        }

        public static void CountDownLifetimes(Enchant ActiveEnchant, string LifetimeType)
        {
            foreach (BaseEffectLifetime ActiveLifetime in ActiveEnchant.GetLifetimes())
            {
                if (ActiveLifetime.LifetimeType == LifetimeType)
                {
                    --ActiveLifetime.Lifetime;
                }
            }
        }

        public static void EndExpiredWorldEnchant(SorcererStreetMap Map, int StartingTurnPlayerIndex)
        {
            if (Map.ActiveWorldEnchant != null && Map.ActiveWorldEnchant.SourcePlayerIndex == StartingTurnPlayerIndex && Map.ActiveWorldEnchant.RemainingRounds <= 0)
            {
                Map.ActiveWorldEnchant = null;
            }
        }

        public static void EndExpiredPlayerEnchant(Player EnchantedPlayer, string LifetimeType)
        {
            if (EnchantedPlayer.Enchant != null && !KeepUnexpiredEffects(EnchantedPlayer.Enchant, LifetimeType))
            {
                EnchantedPlayer.Enchant = null;
                EnchantedPlayer.ClearAbilities();
            }
        }

        public static void EndExpiredCreatureEnchants(List<TerrainSorcererStreet> ListSummonedCreature, string LifetimeType)
        {
            foreach (TerrainSorcererStreet Terrain in ListSummonedCreature)
            {
                CreatureCard Creature = Terrain.DefendingCreature;
                if (Creature == null || Creature.Enchant == null)
                {
                    continue;
                }

                if (!KeepUnexpiredEffects(Creature.Enchant, LifetimeType))
                {
                    Creature.Enchant = null;
                    Creature.ClearAbilities();
                }
            }
        }

        private static bool KeepUnexpiredEffects(Enchant ActiveEnchant, string LifetimeType)
        {
            bool HasEffects = false;
            foreach (BaseSkillActivation Activation in ActiveEnchant.Skill.CurrentSkillLevel.ListActivation)
            {
                for (int E = Activation.ListEffect.Count - 1; E >= 0; --E)
                {
                    BaseEffect EnchantEffect = Activation.ListEffect[E];
                    bool Expired = false;
                    foreach (BaseEffectLifetime ActiveLifetime in EnchantEffect.Lifetime)
                    {
                        if (ActiveLifetime.LifetimeType != LifetimeType)
                        {
                            continue;
                        }

                        EnchantEffect.ResetState();
                        if (ActiveLifetime.Lifetime <= 0)
                        {
                            Expired = true;
                        }
                    }

                    if (Expired)
                    {
                        Activation.ListEffect.RemoveAt(E);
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
            DefaultActivation.Target = new EffectActivationExecuteOnly();

            DefaultActivation.ListRequirement.Add(new SorcererStreetEnchantPhaseRequirement());
            foreach (BaseEffect SourceEffect in ActiveSkill.ListEffect)
            {
                BaseEffect NewEffect = SourceEffect.Copy();
                foreach (BaseEffectLifetime Lifetime in NewEffect.Lifetime)
                {
                    Lifetime.Lifetime = Lifetime.LifetimeTypeValue;
                }
                DefaultActivation.ListEffect.Add(NewEffect);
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
            DefaultActivation.Target = new EffectActivationExecuteOnly();

            DefaultActivation.ListRequirement.Add(new SorcererStreetOnCreateRequirement());
            DefaultActivation.ListEffect.Add(EffectToUse);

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
            DefaultActivation.Target = new EffectActivationExecuteOnly();

            DefaultActivation.ListRequirement.Add(new SorcererStreetOnCreateRequirement());
            foreach (BaseEffect SourceEffect in ListEffectToUse)
            {
                BaseEffect NewEffect = SourceEffect.Copy();
                foreach (BaseEffectLifetime Lifetime in NewEffect.Lifetime)
                {
                    Lifetime.Lifetime = Lifetime.LifetimeTypeValue;
                }
                DefaultActivation.ListEffect.Add(NewEffect);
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
            DefaultActivation.Target = new EffectActivationExecuteOnly();

            DefaultActivation.ListRequirement.Add(Requirement);
            foreach (BaseEffect SourceEffect in ListEffect)
            {
                BaseEffect NewEffect = SourceEffect.Copy();
                foreach (BaseEffectLifetime Lifetime in NewEffect.Lifetime)
                {
                    Lifetime.Lifetime = Lifetime.LifetimeTypeValue;
                }
                DefaultActivation.ListEffect.Add(NewEffect);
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
            DefaultActivation.Target = new EffectActivationExecuteOnly();

            DefaultActivation.ListRequirement.Add(Requirement);
            DefaultActivation.ListEffect.Add(EffectToUse);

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
        public const string Name = "Sorcerer Street Enchant Phase";

        public SorcererStreetEnchantPhaseRequirement()
            : this(null)
        {
        }

        public SorcererStreetEnchantPhaseRequirement(SorcererStreetBattleParams Params)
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
            : base(ActionPanelBattleProtectionPhase.RequirementName, Params)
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
