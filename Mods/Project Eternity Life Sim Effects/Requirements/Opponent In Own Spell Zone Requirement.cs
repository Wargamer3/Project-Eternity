using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the opponent stands in the zone of a spell the character cast, as under its storm cloud.
    public sealed class OpponentInOwnSpellZoneRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";

        public OpponentInOwnSpellZoneRequirement()
            : this(null)
        {
        }

        public OpponentInOwnSpellZoneRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Own Spell Zone", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            foreach (ActiveSpell OwnSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                if (!string.Equals(OwnSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (SpellZone OwnZone in OwnSpell.ListZone)
                {
                    if (OwnZone.Contains(Params.BattleContext.Fight, Params.BattleContext.Opponent))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentInOwnSpellZoneRequirement NewRequirement = new OpponentInOwnSpellZoneRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentInOwnSpellZoneRequirement CopyRequirement = (OpponentInOwnSpellZoneRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
        }

        #region Properties

        [Category("Spell")]
        [Description("The path of the spell.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        #endregion
    }
}
