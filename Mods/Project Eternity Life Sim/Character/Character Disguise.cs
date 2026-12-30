using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What hides who the character is, and what each person who looked at it closely makes of it. The others see a stranger.
    public sealed class CharacterDisguise
    {
        public const string ImpersonateName = "Impersonate";

        private readonly PlayerCharacter Character;
        private readonly Dictionary<PlayerCharacter, DisguiseImpression> DicImpressionByObserver;
        private string SkillPath;
        // The disguise the character keeps at hand always shows the same face, so a town can remember it. Any other one shows a new face.
        private bool IsUsualOne;
        public bool IsWorn;

        public CharacterDisguise(PlayerCharacter Character)
        {
            this.Character = Character;
            DicImpressionByObserver = new Dictionary<PlayerCharacter, DisguiseImpression>();
            SkillPath = string.Empty;
            IsUsualOne = true;
        }

        public void Wear(string SkillPath, bool IsUsualOne)
        {
            if (!IsUsualOne || !this.IsUsualOne)
            {
                Law.ForgetStranger();
            }

            this.SkillPath = SkillPath;
            this.IsUsualOne = IsUsualOne;
            IsWorn = true;
            DicImpressionByObserver.Clear();
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                CharacterRelationship Bond;
                if (Resident.DicRelationshipByCharacter.TryGetValue(Character, out Bond))
                {
                    Bond.EndFeud();
                }
            }
        }

        public void TakeOff()
        {
            IsWorn = false;
            DicImpressionByObserver.Clear();
        }

        // Whether the person doesn't know who they are looking at. Those who live and travel with the character do.
        public bool Hides(PlayerCharacter Observer)
        {
            if (!IsWorn || AttitudeRules.IsOfHousehold(Observer) || Companions.IsHired(Observer))
            {
                return false;
            }

            return !HasLooked(Observer) || !DicImpressionByObserver[Observer].IsRecognized;
        }

        public bool HasLooked(PlayerCharacter Observer)
        {
            return DicImpressionByObserver.ContainsKey(Observer);
        }

        public Attitudes GetAttitude(PlayerCharacter Observer)
        {
            if (HasLooked(Observer))
            {
                return DicImpressionByObserver[Observer].Attitude;
            }

            return Attitudes.Indifferent;
        }

        public void SetAttitude(PlayerCharacter Observer, Attitudes NewAttitude)
        {
            if (HasLooked(Observer))
            {
                DicImpressionByObserver[Observer].Attitude = NewAttitude;
            }
            else
            {
                DicImpressionByObserver.Add(Observer, new DisguiseImpression(NewAttitude));
            }
        }

        // One check to Impersonate against the Perception DC of the person: a failure makes them wary of a stranger who hides something, and a critical one shows who it is.
        public StrikeDegree ShowTo(PlayerCharacter Observer)
        {
            StrikeDegree Degree = FightRoll.RollCheck(Character, Observer, CheckEvent.CheckKinds.Skill, SkillPath, RandomHelper.Next(20) + 1, Character.Combat.GetSkillCheckModifier(SkillPath),
                Character.Combat.CircumstancePenalty(SkillPath), Observer.Combat.GetPerceptionDC(), ImpersonateName);
            DisguiseImpression Impression = new DisguiseImpression(Attitudes.Indifferent);
            if (Degree < StrikeDegree.Success)
            {
                Impression.Attitude = Attitudes.Unfriendly;
                Impression.IsRecognized = Degree == StrikeDegree.CriticalFailure;
            }

            DicImpressionByObserver[Observer] = Impression;
            return Degree;
        }
    }
}
