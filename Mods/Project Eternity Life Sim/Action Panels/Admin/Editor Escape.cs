namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What Escape, or B on the gamepad, does next in the world editor: the innermost open tool it closes, the edit it cancels, or
    // leaving the editor. The editor finds the step once and both performs it and names it on the controls line.
    static class EditorEscape
    {
        public enum Steps
        {
            CloseShortcutList, CloseHistory, ClosePickThrough, CancelFacePush, CloseRuler, StopIssueSearch, CancelPivotOrMirror, CloseInteriorCheck, CloseValidation,
            CloseEmitter, CloseMaterial, CloseSelectionSets, CloseSceneTools, CancelPlaytest, ResetEntrance, BackToRoster, CancelWeatherEdit, CloseSeaColors, CloseGrassZones, CloseGrounds, CancelLogicEdit, CancelLotEdit,
            CancelSlotDrag, CancelCharacterPlacement, CancelTreeStroke, StopTyping, CancelPlacement, CancelMove, DiscardTerrainDraft, Leave
        }

        public static string GetLabel(Steps Step)
        {
            switch (Step)
            {
                case Steps.CloseShortcutList:
                    return "close the shortcut list";

                case Steps.CloseHistory:
                    return "close the history";

                case Steps.ClosePickThrough:
                    return "close pick through";

                case Steps.CancelFacePush:
                    return "cancel the face push";

                case Steps.CloseRuler:
                    return "close the ruler";

                case Steps.StopIssueSearch:
                    return "stop typing the issue search";

                case Steps.CancelPivotOrMirror:
                    return "cancel the pivot or mirror";

                case Steps.CloseInteriorCheck:
                    return "close the interior check";

                case Steps.CloseValidation:
                    return "close map validation";

                case Steps.CloseEmitter:
                    return "close light and sound";

                case Steps.CloseMaterial:
                    return "close materials";

                case Steps.CloseSelectionSets:
                    return "close selection sets";

                case Steps.CloseSceneTools:
                    return "close the Scene tools";

                case Steps.CancelPlaytest:
                    return "stop the playtest";

                case Steps.ResetEntrance:
                    return "cancel the entrance edit";

                case Steps.BackToRoster:
                    return "back to the roster";

                case Steps.CancelWeatherEdit:
                    return "cancel the weather edit";

                case Steps.CloseSeaColors:
                    return "close the sea colors";

                case Steps.CloseGrassZones:
                    return "close the ground zones";

                case Steps.CloseGrounds:
                    return "close the grounds";

                case Steps.CancelLogicEdit:
                    return "cancel the logic edit";

                case Steps.CancelLotEdit:
                    return "cancel the lot edit";

                case Steps.CancelSlotDrag:
                    return "keep the slot order";

                case Steps.CancelCharacterPlacement:
                    return "cancel the character placement";

                case Steps.CancelTreeStroke:
                    return "cancel the tree stroke";

                case Steps.StopTyping:
                    return "stop typing";

                case Steps.CancelPlacement:
                    return "cancel the placement";

                case Steps.CancelMove:
                    return "cancel the move";

                case Steps.DiscardTerrainDraft:
                    return "discard the terrain draft";

                default:
                    return "leave the editor";
            }
        }
    }
}
