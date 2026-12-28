using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeCreatureMovementEffect : SorcererStreetEffect
    {// Able to move to any vacant land in the area.

        public enum DestinationElements { Any, Neutral, Fire, Water, Earth, Air, OwnElement }

        public static string Name = "Sorcerer Street Change Creature Movement";

        private DestinationElements _DestinationElement;

        public ChangeCreatureMovementEffect()
            : base(Name, false)
        {
        }

        public ChangeCreatureMovementEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DestinationElement = (DestinationElements)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_DestinationElement);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            switch (_DestinationElement)
            {
                case DestinationElements.Any:
                    Abilities.FreeTravel = true;
                    break;

                case DestinationElements.OwnElement:
                    foreach (CreatureCard.ElementalAffinity CreatureElement in Abilities.ArrayElementAffinity)
                    {
                        AddDestination(Abilities, SorcererStreetElementRequirement.GetTerrainType(CreatureElement));
                    }
                    break;

                case DestinationElements.Neutral:
                    AddDestination(Abilities, TerrainSorcererStreet.NeutralElement);
                    break;

                case DestinationElements.Fire:
                    AddDestination(Abilities, TerrainSorcererStreet.FireElement);
                    break;

                case DestinationElements.Water:
                    AddDestination(Abilities, TerrainSorcererStreet.WaterElement);
                    break;

                case DestinationElements.Earth:
                    AddDestination(Abilities, TerrainSorcererStreet.EarthElement);
                    break;

                case DestinationElements.Air:
                    AddDestination(Abilities, TerrainSorcererStreet.AirElement);
                    break;
            }

            return "Can move to matching vacant land within the area";
        }

        private static void AddDestination(CardAbilities Abilities, string TerrainType)
        {
            if (!Abilities.ListFreeTravelTerrainType.Contains(TerrainType))
            {
                Abilities.ListFreeTravelTerrainType.Add(TerrainType);
            }
        }

        protected override BaseEffect DoCopy()
        {
            ChangeCreatureMovementEffect NewEffect = new ChangeCreatureMovementEffect(Params);

            NewEffect._DestinationElement = _DestinationElement;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeCreatureMovementEffect NewEffect = (ChangeCreatureMovementEffect)Copy;

            _DestinationElement = NewEffect._DestinationElement;
        }

        #region Properties

        [Category("Movement")]
        [Description("The element of additional vacant destinations in the same area. Any allows all elements, OwnElement the one of the creature.")]
        [DefaultValue(DestinationElements.Any)]
        public DestinationElements DestinationElement
        {
            get
            {
                return _DestinationElement;
            }
            set
            {
                _DestinationElement = value;
            }
        }

        #endregion
    }
}
