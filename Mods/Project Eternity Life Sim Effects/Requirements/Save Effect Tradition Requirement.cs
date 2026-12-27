using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True for a save against a spell of one of the traditions, or against another effect with its trait.
    public sealed class SaveEffectTraditionRequirement : LifeSimRequirement
    {
        private string _Traditions = "Arcane";

        public SaveEffectTraditionRequirement()
            : this(null)
        {
        }

        public SaveEffectTraditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Tradition", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Traditions = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Traditions);
        }

        public override bool CanActivatePassive()
        {
            SaveEffect Effect = Params.SaveContext.Save.Effect;
            foreach (string Tradition in _Traditions.Split('|'))
            {
                bool IsOfTradition = Effect.Spell != null && string.Equals(Effect.Spell.Tradition, Tradition.Trim(), StringComparison.OrdinalIgnoreCase);
                if (IsOfTradition || Effect.HasTrait(Tradition.Trim()))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectTraditionRequirement NewRequirement = new SaveEffectTraditionRequirement(Params);
            NewRequirement._Traditions = _Traditions;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveEffectTraditionRequirement CopyRequirement = (SaveEffectTraditionRequirement)Copy;
            _Traditions = CopyRequirement._Traditions;
        }

        #region Properties

        [Category("Save")]
        [Description("The traditions, separated by |: Arcane, Divine, Occult or Primal.")]
        [DefaultValue("Arcane")]
        public string Traditions
        {
            get
            {
                return _Traditions;
            }

            set
            {
                _Traditions = value;
            }
        }

        #endregion
    }
}
