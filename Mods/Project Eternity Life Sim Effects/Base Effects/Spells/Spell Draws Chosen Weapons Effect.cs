using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user draws the weapons it carries that it chose for some of its features, all at once, as those housed in its arms. Without one it can draw, the action can't be
    // used. Added at the Spell Cast moment.
    public sealed class SpellDrawsChosenWeaponsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Draws Chosen Weapons";

        private string _ChoiceNames = "";

        public SpellDrawsChosenWeaponsEffect()
            : base(Name, false)
        {
        }

        public SpellDrawsChosenWeaponsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ChoiceNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ChoiceNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellWeaponsDraw(new List<string>(_ChoiceNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))));
            return "Draws its weapons";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDrawsChosenWeaponsEffect NewEffect = new SpellDrawsChosenWeaponsEffect(Params);
            NewEffect._ChoiceNames = _ChoiceNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDrawsChosenWeaponsEffect CopyEffect = (SpellDrawsChosenWeaponsEffect)Copy;
            _ChoiceNames = CopyEffect._ChoiceNames;
        }

        #region Properties

        [Category("Weapons")]
        [Description("The names of the choices of a base weapon, separated by |.")]
        [DefaultValue("")]
        public string ChoiceNames
        {
            get
            {
                return _ChoiceNames;
            }

            set
            {
                _ChoiceNames = value;
            }
        }

        #endregion
    }
}
