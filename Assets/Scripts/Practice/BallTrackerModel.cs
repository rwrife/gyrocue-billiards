using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace GyroCue.Practice
{
    /// <summary>
    /// Read-only view of which numbered balls are still on the table, grouped for the
    /// expanded-display ball tracker. It derives everything from an on-table query, so it
    /// works for practice (active balls) and for <see cref="EightBallRules"/> alike.
    /// </summary>
    public sealed class BallTrackerSnapshot
    {
        private BallTrackerSnapshot(IList<int> solids, IList<int> stripes, bool eightOnTable)
        {
            SolidsOnTable = new ReadOnlyCollection<int>(solids);
            StripesOnTable = new ReadOnlyCollection<int>(stripes);
            EightBallOnTable = eightOnTable;
        }

        /// <summary>Solid numbers (1–7) still on the table, ascending.</summary>
        public IReadOnlyList<int> SolidsOnTable { get; }

        /// <summary>Stripe numbers (9–15) still on the table, ascending.</summary>
        public IReadOnlyList<int> StripesOnTable { get; }

        public bool EightBallOnTable { get; }

        public int RemainingSolids => SolidsOnTable.Count;

        public int RemainingStripes => StripesOnTable.Count;

        public int TotalObjectBallsOnTable => RemainingSolids + RemainingStripes + (EightBallOnTable ? 1 : 0);

        public static BallTrackerSnapshot Build(Func<int, bool> isBallOnTable)
        {
            if (isBallOnTable == null)
            {
                throw new ArgumentNullException(nameof(isBallOnTable));
            }

            var solids = new List<int>();
            var stripes = new List<int>();
            for (var number = EightBallBall.FirstObjectBallNumber; number <= EightBallBall.LastObjectBallNumber; number++)
            {
                if (number == EightBallBall.EightBallNumber || !isBallOnTable(number))
                {
                    continue;
                }

                if (EightBallBall.GroupFor(number) == EightBallGroup.Solids)
                {
                    solids.Add(number);
                }
                else
                {
                    stripes.Add(number);
                }
            }

            return new BallTrackerSnapshot(solids, stripes, isBallOnTable(EightBallBall.EightBallNumber));
        }

        public static BallTrackerSnapshot FromRules(EightBallRules rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            return Build(rules.IsBallOnTable);
        }

        /// <summary>Balls a player in <paramref name="group"/> still needs before the 8; empty when unassigned.</summary>
        public IReadOnlyList<int> RemainingFor(EightBallGroup group)
        {
            switch (group)
            {
                case EightBallGroup.Solids:
                    return SolidsOnTable;
                case EightBallGroup.Stripes:
                    return StripesOnTable;
                default:
                    return Array.Empty<int>();
            }
        }

        /// <summary>True once a grouped player has cleared their group and may shoot the 8.</summary>
        public bool IsOnTheEight(EightBallGroup group)
        {
            return (group == EightBallGroup.Solids || group == EightBallGroup.Stripes) &&
                RemainingFor(group).Count == 0 &&
                EightBallOnTable;
        }
    }

    /// <summary>One finished stroke as shown in the shot-history list.</summary>
    public readonly struct ShotHistoryEntry
    {
        public ShotHistoryEntry(
            int shotNumber,
            IEnumerable<int> pocketedBallNumbers,
            bool cueBallScratched,
            bool miscued)
        {
            ShotNumber = shotNumber;
            var pocketed = new List<int>();
            if (pocketedBallNumbers != null)
            {
                foreach (var number in pocketedBallNumbers)
                {
                    if (EightBallBall.IsObjectBall(number) && !pocketed.Contains(number))
                    {
                        pocketed.Add(number);
                    }
                }
            }

            pocketed.Sort();
            PocketedBallNumbers = new ReadOnlyCollection<int>(pocketed);
            CueBallScratched = cueBallScratched;
            Miscued = miscued;
        }

        public int ShotNumber { get; }

        /// <summary>Distinct object balls pocketed on this stroke, ascending.</summary>
        public IReadOnlyList<int> PocketedBallNumbers { get; }

        public bool CueBallScratched { get; }

        public bool Miscued { get; }

        /// <summary>Short line for the side panel, e.g. "3: sank 2, 11 · scratch".</summary>
        public string Summary
        {
            get
            {
                var text = new StringBuilder();
                text.Append(ShotNumber).Append(": ");
                var pocketed = PocketedBallNumbers ?? Array.Empty<int>();
                if (pocketed.Count == 0)
                {
                    text.Append("no balls");
                }
                else
                {
                    text.Append("sank ");
                    for (var i = 0; i < pocketed.Count; i++)
                    {
                        if (i > 0)
                        {
                            text.Append(", ");
                        }

                        text.Append(pocketed[i]);
                    }
                }

                if (Miscued)
                {
                    text.Append(" · miscue");
                }

                if (CueBallScratched)
                {
                    text.Append(" · scratch");
                }

                return text.ToString();
            }
        }
    }

    /// <summary>Bounded, newest-first list of recent strokes for the shot-history panel.</summary>
    public sealed class ShotHistoryLog
    {
        public const int DefaultCapacity = 8;

        private readonly List<ShotHistoryEntry> entries = new List<ShotHistoryEntry>();

        public ShotHistoryLog(int capacity = DefaultCapacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            Capacity = capacity;
            Entries = entries.AsReadOnly();
        }

        public int Capacity { get; }

        /// <summary>Newest stroke first; never longer than <see cref="Capacity"/>.</summary>
        public IReadOnlyList<ShotHistoryEntry> Entries { get; }

        public event Action Changed;

        public void Add(ShotHistoryEntry entry)
        {
            entries.Insert(0, entry);
            if (entries.Count > Capacity)
            {
                entries.RemoveAt(entries.Count - 1);
            }

            Changed?.Invoke();
        }

        public void Clear()
        {
            if (entries.Count == 0)
            {
                return;
            }

            entries.Clear();
            Changed?.Invoke();
        }
    }
}
