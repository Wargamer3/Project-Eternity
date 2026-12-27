using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the spell keeps looks for the way out: it attempts a check with the best of the skills against the DC of the spell. A critical success, or as many
    // successes as needed, frees it; a critical failure loses what it found. Runs at the Spell Target Turn Start moment.
    public sealed class SpellPuzzleEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Puzzle";

        private string _SkillNames = "Occultism|Perception|Thievery";
        private int _SuccessesNeeded = 2;

        public SpellPuzzleEffect()
            : base(Name, false)
        {
        }

        public SpellPuzzleEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillNames = BR.ReadString();
            _SuccessesNeeded = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillNames);
            BW.Write(_SuccessesNeeded);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            return SpellPuzzle.LookForWayOut(Params.BattleContext.Fight, Params.SpellCastContext.LastingSpell, Params.SpellCastContext.Target, _SkillNames, _SuccessesNeeded);
        }

        protected override BaseEffect DoCopy()
        {
            SpellPuzzleEffect NewEffect = new SpellPuzzleEffect(Params);
            NewEffect._SkillNames = _SkillNames;
            NewEffect._SuccessesNeeded = _SuccessesNeeded;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPuzzleEffect CopyEffect = (SpellPuzzleEffect)Copy;
            _SkillNames = CopyEffect._SkillNames;
            _SuccessesNeeded = CopyEffect._SuccessesNeeded;
        }

        #region Properties

        [Category("Puzzle")]
        [Description("The skills it can use, separated by |, Perception among them.")]
        [DefaultValue("Occultism|Perception|Thievery")]
        public string SkillNames
        {
            get
            {
                return _SkillNames;
            }

            set
            {
                _SkillNames = value;
            }
        }

        [Category("Puzzle")]
        [Description("How many successes find the way out.")]
        [DefaultValue(2)]
        public int SuccessesNeeded
        {
            get
            {
                return _SuccessesNeeded;
            }

            set
            {
                _SuccessesNeeded = value;
            }
        }

        #endregion
    }
}
