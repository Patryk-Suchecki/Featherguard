namespace Featherguard.Battle
{
    public interface ISummoner
    {
        bool HasRoomFor(UnitDefinition definition);
        bool TrySummon(UnitDefinition definition);
    }

    public sealed class WaveSpawner : ISummoner
    {
        readonly BattleState state;
        readonly BattleSetup setup;
        readonly Formation formation;

        public int WaveIndex { get; private set; } = -1;
        public int WaveCount => setup.Encounter.waves.Length;
        public bool HasNextWave => WaveIndex + 1 < WaveCount;

        public WaveSpawner(BattleState state, BattleSetup setup)
        {
            this.state = state;
            this.setup = setup;
            formation = new Formation(state.Enemies, state.Rules.enemySlotCount);
        }

        public void SpawnNext()
        {
            WaveIndex++;
            state.Log.Emit(new WaveStarted
            {
                Encounter = setup.Encounter,
                Wave = WaveIndex,
                Waves = WaveCount,
                EncounterNumber = setup.EncounterNumber,
                EncounterCount = setup.EncounterCount,
                Elite = setup.Elite,
            });
            foreach (var fallen in state.Enemies.Snapshot())
                state.Remove(fallen);

            foreach (var enemy in setup.Encounter.waves[WaveIndex].enemies)
                if (formation.TryFindFree(enemy.slotSize, out int slot))
                    Spawn(enemy, slot, false);
            state.Log.Emit(new WaveSpawned());
        }

        public bool HasRoomFor(UnitDefinition definition) => formation.TryFindFree(definition.slotSize, out _);

        public bool TrySummon(UnitDefinition definition)
        {
            if (!formation.TryFindFree(definition.slotSize, out int slot)) return false;
            foreach (var fallen in formation.FallenIn(slot, definition.slotSize))
                state.Remove(fallen);
            Spawn(definition, slot, true);
            return true;
        }

        void Spawn(UnitDefinition definition, int slot, bool summoned)
        {
            var scaling = new[]
            {
                new StatModifier(StatType.MaxHealth, multiply: setup.EnemyHealthScale - 1f),
                new StatModifier(StatType.Damage, multiply: setup.EnemyDamageScale - 1f),
            };
            state.Spawn(definition, slot, scaling, null, summoned);
        }
    }
}
