using System;

namespace FacilityEscape
{
    public enum EscapeChapter { Chair, Search, Chase, Won, Failed, SafeRoom }

    [Serializable]
    public sealed class CampaignState
    {
        public EscapeChapter chapter;
        public double roomTime;
        public string inputA = "", inputB = "";
        public int mistakesA, mistakesB, openedCases, solvedLocks;
        public double elapsed, chaseElapsed, holdAUntil, holdBUntil, braceUntil, gateProgress;
        public int heartsA = 3, heartsB = 3, evidence, lifted, exited, braceRole = -1;
        public int[] code = { 4, 7, 2 }, entry = { 0, 0, 0 };
        public bool swarmHit, gateOpen, ropeDown;
        public float killerDistance;
        public double shutterAt = -1;
        public int powerRelays, distractions, activeDistraction = -1;
        public double distractionUntil, gateBreach;
        public bool gateForced;
        public double liftAtA = -10, liftAtB = -10;
        public int ropeClimber = -1;
        public int feedbackSequence, feedbackRole;
        public string feedback = "";
        public string failure = "";
    }

    // All timers and cooperative decisions run on the host. The client receives a replica.
    public sealed class MultiEscapeCampaignRules
    {
        public const double SearchDuration = 180, ChaseDuration = 120;
        public const double PursuitHeadStart = 12, GateBreachDuration = 7, DistractionDuration = 5;
        public bool Distracted => State.chapter == EscapeChapter.Chase && State.chaseElapsed < State.distractionUntil;
        public double PursuitPhase => Math.Max(0, State.chaseElapsed - PursuitHeadStart) % 9;
        public bool WindingUp => State.chaseElapsed >= PursuitHeadStart && !Distracted && PursuitPhase >= 4 && PursuitPhase < 5.5;
        public bool Rushing => State.chaseElapsed >= PursuitHeadStart && !Distracted && PursuitPhase >= 5.5 && PursuitPhase < 7;
        public CampaignState State { get; private set; } = new CampaignState();
        public bool Terminal => State.chapter == EscapeChapter.Won || State.chapter == EscapeChapter.Failed;
        public double Remaining => State.chapter == EscapeChapter.SafeRoom ? Math.Max(0, 180 - State.roomTime) : Math.Max(0, State.chapter == EscapeChapter.Search
            ? SearchDuration - State.elapsed : ChaseDuration - State.chaseElapsed);
        public bool Swarming => State.chapter == EscapeChapter.Search && State.elapsed >= 135 && State.elapsed < 139;
        public bool Silent => State.chapter == EscapeChapter.Search && State.elapsed >= 132 && State.elapsed < 135;

