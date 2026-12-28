using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The next roll of a kind of the creatures the spell affects is rolled twice, the better kept, as a sure strike. The spell ends for the creature once it is used.
    public sealed class SpellRollFortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Roll Fortune";

        private string _Rolls = "Attack";
        private bool _OnlyCancelsMisfortune = false;

        public SpellRollFortuneEffect()
            : base(Name, false)
        {
        }

        public SpellRollFortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rolls = BR.ReadString();
            _OnlyCancelsMisfortune = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rolls);
            BW.Write(_OnlyCancelsMisfortune);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListRollFortune.Add(new ActiveSpellRollFortune(_Rolls, _OnlyCancelsMisfortune, false));
            return "Fortune on " + _Rolls;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRollFortuneEffect NewEffect = new SpellRollFortuneEffect(Params);
            NewEffect._Rolls = _Rolls;
            NewEffect._OnlyCancelsMisfortune = _OnlyCancelsMisfortune;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRollFortuneEffect CopyEffect = (SpellRollFortuneEffect)Copy;
            _Rolls = CopyEffect._Rolls;
            _OnlyCancelsMisfortune = CopyEffect._OnlyCancelsMisfortune;
        }

        #region Properties

        [Category("Roll")]
        [Description("The rolls it counts for, separated by commas: Attack, Spell Attack, Perception, Save, Skill, or a save or a skill by its name.")]
        [DefaultValue("Attack")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }
            set
            {
                _Rolls = value;
            }
        }

        [Category("Roll")]
        [Description("True when it only cancels a misfortune, and waits for a roll that has one.")]
        [DefaultValue(false)]
        public bool OnlyCancelsMisfortune
        {
            get
            {
                return _OnlyCancelsMisfortune;
            }
            set
            {
                _OnlyCancelsMisfortune = value;
            }
        }

        #endregion
    }
}
