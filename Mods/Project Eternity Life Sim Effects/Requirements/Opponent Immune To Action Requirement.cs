using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is temporarily immune to one of the actions or spells (Life Sim Spell Temporary Immunity), or to none of them when Excluded is true.
    public sealed class OpponentImmuneToActionRequirement : LifeSimRequirement
    {
        private string _SpellPaths = "";
        private bool _Excluded = false;

        public OpponentImmuneToActionRequirement()
            : this(null)
        {
        }

        public OpponentImmuneToActionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Immune To Action", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPaths = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.BattleContext.Opponent.Combat.HasTemporaryImmunity(SpellOutcomeRules.GetImmunityKey(SpellPath)))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentImmuneToActionRequirement NewRequirement = new OpponentImmuneToActionRequirement(Params);
            NewRequirement._SpellPaths = _SpellPaths;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentImmuneToActionRequirement CopyRequirement = (OpponentImmuneToActionRequirement)Copy;
            _SpellPaths = CopyRequirement._SpellPaths;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Immunity")]
        [Description("Paths of the actions or spells under Life Sim/Spells, separated by |.")]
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

        [Category("Immunity")]
        [Description("True for an opponent that is immune to none of them.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
