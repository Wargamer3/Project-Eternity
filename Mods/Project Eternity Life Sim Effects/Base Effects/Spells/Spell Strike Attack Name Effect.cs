using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike added last can only be made with an attack of one of these names, as horns. Runs at the Spell Cast moment.
    public sealed class SpellStrikeAttackNameEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Attack Name";

        private string _AttackNames = "Horns";

        public SpellStrikeAttackNameEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeAttackNameEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count == 0)
            {
                return "Has no Strike";
            }

            ListStrike[ListStrike.Count - 1].ListAttackName.AddRange(_AttackNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Strikes with " + _AttackNames;
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeAttackNameEffect NewEffect = new SpellStrikeAttackNameEffect(Params);
            NewEffect._AttackNames = _AttackNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeAttackNameEffect CopyEffect = (SpellStrikeAttackNameEffect)Copy;
            _AttackNames = CopyEffect._AttackNames;
        }

        #region Properties

        [Category("Strike")]
        [Description("The names of the attacks, separated by |, such as Horns|Horn.")]
        [DefaultValue("Horns")]
        public string AttackNames
        {
            get
            {
                return _AttackNames;
            }

            set
            {
                _AttackNames = value;
            }
        }

        #endregion
    }
}
