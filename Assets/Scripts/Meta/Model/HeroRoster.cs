using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;

namespace Featherguard.Meta
{
    public enum PartyChange { Added, Removed, PartyFull, NotJoined }

    public sealed class HeroRoster
    {
        public const int PartySize = 3;

        readonly SaveData data;
        readonly ISaveStore store;
        readonly List<UnitDefinition> joined;
        readonly List<UnitDefinition> party = new();

        public IReadOnlyList<UnitDefinition> All { get; }
        public IReadOnlyList<UnitDefinition> Heroes => joined;
        public int Seats { get; }
        public IReadOnlyList<UnitDefinition> Party => party;
        public bool IsPartyComplete => party.Count == PartySize;

        public HeroRoster(IReadOnlyList<UnitDefinition> heroes, int starting, int seats, SaveData data, ISaveStore store)
        {
            All = heroes.Where(h => h != null).ToList();
            Seats = seats;
            this.data = data;
            this.store = store;

            joined = All.Take(starting)
                .Concat(data.heroes.Select(id => All.FirstOrDefault(h => h.name == id)).Where(h => h != null))
                .Distinct().Take(seats).ToList();

            foreach (var id in data.party)
            {
                var hero = joined.FirstOrDefault(h => h.name == id);
                if (hero != null && !party.Contains(hero) && party.Count < PartySize)
                    party.Add(hero);
            }
            if (party.Count == 0)
                party.AddRange(joined.Take(PartySize));
        }

        public UnitDefinition AtSeat(int seat) => seat >= 0 && seat < joined.Count ? joined[seat] : null;

        public static bool HasJoined(UnitDefinition hero, SaveData data) => data.heroes.Contains(hero.name);

        public bool HasJoined(UnitDefinition hero) => joined.Contains(hero);

        public bool InParty(UnitDefinition hero) => party.Contains(hero);

        public bool Join(UnitDefinition hero)
        {
            if (!All.Contains(hero) || HasJoined(hero) || joined.Count >= Seats) return false;
            joined.Add(hero);
            data.heroes.Add(hero.name);
            store.Save(data);
            return true;
        }

        public void JoinAll()
        {
            foreach (var hero in All)
                Join(hero);
        }

        public PartyChange Toggle(UnitDefinition hero)
        {
            if (!HasJoined(hero)) return PartyChange.NotJoined;
            if (party.Remove(hero))
            {
                Save();
                return PartyChange.Removed;
            }
            if (party.Count >= PartySize) return PartyChange.PartyFull;
            party.Add(hero);
            Save();
            return PartyChange.Added;
        }

        void Save()
        {
            data.party = party.Select(h => h.name).ToList();
            store.Save(data);
        }
    }
}
