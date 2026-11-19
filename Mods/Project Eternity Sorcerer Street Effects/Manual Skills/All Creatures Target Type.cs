using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAllCreaturesTargetType : SorcererStreetCreatureSpellTarget
    {
        public static string Name = "Sorcerer Street All Creatures";

        private ActionPanelAllCreatureSpellConfirm.CreatureTypes _CreatureType;

        public SorcererStreetAllCreaturesTargetType()
            : this(null)
        {
        }

        public SorcererStreetAllCreaturesTargetType(SorcererStreetBattleParams Context)
            : base(Name, false, Context)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_CreatureType);
        }

        protected override void Load(BinaryReader BR)
        {
            _CreatureType = (ActionPanelAllCreatureSpellConfirm.CreatureTypes)BR.ReadByte();
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            TerrainSorcererStreet Territory = SpellContext.Terrain;
            if (Territory == null)
            {
                return base.CanActivateOnTarget(Spell);
            }

            return Territory.DefendingCreature != null && (_CreatureType != ActionPanelAllCreatureSpellConfirm.CreatureTypes.Own || Territory.PlayerOwner == SpellContext.SpellUser)
                && (_CreatureType != ActionPanelAllCreatureSpellConfirm.CreatureTypes.Defensive || Territory.DefendingCreature.GetCurrentAbilities(
                SorcererStreetBattleContext.EffectActivationPhases.Enchant).IsDefensive) && base.CanActivateOnTarget(Spell);
        }

        public override void ActivateSkillFromMenu(ManualSkill ActiveSkill)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAllCreatureSpellConfirm(Params.Map, SpellContext, ActiveSkill, Params.Map.ListPlayer.IndexOf(SpellContext.SpellUser), _CreatureType));
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetAllCreaturesTargetType NewRequirement = new SorcererStreetAllCreaturesTargetType(Params);

            NewRequirement._CreatureType = _CreatureType;

            return NewRequirement;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetAllCreaturesTargetType NewTarget = (SorcererStreetAllCreaturesTargetType)Copy;

            _CreatureType = NewTarget._CreatureType;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public ActionPanelAllCreatureSpellConfirm.CreatureTypes CreatureType
        {
            get
            {
                return _CreatureType;
            }
            set
            {
                _CreatureType = value;
            }
        }

        #endregion
    }
}
