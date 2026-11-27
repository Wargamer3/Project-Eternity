using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Whether the creature shares the element of the land it stands on. Multi-Element land matches every creature.
    public sealed class SorcererStreetElementMatchesLandRequirement : SorcererStreetRequirement
    {
        private bool _Matches = true;

        public SorcererStreetElementMatchesLandRequirement()
            : this(null)
        {
        }

        public SorcererStreetElementMatchesLandRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Element Matches Land", Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Matches);
        }

        protected override void Load(BinaryReader BR)
        {
            _Matches = BR.ReadBoolean();
        }

        public override bool CanActivatePassive()
        {
            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            TerrainSorcererStreet Territory = BattleContext.ActiveTerrain;
            string LandType = BattleContext.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            CardAbilities Abilities = BattleContext.SelfCreature.Creature.GetCurrentAbilities(BattleContext.EffectActivationPhase);
            bool SharesElement = LandType == TerrainSorcererStreet.MultiElement;
            foreach (ElementalAffinity CreatureAffinity in Abilities.ArrayElementAffinity)
            {
                if (LandType == CreatureAffinity.ToString())
                {
                    SharesElement = true;
                }
            }

            return SharesElement == _Matches;
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetElementMatchesLandRequirement NewRequirement = new SorcererStreetElementMatchesLandRequirement(Params);
            NewRequirement._Matches = _Matches;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetElementMatchesLandRequirement SourceRequirement = (SorcererStreetElementMatchesLandRequirement)Copy;
            _Matches = SourceRequirement._Matches;
        }

        #region Properties

        [Category("Requirement")]
        [Description("True when the creature must match its land's element, false when it must not.")]
        [DefaultValue(true)]
        public bool Matches
        {
            get
            {
                return _Matches;
            }
            set
            {
                _Matches = value;
            }
        }

        #endregion
    }
}
