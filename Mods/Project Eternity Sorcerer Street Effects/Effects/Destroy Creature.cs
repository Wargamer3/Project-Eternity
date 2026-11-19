using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DestroyCreatureEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Destroy Creature";

        private Targets _Target;
        public enum Targets { Self, Opponent, Source }

        public DestroyCreatureEffect()
            : base(Name, false)
        {
        }

        public DestroyCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            if (_Target == Targets.Source)
            {
                return false;
            }

            ExpectedCreatureState.HP = 0;
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (_Target == Targets.Source)
            {
                SpellActivationContext SpellTargets = LocalContext.RequireSelection();
                CreatureCard CastingCreature = SpellTargets.CastingCard as CreatureCard;
                TerrainSorcererStreet CastingTerritory = Params.Map.ListSummonedCreature.Find(Territory => Territory.DefendingCreature == CastingCreature);

                CastingCreature.SacrificeAfterSpell = true;
                return "Sacrifice Source Creature";
            }
            else if (_Target == Targets.Self)
            {
                LocalContext.SelfCreature.Creature.CurrentHP = 0;
                LocalContext.SelfCreature.BonusHP = 0;
                LocalContext.SelfCreature.LandHP = 0;
            }
            else
            {
                LocalContext.OpponentCreature.Creature.CurrentHP = 0;
                LocalContext.OpponentCreature.BonusHP = 0;
                LocalContext.OpponentCreature.LandHP = 0;
            }

            ActionPanelBattleDefenderDefeatedPhase.DestroyDeadCreatures(Params.Map);
            return "Destroy Creature " + string.Join(",", _Target);
        }

        protected override BaseEffect DoCopy()
        {
            DestroyCreatureEffect NewEffect = new DestroyCreatureEffect(Params);

            NewEffect._Target = _Target;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DestroyCreatureEffect CopyRequirement = (DestroyCreatureEffect)Copy;

            _Target = CopyRequirement._Target;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        #endregion
    }
}
