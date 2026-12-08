using System;
using System.Collections.Generic;

namespace EcoSphere
{
    // Reserve ammo held beside the cannon: a line of types, chamber 0 first, feeding the cannon. The ring turns one step at a time:
    // cannon -> last chamber, chamber 0 -> cannon, every other chamber moves one place toward the cannon. A sphere pushed back
    // into the line (Push: the cannon's sphere when a power-up takes its place) goes to chamber 0 and every chamber moves one place
    // back; one pushed past the last chamber waits, unseen, behind it and comes forward as the line advances.
    public sealed class AmmoRing
    {
        public const int MaximumChambers = 4;
        public delegate bool Source(out int type);

        readonly List<int> chambers = new List<int>(MaximumChambers);
        public int ChamberCount { get; }
        // The types in the chambers (the line's first ChamberCount).
        public IReadOnlyList<int> Chambers => chambers.Count <= ChamberCount ? chambers : chambers.GetRange(0, ChamberCount);
        // The whole line: the chambers, then any waiting behind the last one.
        public IReadOnlyList<int> Line => chambers;

        public AmmoRing(int chamberCount)
        {
            if (chamberCount < 0 || chamberCount > MaximumChambers)
                throw new ArgumentOutOfRangeException(nameof(chamberCount));
            ChamberCount = chamberCount;
        }

        // Tops the ring up to its chamber count. Returns false if the source ran dry.
        public bool Fill(Source source)
        {
            while (chambers.Count < ChamberCount)
            {
                if (!source(out int type)) return false;
                chambers.Add(type);
            }
            return true;
        }

        // Supplies the next cannon type: the front of the line, refilled from the source when nothing waits behind the chambers.
        // Without chambers (and nothing pushed back) the source loads the cannon directly.
        public bool TryAdvance(Source source, out int cannon)
        {
            cannon = default;
            if (ChamberCount == 0 && chambers.Count == 0) return source(out cannon);
            if (!Fill(source)) return false;
            bool refill = chambers.Count <= ChamberCount;
            int refillType = default;
            if (refill && !source(out refillType)) return false;
            cannon = chambers[0];
            chambers.RemoveAt(0);
            if (refill) chambers.Add(refillType);
            return true;
        }

        // Puts a type back at the front of the line (chamber 0); everything behind it moves one place back.
        public void Push(int type) => chambers.Insert(0, type);

        // Undoes a Push: takes the front of the line back out (every sphere behind it moves one place forward). False when empty.
        public bool TakeFront(out int type)
        {
            type = default;
            if (chambers.Count == 0) return false;
            type = chambers[0]; chambers.RemoveAt(0);
            return true;
        }

        // Puts back a whole line saved earlier (Time Warp).
        public void Restore(IEnumerable<int> line) { chambers.Clear(); chambers.AddRange(line); }

        // Turns the ring one step: the current cannon type goes to the last chamber (ahead of any waiting behind it).
        public int Rotate(int cannon)
        {
            if (ChamberCount == 0 || chambers.Count == 0) return cannon;
            int next = chambers[0];
            chambers.RemoveAt(0);
            chambers.Insert(Math.Min(chambers.Count, ChamberCount - 1), cannon);
            return next;
        }

        // Replaces held types the board no longer contains, anywhere in the line. Returns the indices that changed.
        public List<int> ReplaceWhere(Func<int, bool> absent, Source source)
        {
            var replaced = new List<int>();
            for (int i = 0; i < chambers.Count; i++)
            {
                if (!absent(chambers[i]) || !source(out int type)) continue;
                chambers[i] = type;
                replaced.Add(i);
            }
            return replaced;
        }
    }
}
