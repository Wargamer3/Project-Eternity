using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell Feints each creature the spell reached, however far it is, against another defense than its Perception DC, as one that plays the coward. Runs
    // at the Spell Cast moment.
    public sealed class SpellFeintsAgainstDefenseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Feints Against Defense";

        private string _Defense = "Will";

        public SpellFeintsAgainstDefenseEffect()
            : base(Name, false)
        {
        }

        public SpellFeintsAgainstDefenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Defense = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Defense);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellFeintFollowUp(_Defense));
            return "Feints against " + _Defense;
        }

        protected override BaseEffect DoCopy()
        {
            SpellFeintsAgainstDefenseEffect NewEffect = new SpellFeintsAgainstDefenseEffect(Params);
            NewEffect._Defense = _Defense;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellFeintsAgainstDefenseEffect CopyEffect = (SpellFeintsAgainstDefenseEffect)Copy;
            _Defense = CopyEffect._Defense;
        }

        #region Properties

        [Category("Spell")]
        [Description("What the DC of the Feint comes from: Perception, or a save by its name, such as Will.")]
        [DefaultValue("Will")]
        public string Defense
        {
            get
            {
                return _Defense;
            }

            set
            {
                _Defense = value;
            }
        }

        #endregion
    }
}
