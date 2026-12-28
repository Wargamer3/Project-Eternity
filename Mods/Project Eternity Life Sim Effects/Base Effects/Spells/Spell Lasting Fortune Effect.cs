using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts on a creature, it rolls twice and keeps the better, each time it makes one of these rolls, and not only the next time. Added at the Spell Cast
    // moment.
    public sealed class SpellLastingFortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasting Fortune";

        private string _Rolls = "Perception,Save";

        public SpellLastingFortuneEffect()
            : base(Name, false)
        {
        }

        public SpellLastingFortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rolls = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rolls);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            Params.SpellCastContext.LastingSpell.ListRollFortune.Add(new ActiveSpellRollFortune(_Rolls, false, true));
            return "Fortune on each " + _Rolls;
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellLastingFortuneEffect NewEffect = new SpellLastingFortuneEffect(Params);
            NewEffect._Rolls = _Rolls;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLastingFortuneEffect CopyEffect = (SpellLastingFortuneEffect)Copy;
            _Rolls = CopyEffect._Rolls;
        }

        #region Properties

        [Category("Roll")]
        [Description("The rolls it counts for, separated by commas. Attack: the Strikes. Spell Attack, Perception, Save for all of them, Skill for all of them, or a save or a skill by its name.")]
        [DefaultValue("Perception,Save")]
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

        #endregion
    }
}
