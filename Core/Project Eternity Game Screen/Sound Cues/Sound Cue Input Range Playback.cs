namespace ProjectEternity.Core.Sounds
{
    public class SoundCueInputRangePlayback : SoundCueNodePlayback
    {
        private readonly SoundCueInputRangeNode PlayedInputRange;
        private int PickedChildIndex;

        public SoundCueInputRangePlayback(SoundCuePlayback ActiveSound, SoundCueInputRangeNode PlayedInputRange)
            : base(ActiveSound, PlayedInputRange)
        {
            this.PlayedInputRange = PlayedInputRange;
            PickedChildIndex = -1;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            float InputLevel = 0f;
            if (ActiveSound.HasParameter(SoundCueInputRangeNode.InputLevelParameter))
            {
                InputLevel = ActiveSound.GetParameter(SoundCueInputRangeNode.InputLevelParameter);
            }

            PickedChildIndex = PlayedInputRange.GetChildIndex(InputLevel);
            return ParseChild(PickedChildIndex, new SoundCueParseState(ParentState));
        }

        public override int GetWaveCount()
        {
            return GetChildWaveCount(PickedChildIndex);
        }
    }
}
