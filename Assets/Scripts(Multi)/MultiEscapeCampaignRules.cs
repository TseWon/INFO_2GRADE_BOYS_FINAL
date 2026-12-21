using System;

namespace FacilityEscape
{
    public enum EscapeChapter { Chair, Search, Chase, Won, Failed, SafeRoom }

    [Serializable]
    public sealed class CampaignState
    {
        public EscapeChapter chapter;
        public double roomTime;
        public bool unlocked;
        public int notes, cards;
        public string cardA = "", cardB = "";
        public string digits = "";
        public int mistakes;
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
        public bool Act(EscapeRole role, int action)
        {
            if (role != EscapeRole.Blindfolded && role != EscapeRole.Observer) return false;
            int bit = 1 << (int)role;
            if (State.chapter == EscapeChapter.SafeRoom)
            {
                if (action == 20) { State.notes |= bit; return true; }
                if ((State.notes & bit) == 0) return false;
                if ((State.cards & bit) == 0)
                {
                    bool a = role == EscapeRole.Blindfolded;
                    if (action != 22 && (action < 30 || action > 39)) return false;
                    string input = action == 22 ? "" : (a ? State.cardA : State.cardB) + (action - 30);
                    if (input.Length == 2)
                    {
                        if (input == (a ? "53" : "86")) State.cards |= bit;
                        else State.mistakes++;
                        input = "";
                    }
                    if (a) State.cardA = input;
                    else State.cardB = input;
                    return true;
                }
                if (State.cards != 3) return false;
                if (State.unlocked)
                {
                    if (role != EscapeRole.Observer || action != 21) return false;
                    State.chapter = EscapeChapter.Won;
                    return true;
                }
                if (role != EscapeRole.Blindfolded) return false;
                if (action == 22) { State.digits = ""; return true; }
                if (action < 30 || action > 39) return false;
                State.digits += (action - 30).ToString();
                if (State.digits.Length == 4)
                {
                    State.unlocked = State.digits == "6582";
                    if (!State.unlocked) { State.mistakes++; State.digits = ""; }
                }
                return true;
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
                if (action == 13 && role == EscapeRole.Blindfolded && (State.powerRelays & 1) == 0)
                { State.powerRelays |= 1; return true; }
                if (action == 14 && role == EscapeRole.Observer && (State.powerRelays & 2) == 0)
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
                if (action == 7 && role == EscapeRole.Blindfolded) { State.holdAUntil = State.chaseElapsed + .5; return true; }
                if (action == 8 && role == EscapeRole.Observer) { State.holdBUntil = State.chaseElapsed + .5; return true; }
                if (action == 9 && State.gateOpen && State.lifted == 0)
                { State.braceRole = (int)role; State.braceUntil = State.chaseElapsed + .5; return true; }
                if (action == 10 && State.gateOpen && (State.lifted & bit) == 0 &&
                    (State.ropeDown || (State.braceUntil > State.chaseElapsed && State.braceRole >= 0 && State.braceRole != (int)role)))
                {
                    State.lifted |= bit;
                    if (role == EscapeRole.Blindfolded) State.liftAtA = State.chaseElapsed; else State.liftAtB = State.chaseElapsed;
                    return true;
                }
                if ((State.lifted & bit) != 0 && State.chaseElapsed - (role == EscapeRole.Blindfolded ? State.liftAtA : State.liftAtB) < 1.4) return false;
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
                double speed = phase < 4 ? 2.35 : phase < 5.5 ? 1.1 : phase < 7 ? 3.8 : 1.8;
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
