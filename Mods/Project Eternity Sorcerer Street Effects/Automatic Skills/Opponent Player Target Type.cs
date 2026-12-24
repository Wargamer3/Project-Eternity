using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Runs the effects on the player who owns the opposing creature, such as an enchantment given at the end of a battle.
    public sealed class SorcererStreetOpponentPlayerTargetType : SorcererStreetAutomaticTargetType
    {
        public static string Name = "Sorcerer Street Opponent Player";

        public SorcererStreetOpponentPlayerTargetType()
            : this(null)
        {
        }

        public SorcererStreetOpponentPlayerTargetType(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanExecuteEffectOnTarget(BaseEffect ActiveSkillEffect)
        {
            return true;
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            SorcererStreetBattleContext GlobalContext = Params.GlobalContext;
            SorcererStreetBattleContext.EffectActivationPhases AbilityPhase = GlobalContext.EffectActivationPhase;
            BattleCreatureInfo AbilityOwner = GlobalContext.SelfCreature;
            BattleCreatureInfo AbilityOpponent = GlobalContext.OpponentCreature;
            Player PreviousPlayer = Params.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;
            Player OpponentPlayer = AbilityOpponent.Owner;
            Enchant PreviousEnchant = OpponentPlayer.Enchant;

            Params.GlobalPlayerContext.SetPlayer(AbilityOpponent.PlayerIndex, OpponentPlayer);
            GlobalContext.SetCreatures(AbilityOpponent, AbilityOwner);
            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                if (ActiveEffect.CanActivate())
                {
                    ActiveEffect.Copy().ExecuteEffect();
                }
            }

            if (OpponentPlayer.Enchant != null && OpponentPlayer.Enchant != PreviousEnchant)
            {
                OpponentPlayer.Enchant.SourceName = AbilityOwner.Creature.Name;
                OpponentPlayer.Enchant.SourceDescription = AbilityOwner.Creature.Description;
                EnchantHelper.StartEnchantLifetimes(OpponentPlayer.Enchant, AbilityOpponent.PlayerIndex);
                OpponentPlayer.ClearAbilities();
                EnchantHelper.ActivateOnPlayer(GlobalContext, OpponentPlayer, AbilityOpponent, AbilityOwner);
            }

            GlobalContext.SetCreatures(AbilityOwner, AbilityOpponent);
            GlobalContext.EffectActivationPhase = AbilityPhase;
            Params.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new SorcererStreetOpponentPlayerTargetType(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
