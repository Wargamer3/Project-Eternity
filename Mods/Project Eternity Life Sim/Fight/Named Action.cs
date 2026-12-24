namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action a spell names as it is cast, for rules about that action alone, as a thought it forbids to its target.
    public sealed class NamedAction
    {
        // AnySpell: whatever spell is cast. OneSpell and Other are told by their name, as Haste or Demoralize.
        public enum Kinds : byte { Strike, Stride, AnySpell, OneSpell, Other }

        public const string StrideName = "Stride";

        public readonly Kinds Kind;
        // What the menus and the log call it.
        public readonly string Name;

        public NamedAction(Kinds Kind, string Name)
        {
            this.Kind = Kind;
            this.Name = Name;
        }

        // The action as another one like it would be named: a Strike whatever its weapon, and a spell by its own name.
        public static NamedAction CreateFrom(CreatureAction StartedAction)
        {
            if (StartedAction.Kind == CreatureAction.Kinds.Strike)
            {
                return CreateStrike();
            }

            if (StartedAction.Kind == CreatureAction.Kinds.Spell)
            {
                return new NamedAction(Kinds.OneSpell, StartedAction.Name);
            }

            if (StartedAction.Name == StrideName)
            {
                return CreateStride();
            }

            return new NamedAction(Kinds.Other, StartedAction.Name);
        }

        public static NamedAction CreateStrike()
        {
            return new NamedAction(Kinds.Strike, "Strike");
        }

        public static NamedAction CreateStride()
        {
            return new NamedAction(Kinds.Stride, StrideName);
        }

        public static NamedAction CreateAnySpell()
        {
            return new NamedAction(Kinds.AnySpell, "Cast a Spell");
        }

        // True when the action that starts is the one named.
        public bool Names(CreatureAction StartedAction)
        {
            return Includes(CreateFrom(StartedAction));
        }

        // True when every use of the other action is one of this one.
        public bool Includes(NamedAction OtherAction)
        {
            if (Kind == Kinds.AnySpell && OtherAction.Kind == Kinds.OneSpell)
            {
                return true;
            }

            return Kind == OtherAction.Kind && Name == OtherAction.Name;
        }
    }
}
