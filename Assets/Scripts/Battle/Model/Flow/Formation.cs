using System.Collections.Generic;
using System.Linq;

namespace Featherguard.Battle
{
    public sealed class Formation
    {
        readonly Squad squad;
        readonly int slotCount;

        public Formation(Squad squad, int slotCount)
        {
            this.squad = squad;
            this.slotCount = slotCount;
        }

        public bool TryFindFree(int size, out int slot)
        {
            for (slot = 0; slot + size <= slotCount; slot++)
                if (!In(slot, size).Any(u => u.IsAlive))
                    return true;
            return false;
        }

        public List<BattleUnit> FallenIn(int slot, int size) => In(slot, size).Where(u => !u.IsAlive).ToList();

        IEnumerable<BattleUnit> In(int slot, int size) => squad.Where(u => u.Slot < slot + size && slot < u.Slot + u.SlotSize);
    }
}
