using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character uses one of its actions at once and for free on the opponent of the moment, as the opening it finds when it recalls something about a creature.
    // The options of the action are the first ones it can use.
    public sealed class UseActionOnOpponentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Use Action On Opponent";

        private string _SpellPath = "";
        private Spell LoadedAction;

        public UseActionOnOpponentEffect()
            : base(Name, false)
        {
        }

        public UseActionOnOpponentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            LoadedAction = new Spell(_SpellPath);
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            bool CanUse = MomentOpponent.CurrentHP > 0 && CreateAction().CanCast();
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return CanUse;
        }

        // The AI uses a reaction that gives this whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            // Reading the options of the action and using it write in the battle context, which the next effects of the moment read.
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            CastableSpell UsedAction = CreateAction();
            UsedAction.Cast(BattleContext.Fight, MomentOpponent, 0, RandomHelper.Next(20) + 1);
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return "Uses " + UsedAction.CastSpell.Name;
        }

        private CastableSpell CreateAction()
        {
            CastableSpell UsedAction = new CastableSpell(Params.BattleContext.Self, LoadedAction);
            List<string> ListOption = UsedAction.GetCastChoices();
            if (ListOption.Count > 0)
            {
                return UsedAction.CreateWithChoice(ListOption[0]);
            }

            return UsedAction;
        }

        protected override BaseEffect DoCopy()
        {
            UseActionOnOpponentEffect NewEffect = new UseActionOnOpponentEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect.LoadedAction = LoadedAction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            UseActionOnOpponentEffect CopyEffect = (UseActionOnOpponentEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            LoadedAction = CopyEffect.LoadedAction;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action under Life Sim/Spells, without the extension.")]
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
