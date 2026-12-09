using System;
using System.Collections.Generic;

namespace VillageScroll
{
    public enum BondLevel { Low, Medium, High }
    public enum ChangePattern { BothUp, AUpBDown, ADownBUp, BothDown }

    [Serializable]
    public sealed class VillagerConfig
    {
        public string name = "Villager";
        public int charisma = 3;
        public VillagerConfig() { }
        public VillagerConfig(string name, int charisma)
        { this.name = name; this.charisma = charisma; }
    }

    [Serializable]
    public sealed class VillageRules
    {
        public int initialAffection = 15; // Self only. Other villagers start with random affection.
        public int minAffection = 0;
        public int maxAffection = 30;
        public int lowMax = 9;
        public int highMin = 21;
        public int diceMin = 1;
        public int diceMax = 6;

        public string Validate()
        {
            if (minAffection >= maxAffection) return "Min Affection must be less than Max Affection.";
            if (initialAffection < minAffection || initialAffection > maxAffection)
                return "Initial Affection must be inside the affection limits.";
            if (lowMax < minAffection || highMin > maxAffection || (long)highMin - lowMax < 2)
                return "Use Min <= Low Max < High Min <= Max, with at least one Medium value.";
            if (diceMin > diceMax || diceMax == int.MaxValue)
                return "Dice Min must be <= Dice Max; Dice Max must be below Int32.MaxValue.";
            return null;
        }

        public VillageRules Copy() { return (VillageRules)MemberwiseClone(); }
        public BondLevel Level(int value)
        { return value <= lowMax ? BondLevel.Low : value >= highMin ? BondLevel.High : BondLevel.Medium; }
        public int Clamp(long value)
        { return (int)Math.Max(minAffection, Math.Min((long)maxAffection, value)); }
    }

    public struct Cell : IEquatable<Cell>
    {
        public int Row { get; private set; }
        public int Column { get; private set; }
        public int Index { get { return Row * 3 + Column; } }
        public Cell(int row, int column)
        {
            if (row < 0 || row > 2 || column < 0 || column > 2)
                throw new ArgumentOutOfRangeException("Cell must be inside the 3 x 3 village.");
            Row = row; Column = column;
        }
        public bool Equals(Cell other) { return Row == other.Row && Column == other.Column; }
        public override bool Equals(object obj) { return obj is Cell && Equals((Cell)obj); }
        public override int GetHashCode() { return Index; }
        public override string ToString() { return "(" + Row + ", " + Column + ")"; }
    }

    public sealed class VillagerState
    {
        public string Name { get; private set; }
        public int Charisma { get; private set; }
        public Cell Position { get; internal set; }
        internal VillagerState(VillagerConfig config, Cell position)
        { Name = config.name; Charisma = config.charisma; Position = position; }
    }

    public sealed class Encounter
    {
        public int Day, A, B, Dice, BeforeAB, BeforeBA, AfterAB, AfterBA;
        public long RawDeltaAB, RawDeltaBA;
        public Cell Position;
        public BondLevel LevelAB, LevelBA;
        public ChangePattern Pattern;
        public long ActualDeltaAB { get { return (long)AfterAB - BeforeAB; } }
        public long ActualDeltaBA { get { return (long)AfterBA - BeforeBA; } }
        public int TemplateIndex { get { return ((int)LevelAB * 3 + (int)LevelBA) * 4 + (int)Pattern; } }
    }

    public sealed class DayResult
    {
        public int Day { get; private set; }
        public IReadOnlyList<Encounter> Events { get; private set; }
        internal DayResult(int day, List<Encounter> events)
        { Day = day; Events = events.AsReadOnly(); }
    }

    // Independent of Unity: can be reused with a Canvas, UI Toolkit, or a different view.
    public sealed class VillageSimulation
    {
        private readonly VillageRules rules;
        private readonly Random random;
        private readonly List<VillagerState> villagers = new List<VillagerState>();
        private readonly int[,] affection;
        public IReadOnlyList<VillagerState> Villagers { get; private set; }
        public int Day { get; private set; }

        public VillageSimulation(IList<VillagerConfig> configs, VillageRules rules, int seed)
        {
            if (rules == null) throw new ArgumentNullException("rules");
            string error = rules.Validate();
            if (error != null) throw new ArgumentException(error);
            if (configs == null || configs.Count == 0) throw new ArgumentException("Add at least one villager.");
            this.rules = rules.Copy(); // Fixed for this session; edits apply on Restart.
            random = new Random(seed);
            // Keep the existing movement and dice sequence intact for a given seed.
            var affectionRandom = new Random(seed ^ 0x51ED270B);
            long affectionRange = (long)this.rules.maxAffection - this.rules.minAffection + 1;
            affection = new int[configs.Count, configs.Count];
            for (int i = 0; i < configs.Count; i++)
            {
                var config = configs[i];
                if (config == null || string.IsNullOrWhiteSpace(config.name))
                    throw new ArgumentException("Every villager needs a name.");
                if (config.charisma < 1 || config.charisma > 6)
                    throw new ArgumentException("Charisma must be between 1 and 6.");
                villagers.Add(new VillagerState(config, new Cell(random.Next(3), random.Next(3))));
                // Draw each direction independently, once per simulation, including both limits.
                for (int j = 0; j < configs.Count; j++)
                {
                    affection[i, j] = i == j
                        ? this.rules.initialAffection
                        : (int)(this.rules.minAffection + (long)(affectionRandom.NextDouble() * affectionRange));
                }
            }
            Villagers = villagers.AsReadOnly();
        }

