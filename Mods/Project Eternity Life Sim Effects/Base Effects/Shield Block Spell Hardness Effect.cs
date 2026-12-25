using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Shield Block of the character prevents more damage, as many dice as the rank of a spell it expends for that.
    public sealed class ShieldBlockSpellHardnessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shield Block Spell Hardness";

        private string _SpellPaths = "";
        private int _DiceFaces = 8;

        public ShieldBlockSpellHardnessEffect()
            : base(Name, false)
        {
        }

        public ShieldBlockSpellHardnessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPaths = BR.ReadString();
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Blocker = Params.BattleContext.Self;
            foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                CastableSpell ExpendedSpell = new CastableSpell(Blocker, new Spell(SpellPath));
                int SpellRank = ExpendedSpell.GetCastRank();
                if (SpellRank <= 0)
                {
                    continue;
                }

                int AddedHardness = 0;
                for (int D = 0; D < SpellRank; D++)
                {
                    AddedHardness += RandomHelper.Next(_DiceFaces) + 1;
                }

                ExpendedSpell.SpendCastResource(SpellRank);
                Params.DamageContext.Reactions.AddShieldHardness(Blocker, AddedHardness);
                Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Blocker).AddText(" expends ").AddAction(ExpendedSpell.CastSpell.Name)
                    .AddText(": Hardness +").AddNumber(AddedHardness).AddText("."));

                return "Hardness +" + AddedHardness;
            }

            return "No spell to expend";
        }

        // The AI expends the spell whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            ShieldBlockSpellHardnessEffect NewEffect = new ShieldBlockSpellHardnessEffect(Params);
            NewEffect._SpellPaths = _SpellPaths;
            NewEffect._DiceFaces = _DiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShieldBlockSpellHardnessEffect CopyEffect = (ShieldBlockSpellHardnessEffect)Copy;
            _SpellPaths = CopyEffect._SpellPaths;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Shield Block")]
        [Description("Paths of the spells it can expend, relative to Life Sim/Spells, without the file extension, separated by |. The first one it has a slot for is spent.")]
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

        [Category("Shield Block")]
        [Description("Faces of the die rolled for each rank of the spell.")]
        [DefaultValue(8)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }

            set
            {
                _DiceFaces = value;
            }
        }

        #endregion
    }
}
