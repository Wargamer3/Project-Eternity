using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetElementRequirement : SorcererStreetRequirement
    {

        public enum Targets { Self, Opponent, Land }

        public enum ElementChoices { DifferentFromOpponent, Neutral, Fire, Water, Earth, Air, DifferentFromTerritory }

        private Targets _Target;

        public ElementChoices[] ArrayRequiredElement;

        public SorcererStreetElementRequirement()
            : this(null)
        {
        }

        public SorcererStreetElementRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Element", Params)
        {
            _Target = Targets.Self;
            ArrayRequiredElement = new ElementChoices[0];
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)ArrayRequiredElement.Length);
            for (int A = 0; A < ArrayRequiredElement.Length; ++A)
            {
                BW.Write((byte)ArrayRequiredElement[A]);
            }
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            int ArrayAffinityLength = BR.ReadByte();
            ArrayRequiredElement = new ElementChoices[ArrayAffinityLength];
            for (int A = 0; A < ArrayAffinityLength; ++A)
            {
                ArrayRequiredElement[A] = (ElementChoices)BR.ReadByte();
            }
        }

        public override bool CanActivatePassive()
        {
            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            TerrainSorcererStreet Territory = BattleContext.ActiveTerrain;
            if (_Target == Targets.Land)
            {
                return Territory != null && IsRequiredTerritoryElement(BattleContext.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex]);
            }

            BattleCreatureInfo TargetCreature = BattleContext.SelfCreature;
            BattleCreatureInfo OpposingCreature = BattleContext.OpponentCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = BattleContext.OpponentCreature;
                OpposingCreature = BattleContext.SelfCreature;
            }

            if (TargetCreature.Creature == null)
            {
                return false;
            }

            ElementalAffinity[] ArrayTargetAffinity = TargetCreature.Creature.GetCurrentAbilities(BattleContext.EffectActivationPhase).ArrayElementAffinity;
            foreach (ElementChoices RequiredElement in ArrayRequiredElement)
            {
                switch (RequiredElement)
                {
                    case ElementChoices.DifferentFromOpponent:
                        CreatureCard ComparisonCreature = GetComparisonCreature(BattleContext, OpposingCreature);
                        if (ComparisonCreature != null)
                        {
                            ElementalAffinity[] ArrayComparisonAffinity = ComparisonCreature.GetCurrentAbilities(BattleContext.EffectActivationPhase).ArrayElementAffinity;

                            foreach (ElementalAffinity TargetAffinity in ArrayTargetAffinity)
                            {
                                if (Array.IndexOf(ArrayComparisonAffinity, TargetAffinity) < 0)
                                {
                                    return true;
                                }
                            }
                        }
                        break;

                    case ElementChoices.DifferentFromTerritory:
                        return Territory != null && !HasTerritoryAffinity(ArrayTargetAffinity, BattleContext.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex]);

                    case ElementChoices.Neutral:
                    case ElementChoices.Fire:
                    case ElementChoices.Water:
                    case ElementChoices.Earth:
                    case ElementChoices.Air:
                        if (Array.IndexOf(ArrayTargetAffinity, GetRequiredAffinity(RequiredElement)) >= 0)
                        {
                            return true;
                        }
                        break;
                }
            }

            return false;
        }

        private bool IsRequiredTerritoryElement(string TerrainType)
        {
            foreach (ElementChoices RequiredElement in ArrayRequiredElement)
            {
                if (RequiredElement >= ElementChoices.Neutral && RequiredElement <= ElementChoices.Air && GetTerrainType(GetRequiredAffinity(RequiredElement)) == TerrainType)
                {
                    return true;
                }
            }

            return false;
        }

        private static CreatureCard GetComparisonCreature(SorcererStreetBattleContext BattleContext, BattleCreatureInfo OpposingCreature)
        {
            SpellActivationContext TargetSpellContext = BattleContext.SpellContext;
            if (TargetSpellContext != null && BattleContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                if (TargetSpellContext.TerritoryAbility != null)
                {
                    return TargetSpellContext.TerritoryAbility.AbilityCreature;
                }

                return null;
            }

            return OpposingCreature.Creature;
        }

        private static bool HasTerritoryAffinity(ElementalAffinity[] ArrayCreatureAffinity, string TerrainType)
        {
            foreach (ElementalAffinity CreatureAffinity in ArrayCreatureAffinity)
            {
                if (GetTerrainType(CreatureAffinity) == TerrainType)
                {
                    return true;
                }

                if (TerrainType == TerrainSorcererStreet.MultiElement && CreatureAffinity != ElementalAffinity.Neutral)
                {
                    return true;
                }
            }

            return false;
        }

        private static ElementalAffinity GetRequiredAffinity(ElementChoices RequiredElement)
        {
            switch (RequiredElement)
            {
                case ElementChoices.Fire:
                    return ElementalAffinity.Fire;

                case ElementChoices.Water:
                    return ElementalAffinity.Water;

                case ElementChoices.Earth:
                    return ElementalAffinity.Earth;

                case ElementChoices.Air:
                    return ElementalAffinity.Air;

                default:
                    return ElementalAffinity.Neutral;
            }
        }

        private static string GetTerrainType(ElementalAffinity Affinity)
        {
            switch (Affinity)
            {
                case ElementalAffinity.Neutral:
                    return TerrainSorcererStreet.NeutralElement;

                case ElementalAffinity.Fire:
                    return TerrainSorcererStreet.FireElement;

                case ElementalAffinity.Water:
                    return TerrainSorcererStreet.WaterElement;

                case ElementalAffinity.Earth:
                    return TerrainSorcererStreet.EarthElement;

                case ElementalAffinity.Air:
                    return TerrainSorcererStreet.AirElement;

                default:
                    return string.Empty;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetElementRequirement NewRequirement = new SorcererStreetElementRequirement(Params);

            NewRequirement.ArrayRequiredElement = ArrayRequiredElement;
            NewRequirement._Target = _Target;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetElementRequirement CopyRequirement = (SorcererStreetElementRequirement)Copy;

            ArrayRequiredElement = CopyRequirement.ArrayRequiredElement;
            _Target = CopyRequirement._Target;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public ElementChoices[] Elements
        {
            get
            {
                return ArrayRequiredElement;
            }
            set
            {
                ArrayRequiredElement = value;
            }
        }

        #endregion
    }
}
