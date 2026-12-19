using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetElementAntiRequirement : SorcererStreetRequirement
    {

        public enum Targets { Self, Opponent, Land }

        public enum ElementChoices { Neutral, Fire, Water, Earth, Air }

        private Targets _Target;

        public ElementChoices[] ArrayElement;

        public SorcererStreetElementAntiRequirement()
            : this(null)
        {
        }

        public SorcererStreetElementAntiRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Element Anti", Params)
        {
            _Target = Targets.Self;
            ArrayElement = new ElementChoices[0];
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)ArrayElement.Length);
            for (int A = 0; A < ArrayElement.Length; ++A)
            {
                BW.Write((byte)ArrayElement[A]);
            }
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            int ArrayAffinityLength = BR.ReadByte();
            ArrayElement = new ElementChoices[ArrayAffinityLength];
            for (int A = 0; A < ArrayAffinityLength; ++A)
            {
                ArrayElement[A] = (ElementChoices)BR.ReadByte();
            }
        }

        public override bool CanActivatePassive()
        {
            if (_Target == Targets.Land)
            {
                string LandElement = Params.GlobalContext.TerrainHolder.ListTerrainType[Params.GlobalContext.ActiveTerrain.TerrainTypeIndex];
                foreach (ElementChoices ExcludedElement in ArrayElement)
                {
                    if (LandElement == GetTerrainElement(ExcludedElement))
                    {
                        return false;
                    }
                }

                return true;
            }

            CreatureCard TargetCreature;
            if (_Target == Targets.Self)
            {
                TargetCreature = Params.GlobalContext.SelfCreature.Creature;
            }
            else
            {
                TargetCreature = Params.GlobalContext.OpponentCreature.Creature;
            }

            CardAbilities Abilities = TargetCreature.GetCurrentAbilities(Params.GlobalContext.EffectActivationPhase);
            foreach (ElementChoices ExcludedElement in ArrayElement)
            {
                if (Array.IndexOf(Abilities.ArrayElementAffinity, GetCreatureAffinity(ExcludedElement)) >= 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static string GetTerrainElement(ElementChoices Element)
        {
            switch (Element)
            {
                case ElementChoices.Fire:
                    return TerrainSorcererStreet.FireElement;

                case ElementChoices.Water:
                    return TerrainSorcererStreet.WaterElement;

                case ElementChoices.Earth:
                    return TerrainSorcererStreet.EarthElement;

                case ElementChoices.Air:
                    return TerrainSorcererStreet.AirElement;

                default:
                    return TerrainSorcererStreet.NeutralElement;
            }
        }

        private static CreatureCard.ElementalAffinity GetCreatureAffinity(ElementChoices Element)
        {
            switch (Element)
            {
                case ElementChoices.Fire:
                    return CreatureCard.ElementalAffinity.Fire;

                case ElementChoices.Water:
                    return CreatureCard.ElementalAffinity.Water;

                case ElementChoices.Earth:
                    return CreatureCard.ElementalAffinity.Earth;

                case ElementChoices.Air:
                    return CreatureCard.ElementalAffinity.Air;

                default:
                    return CreatureCard.ElementalAffinity.Neutral;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetElementAntiRequirement NewRequirement = new SorcererStreetElementAntiRequirement(Params);

            NewRequirement.ArrayElement = ArrayElement;
            NewRequirement._Target = _Target;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetElementAntiRequirement CopyRequirement = (SorcererStreetElementAntiRequirement)Copy;

            ArrayElement = CopyRequirement.ArrayElement;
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
                return ArrayElement;
            }
            set
            {
                ArrayElement = value;
            }
        }

        #endregion
    }
}
