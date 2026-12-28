using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the spell is cast with one of the traditions, as the manifestation of a patron that depends on its magic.
    public sealed class SpellCastTraditionRequirement : LifeSimRequirement
    {
        private string _Traditions = "Arcane";

        public SpellCastTraditionRequirement()
            : this(null)
        {
        }

        public SpellCastTraditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Tradition", Params)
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
            string CastTradition = Params.SpellCastContext.LastingSpell.SourceCastableSpell.GetTradition();
            foreach (string Tradition in _Traditions.Split('|'))
            {
                if (CastTradition.Contains(Tradition))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastTraditionRequirement NewRequirement = new SpellCastTraditionRequirement(Params);
            NewRequirement._Traditions = _Traditions;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastTraditionRequirement CopyRequirement = (SpellCastTraditionRequirement)Copy;
            _Traditions = CopyRequirement._Traditions;
        }

        #region Properties

        [Category("Spell")]
        [Description("The traditions, as Arcane, Divine, Occult or Primal, separated by |.")]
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
