using System;

namespace FacilityEscape
{
    public enum TeamResult { None, GameOver, Clear }

    [Serializable]
    public sealed class MultiEscapeSnapshot
    {
        public LockColor[] colors;
        public DialSymbol[] symbols;
        public int[] dials;
        public EscapeStage stage;
        public int heartsA, heartsB, progress, maxHearts;
        public double elapsed, nextShock, lockedUntil, duration, damageInterval, lockout;
        public int round, wrong, shocks, teamDeaths;
        public TeamResult result;
        public long sequence;
        public bool mistakeDamage;
        public CampaignState campaign;
    }
}
