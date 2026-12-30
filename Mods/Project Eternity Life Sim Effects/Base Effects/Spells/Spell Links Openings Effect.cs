using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell leaves two openings that lead to each other: a creature whose move ends in one comes out of the other, then goes on with what is left of its move
    // (SpellLinkedOpenings).
    public sealed class SpellLinksOpeningsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Links Openings";

        private SpellLinkedOpeningsFollowUp.Places _Place = SpellLinkedOpeningsFollowUp.Places.PlacedAreas;
        private bool _IsOneWay = false;
        private bool _SendsSpellUser = false;

        public SpellLinksOpeningsEffect()
            : base(Name, false)
        {
        }

        public SpellLinksOpeningsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Place = (SpellLinkedOpeningsFollowUp.Places)BR.ReadByte();
            _IsOneWay = BR.ReadBoolean();
            _SendsSpellUser = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Place);
            BW.Write(_IsOneWay);
            BW.Write(_SendsSpellUser);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.PlacesZonesOnResult = true;
            Params.SpellCastContext.ListFollowUp.Add(new SpellLinkedOpeningsFollowUp(_Place, _IsOneWay, _SendsSpellUser));
            return "Linked openings";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLinksOpeningsEffect NewEffect = new SpellLinksOpeningsEffect(Params);
            NewEffect._Place = _Place;
            NewEffect._IsOneWay = _IsOneWay;
            NewEffect._SendsSpellUser = _SendsSpellUser;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLinksOpeningsEffect CopyEffect = (SpellLinksOpeningsEffect)Copy;
            _Place = CopyEffect._Place;
            _IsOneWay = CopyEffect._IsOneWay;
            _SendsSpellUser = CopyEffect._SendsSpellUser;
        }

        #region Properties

        [Category("Openings")]
        [Description("Where they are: in the middle of the two areas the spell is cast at, where its user stood before and after the move of the spell, or beside its user and in the area.")]
        [DefaultValue(SpellLinkedOpeningsFollowUp.Places.PlacedAreas)]
        public SpellLinkedOpeningsFollowUp.Places Place
        {
            get
            {
                return _Place;
            }

            set
            {
                _Place = value;
            }
        }

        [Category("Openings")]
        [Description("True when only the first one leads to the other.")]
        [DefaultValue(false)]
        public bool IsOneWay
        {
            get
            {
                return _IsOneWay;
            }

            set
            {
                _IsOneWay = value;
            }
        }

        [Category("Openings")]
        [Description("True when the user of the spell goes through at once.")]
        [DefaultValue(false)]
        public bool SendsSpellUser
        {
            get
            {
                return _SendsSpellUser;
            }

            set
            {
                _SendsSpellUser = value;
            }
        }

        #endregion
    }
}
