using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The next spell of its user, when it is one of these and the next thing it does, is cast at another rank, as a form taken weaker to last longer. For cantrips and focus
    // spells, whose rank follows the level of their user. Added at the Spell Cast moment of an action.
    public sealed class SpellChangesNextSpellRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Changes Next Spell Rank";

        private string _SpellPaths = "";
        private int _Ranks = -2;

        public SpellChangesNextSpellRankEffect()
            : base(Name, false)
        {
        }

        public SpellChangesNextSpellRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPaths = BR.ReadString();
            _Ranks = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
            BW.Write(_Ranks);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.NextSpellRankChange = new SpellRankChange(_SpellPaths, _Ranks);
            return "Changes the rank of the next spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellChangesNextSpellRankEffect NewEffect = new SpellChangesNextSpellRankEffect(Params);
            NewEffect._SpellPaths = _SpellPaths;
            NewEffect._Ranks = _Ranks;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellChangesNextSpellRankEffect CopyEffect = (SpellChangesNextSpellRankEffect)Copy;
            _SpellPaths = CopyEffect._SpellPaths;
            _Ranks = CopyEffect._Ranks;
        }

        #region Properties

        [Category("Rank")]
        [Description("Paths of the spells under Life Sim/Spells, without the extension, separated by |.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        [Category("Rank")]
        [Description("How many ranks are added, or taken away when negative, down to the first rank.")]
        [DefaultValue(-2)]
        public int Ranks
        {
            get
            {
                return _Ranks;
            }

            set
            {
                _Ranks = value;
            }
        }

        #endregion
    }
}
