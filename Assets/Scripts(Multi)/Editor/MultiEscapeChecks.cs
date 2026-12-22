using System;
using UnityEngine;

namespace FacilityEscape.Editor
{
    /// <summary>씬을 변경하지 않는 회귀 검사. 빌드에는 포함되지 않습니다.</summary>
    public static class MultiEscapeChecks
    {
        private static int checks;
        private static readonly LockColor[] Colors = { LockColor.Red, LockColor.Blue, LockColor.Yellow, LockColor.Green };
        private static readonly DialSymbol[] Symbols = { DialSymbol.Triangle, DialSymbol.Star, DialSymbol.Diamond };

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new Exception("MultiEscape check failed: " + name);
            checks++;
        }

        private static MultiEscapeRules NewRound(double seconds = 60, int hearts = 3, double interval = 20)
        {
            var rules = new MultiEscapeRules(Colors, Symbols, seconds, hearts, interval);
            rules.StartRound();
            return rules;
        }

        private static void SolveColors(MultiEscapeRules rules)
        {
            foreach (var color in Colors) rules.PressColor(EscapeRole.ParticipantB, (int)color);
        }

        private static void SolveDials(MultiEscapeRules rules)
        {
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < (int)Symbols[i]; j++)
                    rules.RotateDial(EscapeRole.ParticipantB, i, 1);
        }

        public static string Run()
        {
            checks = 0;
            var rng = new System.Random(42);
            var seen = new System.Collections.Generic.HashSet<int>();
            string[] buttons = { "013", "2031", "30142" };
            string[] shapes = { "420", "0342", "43502" };
            for (int sample = 0; sample < 200; sample++)
            {
                MultiEscapePuzzleGenerator.Generate(rng, out var colors, out var symbols);
                var board = new MultiEscapeRules(colors, symbols);
                board.StartRound();
                if (!seen.Add(10 * colors.Length + symbols.Length)) continue;
                foreach (char key in buttons[colors.Length - 3])
                    board.PressColor(EscapeRole.ParticipantB, key - '0');
                Check(board.Stage == EscapeStage.SymbolLock, "manual color row");
                for (int d = 0; d < symbols.Length; d++)
                    for (int step = 0; step < shapes[symbols.Length - 3][d] - '0'; step++)
                        board.RotateDial(EscapeRole.ParticipantB, d, 1);
                var copy = MultiEscapeRules.FromSnapshot(board.Capture());
                Check(copy.DialCount == symbols.Length && copy.ColorCount == colors.Length &&
                    copy.PullLever(EscapeRole.ParticipantB) == EscapeInputResult.Escaped, "manual dial replica");
            }
            Check(seen.Count == 9, "all manual pairs");
            var rules = NewRound();
            Check(rules.HeartsA == 3 && rules.HeartsB == 3 && rules.RemainingSeconds == 60, "initial state");
            Check(rules.Advance(19.5) == 0 && rules.HeartsA == 3, "before first shock");
            Check(rules.Advance(0.5) == 1 && rules.HeartsA == 2 && rules.HeartsB == 2, "20 seconds");
            Check(rules.Advance(20) == 1 && rules.HeartsA == 1 && rules.HeartsB == 1, "40 seconds");
            Check(rules.Advance(20) == 1 && rules.HeartsA == 0 && rules.HeartsB == 0 && rules.Stage == EscapeStage.Failed, "60 seconds");
            Check(rules.Advance(100) == 0 && rules.RemainingSeconds == 0, "terminal state stable");
            Check(rules.PressColor(EscapeRole.ParticipantB, 0) == EscapeInputResult.Ignored, "input after failure");
            rules.StartRound();
            Check(rules.HeartsA == 3 && rules.ColorProgress == 0 && rules.Stage == EscapeStage.ColorLock, "restart after failure");
            Check(rules.Advance(60) == 3 && rules.Stage == EscapeStage.Failed, "long frame catches all shocks");

            rules = NewRound(60, 3, 40);
            rules.Advance(40);
            Check(rules.HeartsA == 2, "40-second interval option");
            rules.Advance(20);
            Check(rules.Stage == EscapeStage.Failed && rules.HeartsA == 2, "timeout even with HP remaining");
            rules = NewRound(60, 1, 20);
            rules.Advance(20);
            Check(rules.Stage == EscapeStage.Failed && rules.RemainingSeconds == 40, "HP failure before timeout");

            rules = NewRound();
            Check(rules.PressColor(EscapeRole.HostA, 0) == EscapeInputResult.Ignored && rules.ColorProgress == 0, "host color rejected");
            Check(rules.RotateDial(EscapeRole.ParticipantB, 0, 1) == EscapeInputResult.Ignored, "dial gated by lock 1");
            Check(rules.PullLever(EscapeRole.ParticipantB) == EscapeInputResult.Ignored, "lever gated by lock 1");
            Check(rules.PressColor(EscapeRole.ParticipantB, -1) == EscapeInputResult.Ignored, "invalid color rejected");
            rules.PressColor(EscapeRole.ParticipantB, 0);
            Check(rules.PressColor(EscapeRole.ParticipantB, 3) == EscapeInputResult.Wrong && rules.ColorProgress == 0, "wrong color resets sequence");
            Check(rules.HeartsA == 3 && rules.HeartsB == 3 && rules.ColorLockoutSeconds == 3, "wrong answer does not damage");
            rules.Advance(2.5);
            Check(rules.PressColor(EscapeRole.ParticipantB, 0) == EscapeInputResult.Ignored, "locked panel ignores input");
            rules.Advance(0.5);
            SolveColors(rules);
            Check(rules.Stage == EscapeStage.SymbolLock, "unlock at exact 3-second boundary");
            Check(rules.PressColor(EscapeRole.ParticipantB, 0) == EscapeInputResult.Ignored, "completed color panel ignores input");
            Check(rules.RotateDial(EscapeRole.HostA, 0, 1) == EscapeInputResult.Ignored, "host dial rejected");
            Check(rules.PullLever(EscapeRole.HostA) == EscapeInputResult.Ignored, "host lever rejected");
            Check(rules.RotateDial(EscapeRole.ParticipantB, 3, 1) == EscapeInputResult.Ignored, "invalid dial index");
            Check(rules.RotateDial(EscapeRole.ParticipantB, 0, 2) == EscapeInputResult.Ignored, "invalid direction");
            rules.RotateDial(EscapeRole.ParticipantB, 0, -1);
            Check(rules.GetDial(0) == DialSymbol.Cross, "counterclockwise wrap");
            rules.RotateDial(EscapeRole.ParticipantB, 0, 1);
            Check(rules.GetDial(0) == DialSymbol.Circle, "clockwise wrap");
            for (int i = 0; i < 3; i++) rules.RotateDial(EscapeRole.ParticipantB, i, 1);
            Check(rules.PullLever(EscapeRole.ParticipantB) == EscapeInputResult.Wrong, "wrong lever");
            Check(rules.GetDial(0) == DialSymbol.Circle && rules.GetDial(1) == DialSymbol.Circle && rules.GetDial(2) == DialSymbol.Circle, "all dials reset");
            Check(rules.HeartsA == 3 && rules.HeartsB == 3, "wrong lever does not damage");
            SolveDials(rules);
            rules.Advance(56.5);
            Check(rules.PullLever(EscapeRole.ParticipantB) == EscapeInputResult.Escaped, "escape just before deadline");
            Check(rules.Advance(100) == 0 && rules.Stage == EscapeStage.Escaped && rules.HeartsA == 1, "success is final");
            rules.StartRound();
            Check(rules.Stage == EscapeStage.ColorLock && rules.HeartsA == 3 && rules.GetDial(2) == DialSymbol.Circle, "restart after success");

            rules = NewRound();
            SolveColors(rules);
            SolveDials(rules);
            rules.Advance(60);
            Check(rules.PullLever(EscapeRole.ParticipantB) == EscapeInputResult.Ignored && rules.Stage == EscapeStage.Failed, "deadline wins over correct lever");
            rules = NewRound();
            rules.Advance(59);
            rules.PressColor(EscapeRole.ParticipantB, 3);
            rules.Advance(1);
            Check(rules.Stage == EscapeStage.Failed, "timeout during color lockout");

            bool invalidRejected = false;
            try { new MultiEscapeRules(Colors, new DialSymbol[2]); }
            catch (ArgumentException) { invalidRejected = true; }
            Check(invalidRejected, "invalid configuration rejected");
            rules = NewRound();
            rules.Advance(21);
            rules.PressColor(EscapeRole.ParticipantB, 3);
            var replica = MultiEscapeRules.FromSnapshot(JsonUtility.FromJson<MultiEscapeSnapshot>(JsonUtility.ToJson(rules.Capture())));
            Check(replica.Stage == rules.Stage && replica.HeartsA == 2 && replica.HeartsB == 2, "snapshot preserves stage and HP");
            Check(replica.RemainingSeconds == 39 && replica.ColorLockoutSeconds == 3, "snapshot preserves timer and lockout");
            rules.Advance(3);
            SolveColors(rules); SolveDials(rules);
            replica = MultiEscapeRules.FromSnapshot(rules.Capture());
            Check(replica.Stage == EscapeStage.SymbolLock && replica.GetDial(0) == Symbols[0], "snapshot preserves dial state");
            rules.PullLever(EscapeRole.ParticipantB);
            replica = MultiEscapeRules.FromSnapshot(rules.Capture());
            Check(replica.Stage == EscapeStage.Escaped && replica.Advance(100) == 0, "escaped snapshot is terminal");
            return $"PASS: {checks} checks (rules), no scene changes.";
        }
    }
}
