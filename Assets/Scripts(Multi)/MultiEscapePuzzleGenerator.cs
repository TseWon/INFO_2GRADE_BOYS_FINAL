using System;

namespace FacilityEscape
{
    public static class MultiEscapePuzzleGenerator
    {
        // Rows in the printed host manual, indexed by device count minus three.
        private static readonly LockColor[][] Colors = {
            new[] { LockColor.Red, LockColor.Blue, LockColor.Green },
            new[] { LockColor.Yellow, LockColor.Red, LockColor.Green, LockColor.Blue },
            new[] { LockColor.Green, LockColor.Red, LockColor.Blue, LockColor.White, LockColor.Yellow }
        };
        private static readonly DialSymbol[][] Symbols = {
            new[] { DialSymbol.Diamond, DialSymbol.Square, DialSymbol.Circle },
            new[] { DialSymbol.Circle, DialSymbol.Star, DialSymbol.Diamond, DialSymbol.Square },
            new[] { DialSymbol.Diamond, DialSymbol.Star, DialSymbol.Cross, DialSymbol.Circle, DialSymbol.Square }
        };

        public static void Generate(Random random, out LockColor[] colors, out DialSymbol[] symbols)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            colors = (LockColor[])Colors[random.Next(Colors.Length)].Clone();
            symbols = (DialSymbol[])Symbols[random.Next(Symbols.Length)].Clone();
        }
    }
}
