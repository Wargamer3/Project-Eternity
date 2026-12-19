using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user can Dismiss the spell, ending it for every creature it affects. Added at the Spell Cast moment.
    public sealed class SpellDismissibleEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Dismissible";


        public SpellDismissibleEffect()
            : base(Name, false)
        {
        }

        public SpellDismissibleEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.CanBeDismissed = true;
            return "Dismissible";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDismissibleEffect NewEffect = new SpellDismissibleEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDismissibleEffect CopyEffect = (SpellDismissibleEffect)Copy;
        }

        #region Properties


        #endregion
    }
}