        public int GetAffection(int from, int to) { return affection[from, to]; }
        public BondLevel GetLevel(int from, int to) { return rules.Level(affection[from, to]); }

        public DayResult NextDay()
        {
            var destinations = new Cell[villagers.Count];
            for (int i = 0; i < villagers.Count; i++)
            {
                var moves = LegalMoves(villagers[i].Position);
                destinations[i] = moves[random.Next(moves.Count)];
            }
            return Advance(destinations, null);
        }

        // Deterministic entry point for tests or future scripted movement.
        // Exactly one destination per character; each must be stay or one orthogonal step.
        public DayResult Advance(IList<Cell> destinations, Func<int> roll)
        {
            if (destinations == null || destinations.Count != villagers.Count)
                throw new ArgumentException("Provide one destination per villager.");
            var cells = new List<int>[9];
            for (int i = 0; i < 9; i++) cells[i] = new List<int>();
            for (int i = 0; i < villagers.Count; i++)
            {
                Cell from = villagers[i].Position, to = destinations[i];
                if (Math.Abs(from.Row - to.Row) + Math.Abs(from.Column - to.Column) > 1)
                    throw new ArgumentException("Movement must stay or take one orthogonal step.");
                cells[to.Index].Add(i);
            }
            // Validate every roll before committing this day (no half-applied day on an error).
            var rolls = new int[9];
            for (int i = 0; i < 9; i++)
                if (cells[i].Count == 2)
                {
                    rolls[i] = roll == null ? random.Next(rules.diceMin, rules.diceMax + 1) : roll();
                    if (rolls[i] < rules.diceMin || rolls[i] > rules.diceMax)
                        throw new ArgumentOutOfRangeException("roll", "Roll outside the configured inclusive range.");
                }
            Day++;
            for (int i = 0; i < villagers.Count; i++) villagers[i].Position = destinations[i];
            var events = new List<Encounter>();
            // Row-major order, stable A/B roles by character-list index (never reorder by charisma).
            for (int i = 0; i < 9; i++)
            {
                if (cells[i].Count != 2) continue;
                int a = cells[i][0], b = cells[i][1], n = rolls[i];
                long deltaAB = (long)villagers[b].Charisma - n;
                long deltaBA = (long)villagers[a].Charisma - n;
                ChangePattern? pattern = Classify(deltaAB, deltaBA);
                if (!pattern.HasValue) continue;
                var e = new Encounter {
                    Day = Day, A = a, B = b, Dice = n, Position = destinations[a],
                    BeforeAB = affection[a, b], BeforeBA = affection[b, a],
                    LevelAB = rules.Level(affection[a, b]), LevelBA = rules.Level(affection[b, a]),
                    RawDeltaAB = deltaAB, RawDeltaBA = deltaBA, Pattern = pattern.Value,
                    AfterAB = rules.Clamp((long)affection[a, b] + deltaAB),
                    AfterBA = rules.Clamp((long)affection[b, a] + deltaBA)
                };
                affection[a, b] = e.AfterAB;
                affection[b, a] = e.AfterBA;
                events.Add(e);
            }
            return new DayResult(Day, events);
        }

        // Classify the raw formula BEFORE clamping. A cap must not erase an emotional event.
        public static ChangePattern? Classify(long deltaAB, long deltaBA)
        {
            if (deltaAB == 0 && deltaBA == 0) return null;
            int a = Math.Sign(deltaAB), b = Math.Sign(deltaBA);
            if (a == 0) a = b;
            if (b == 0) b = a;
            if (a > 0 && b > 0) return ChangePattern.BothUp;
            if (a > 0) return ChangePattern.AUpBDown;
            if (b > 0) return ChangePattern.ADownBUp;
            return ChangePattern.BothDown;
        }

        public static List<Cell> LegalMoves(Cell p)
        {
            var moves = new List<Cell> { p };
            if (p.Row > 0) moves.Add(new Cell(p.Row - 1, p.Column));
            if (p.Row < 2) moves.Add(new Cell(p.Row + 1, p.Column));
            if (p.Column > 0) moves.Add(new Cell(p.Row, p.Column - 1));
            if (p.Column < 2) moves.Add(new Cell(p.Row, p.Column + 1));
            return moves;
        }
    }
}