        public void Begin(int heartsA, int heartsB, Random random)
        {
            State = new CampaignState { chapter = EscapeChapter.Search, heartsA = heartsA, heartsB = heartsB,
                code = new[] { random.Next(1, 10), random.Next(1, 10), random.Next(1, 10) } };
        }
        public void Restore(CampaignState state) => State = state ?? new CampaignState();
        public void Advance(double dt, float gateDistance = float.PositiveInfinity)
        {
            if (dt < 0 || double.IsNaN(dt) || double.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (State.chapter == EscapeChapter.SafeRoom)
            {
                State.roomTime += dt;
                if (State.roomTime >= 180) Fail("전기톱이 문을 뚫었습니다.");
                return;
            }
            if (State.chapter == EscapeChapter.Search)
            {
                State.elapsed = Math.Min(SearchDuration, State.elapsed + dt);
                if (State.elapsed >= 139 && !State.swarmHit)
                {
                    State.swarmHit = true;
                    State.heartsA = Math.Max(0, State.heartsA - 1);
                    State.heartsB = Math.Max(0, State.heartsB - 1);
                    if (State.heartsA == 0 || State.heartsB == 0) Fail("벌레 떼를 피하다 탁자에 부딪혔습니다. 팀의 체력이 소진되었습니다.");
                }
                if (State.elapsed >= SearchDuration && !Terminal) Fail("탐색 시간이 끝났습니다. 살인마가 방으로 돌아왔습니다.");
            }
            else if (State.chapter == EscapeChapter.Chase)
            {
                double before = State.chaseElapsed;
                State.chaseElapsed = Math.Min(ChaseDuration, before + dt);
                if (!State.gateOpen && State.powerRelays == 3)
                {
                    double overlap = Math.Max(0, Math.Min(State.chaseElapsed, Math.Min(State.holdAUntil, State.holdBUntil)) - before);
                    State.gateProgress = overlap > 0 ? State.gateProgress + overlap : 0;
                    if (State.gateProgress >= 2 - 0.000001) State.gateOpen = true;
                }
                AdvancePursuer(before, State.chaseElapsed, gateDistance);
                if (State.chaseElapsed >= ChaseDuration) Fail("출구가 봉쇄되었습니다. 두 사람이 함께 탈출해야 합니다.");
            }
        }
        // Row 2 from column 1 and column 3 from row 1 share the same 1.
        public const string Grid = "8572" + "1316" + "6248" + "3795";
        public const string Horizontal = "1316", Vertical = "7149";
        public static readonly string[] ButtonLabels = { "파랑", "노랑", "빨강", "초록", "하양" };

        private bool EnterRoomCode(int bit, int action)
        {
            bool a = bit == 1;
            bool note = (State.openedCases & bit) != 0;
            if ((State.solvedLocks & bit) != 0 || (note && State.openedCases != 3)) return false;
            string input = a ? State.inputA : State.inputB;
            // Separate the case and exit commands so delayed key presses cannot cross stages.
            int first = note ? 40 : 30;
            if (action == 22)
            {
                if (input.Length == 0) return false;
                input = input.Substring(0, input.Length - 1);
            }
            else
            {
                int key = action - first;
                if (key < 0 || key > 9 || (!note && !a && (key < 1 || key > 5))) return false;
                input += (char)('0' + key);
                string answer = note ? (a ? Horizontal : Vertical) : (a ? "1664" : "43152");
                if (input.Length == answer.Length)
                {
                    if (input != answer)
                    {
                        if (a) State.mistakesA++; else State.mistakesB++;
                    }
                    else if (!note) State.openedCases |= bit;
                    else
                    {
                        State.solvedLocks |= bit;
                        if (State.solvedLocks == 3) State.chapter = EscapeChapter.Won;
                    }
                    input = "";
                }
            }
            if (a) State.inputA = input; else State.inputB = input;
            return true;
        }

        public bool Act(EscapeRole role, int action)
        {
            if (role != EscapeRole.HostA && role != EscapeRole.ParticipantB) return false;
            int bit = 1 << (int)role;
            if (State.chapter == EscapeChapter.SafeRoom)
            {
                return EnterRoomCode(bit, action);
            }
            if (State.chapter == EscapeChapter.Search)
            {
                if (Swarming) return false;
                if (action >= 0 && action < 3) { State.evidence |= 1 << action; return true; }
                if (action >= 3 && action < 6) { int i = action - 3; State.entry[i] = (State.entry[i] + 1) % 10; return true; }
                if (action == 6 && State.evidence == 7 && State.entry[0] == State.code[0] &&
                    State.entry[1] == State.code[1] && State.entry[2] == State.code[2])
                { State.chapter = EscapeChapter.Chase; return true; }
            }
            else if (State.chapter == EscapeChapter.Chase)
            {
                if (action == 17)
                {
                    if(role==EscapeRole.HostA) State.holdAUntil=0;
                    else State.holdBUntil=0;
                    if(!State.gateOpen)State.gateProgress=0;
                    return true;
                }
                if (action == 13 && role == EscapeRole.HostA && (State.powerRelays & 1) == 0)
                { State.powerRelays |= 1; return true; }
                if (action == 14 && role == EscapeRole.ParticipantB && (State.powerRelays & 2) == 0)
                { State.powerRelays |= 2; return true; }
                if ((action == 15 || action == 16) && !Distracted)
                {
                    int device = 1 << (action - 15);
                    if ((State.distractions & device) != 0) return false;
                    State.distractions |= device; State.activeDistraction = action;
                    State.distractionUntil = State.chaseElapsed + DistractionDuration;
                    return true;
                }
                if (State.gateOpen && (action == 7 || action == 8)) return false;
                if (State.powerRelays != 3 && (action == 7 || action == 8)) return false;
                if (action == 7 && role == EscapeRole.HostA) { State.holdAUntil = State.chaseElapsed + .30; return true; }
                if (action == 8 && role == EscapeRole.ParticipantB) { State.holdBUntil = State.chaseElapsed + .30; return true; }
                if (action == 9 && State.gateOpen && State.lifted == 0)
                { State.braceRole = (int)role; State.braceUntil = State.chaseElapsed + .5; return true; }
                if (action == 10 && State.gateOpen && (State.lifted & bit) == 0 &&
                    (State.ropeDown || (State.braceUntil > State.chaseElapsed && State.braceRole >= 0 && State.braceRole != (int)role)))
                {
                    if(State.ropeDown) State.ropeClimber=(int)role;
                    State.lifted |= bit;
                    if (role == EscapeRole.HostA) State.liftAtA = State.chaseElapsed; else State.liftAtB = State.chaseElapsed;
                    return true;
                }
                if ((State.lifted & bit) != 0 && State.chaseElapsed - (role == EscapeRole.HostA ? State.liftAtA : State.liftAtB) < (State.ropeClimber==(int)role ? MultiEscapeWalk.RopeDuration : 1.4)) return false;
                if (action == 11 && (State.lifted & bit) != 0) { State.ropeDown = true; return true; }
                if (action == 12 && State.lifted == 3)
                { State.exited |= bit; if (State.exited == 3) State.chapter = EscapeChapter.SafeRoom; return true; }
            }
            return false;
        }
        private void AdvancePursuer(double from, double to, float gateDistance)
        {
            double time = Math.Max(from, PursuitHeadStart);
            while (time < to - 0.0000001)
            {
                double phase = (time - PursuitHeadStart) % 9;
                double boundary = phase < 4 ? 4 : phase < 5.5 ? 5.5 : phase < 7 ? 7 : 9;
                double end = Math.Min(to, time + boundary - phase);
                double speed = phase < 4 ? 2.92 : phase < 5.5 ? 1.2 : phase < 7 ? 4.72 : 2.23;
                if (time < State.distractionUntil)
                { end = Math.Min(end, State.distractionUntil); speed = .45; }
                double duration = end - time;
                if (!State.gateOpen)
                {
                    double approach = Math.Max(0, gateDistance - State.killerDistance) / speed;
                    if (approach < duration)
                    {
                        State.killerDistance = gateDistance;
                        double blocked = duration - approach;
                        if (time >= State.distractionUntil)
                        {
                            double needed = Math.Max(0, GateBreachDuration - State.gateBreach);
                            State.gateBreach = Math.Min(GateBreachDuration, State.gateBreach + blocked);
                            if (blocked >= needed)
                            {
                                State.gateOpen = State.gateForced = true;
                                State.killerDistance += (float)((blocked - needed) * speed);
                            }
                        }
                    }
                    else State.killerDistance += (float)(duration * speed);
                }
                else State.killerDistance += (float)(duration * speed);
                time = end;
            }
        }
        public void Fail(string reason)
        {
            if (Terminal) return;
            State.failure = reason;
            State.chapter = EscapeChapter.Failed;
        }
    }
}
