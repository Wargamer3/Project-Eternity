using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cone or the line of the cast starts from a barrier the spell user raised, as the breath of a dragon on its tower, instead of from the spell user. Runs at the
    // Spell Cast moment.
    public sealed class SpellAreaStartsAtBarrierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Area Starts At Barrier";

        private string _SpellPath = "";

        public SpellAreaStartsAtBarrierEffect()
            : base(Name, false)
        {
        }

        public SpellAreaStartsAtBarrierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.AreaBarrierSpellPath = _SpellPath;
            return "Starts at the barrier";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAreaStartsAtBarrierEffect NewEffect = new SpellAreaStartsAtBarrierEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAreaStartsAtBarrierEffect CopyEffect = (SpellAreaStartsAtBarrierEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the spell that raised the barrier, under Life Sim/Spells.")]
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
