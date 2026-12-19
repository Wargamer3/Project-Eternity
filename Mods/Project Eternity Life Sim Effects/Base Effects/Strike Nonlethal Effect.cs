using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeNonlethalEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Nonlethal";

        private byte _LethalPenalty = 2;

        public StrikeNonlethalEffect()
            : base(Name, false)
        {
        }

        public StrikeNonlethalEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LethalPenalty = BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LethalPenalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.NonlethalStrike = true;
            if (_LethalPenalty > Roll.LethalCircumstancePenalty)
            {
                Roll.LethalCircumstancePenalty = _LethalPenalty;
            }

            return "Nonlethal strike";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeNonlethalEffect NewEffect = new StrikeNonlethalEffect(Params);

            NewEffect._LethalPenalty = _LethalPenalty;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeNonlethalEffect CopyEffect = (StrikeNonlethalEffect)Copy;

            _LethalPenalty = CopyEffect._LethalPenalty;
        }

        #region Properties

        [Category("Strike")]
        [Description("Circumstance penalty to the attack roll when the attacker asks for lethal damage.")]
        [DefaultValue((byte)2)]
        public byte LethalPenalty
        {
            get
            {
                return _LethalPenalty;
            }
            set
            {
                _LethalPenalty = value;
            }
        }

        #endregion
    }
}
