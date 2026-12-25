using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can cast one of the spells now, with a slot left for it, as an action that expends one of them asks.
    public sealed class CharacterCanCastSpellRequirement : LifeSimRequirement
    {
        private string _SpellPaths = "";
        private int _MinimumRank = 0;

        public CharacterCanCastSpellRequirement()
            : this(null)
        {
        }

        public CharacterCanCastSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Can Cast Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPaths = BR.ReadString();
            _MinimumRank = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
            BW.Write(_MinimumRank);
        }

        public override bool CanActivatePassive()
        {
            if (_MinimumRank > 0 && Params.BattleContext.Self.Combat.PreparedSlots.GetWeakestSlot(_MinimumRank) != null)
            {
                return true;
            }

            foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (new CastableSpell(Params.BattleContext.Self, new Spell(SpellPath)).GetCastRank() > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterCanCastSpellRequirement NewRequirement = new CharacterCanCastSpellRequirement(Params);
            NewRequirement._SpellPaths = _SpellPaths;
            NewRequirement._MinimumRank = _MinimumRank;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterCanCastSpellRequirement CopyRequirement = (CharacterCanCastSpellRequirement)Copy;
            _SpellPaths = CopyRequirement._SpellPaths;
            _MinimumRank = CopyRequirement._MinimumRank;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the spells relative to Life Sim/Spells, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        [Category("Requirement")]
        [Description("Any prepared spell of this rank or more does too. 0 for the listed spells only.")]
        [DefaultValue(0)]
        public int MinimumRank
        {
            get
            {
                return _MinimumRank;
            }

            set
            {
                _MinimumRank = value;
            }
        }

        #endregion
    }
}
