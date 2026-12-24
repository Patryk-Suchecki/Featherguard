using System.Collections.Generic;
using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class StatusCatalog
    {
        public static (Dictionary<string, StatusDefinition> Statuses, StatusVisuals[] Visuals) Build(Seeder seeder, PresentationAssets art)
        {
            var statuses = new Dictionary<string, StatusDefinition>();
            var visuals = new List<StatusVisuals>();

            void Add(string id, string name, string announcement, Color tint, string icon, bool harmful, params StatusBehaviour[] behaviours) =>
                AddFull(id, name, announcement, tint, icon, harmful, 1, 0f, behaviours);

            void AddStacking(string id, string name, string announcement, Color tint, string icon, bool harmful, int maxStacks, params StatusBehaviour[] behaviours) =>
                AddFull(id, name, announcement, tint, icon, harmful, maxStacks, 0f, behaviours);

            void AddFull(string id, string name, string announcement, Color tint, string icon, bool harmful, int maxStacks, float sink, params StatusBehaviour[] behaviours)
            {
                var status = seeder.Seed<StatusDefinition>($"{ContentPaths.Statuses}/{id}.asset", s =>
                {
                    s.displayName = name;
                    s.announcement = announcement;
                    s.harmful = harmful;
                    s.stacking = maxStacks > 1 ? StatusStacking.Stack : StatusStacking.Refresh;
                    s.maxStacks = maxStacks;
                    s.behaviours = behaviours;
                });
                statuses[id] = status;
                visuals.Add(seeder.Seed<StatusVisuals>($"{ContentPaths.StatusVisuals}/{id}.asset", v =>
                {
                    v.tint = tint;
                    v.sink = sink;
                }, v =>
                {
                    v.status = status;
                    v.icon = art.Icon(icon);
                }));
            }

            StatusBehaviour Modify(StatType stat, float add = 0f, float multiply = 0f) => new ModifyStats { modifiers = new[] { new StatModifier(stat, add, multiply) } };

            Add("Shield", "Shield", "Shielded", new Color(0.3f, 0.6f, 1f), "Shield", false, new AbsorbDamage());
            Add("Empower", "Empower", "Empowered!", new Color(1f, 0.55f, 0.15f), "Empower", false, Modify(StatType.Damage, multiply: 0.25f));
            Add("Poison", "Poison", "Poisoned", new Color(0.4f, 0.85f, 0.25f), "Poison", true, new DamageOverTime());
            Add("Stun", "Stun", "Stunned!", new Color(1f, 0.85f, 0.2f), "Stun", true, new SkipTurn());
            Add("Weaken", "Weaken", "Weakened", new Color(0.65f, 0.4f, 0.9f), "Weaken", true, Modify(StatType.Damage, multiply: -0.3f));
            Add("Taunt", "Taunt", "Taunting", new Color(0.95f, 0.3f, 0.3f), "Taunt", false, new ForceTargeting());
            Add("Bleed", "Bleed", "Bleeding", new Color(0.75f, 0.1f, 0.12f), "Lifesteal", true, new DamageOverTime());
            AddStacking("Burn", "Burn", "Burning", new Color(1f, 0.5f, 0.1f), "Rage", true, 5, new DamageOverTime());
            Add("Freeze", "Freeze", "Frozen", new Color(0.55f, 0.85f, 1f), "Defense", true, Modify(StatType.DamageTaken, multiply: 0.3f), new ActLast());
            Add("Curse", "Curse", "Cursed", new Color(0.45f, 0.2f, 0.55f), "Weaken", true, Modify(StatType.Damage, multiply: -0.3f));
            Add("Mark", "Mark", "Marked", new Color(1f, 0.8f, 0.25f), "Crit", true, Modify(StatType.CritChanceTaken, add: 0.5f), new ConsumeOnCriticalHit());
            Add("Thorns", "Thorns", "Thorns!", new Color(0.45f, 0.72f, 0.28f), "Defense", false, new Retaliate());
            Add("Sparks", "Sparks", "Sparking!", new Color(0.6f, 0.82f, 1f), "Stun", false, new Retaliate
            {
                onAttacker = new StatusApplication { status = statuses["Stun"], turns = 1, chance = 0.3f },
            });
            Add("Warded", "Warded", "Warded", new Color(0.75f, 0.92f, 1f), "Defense", false, new BlockStatuses { harmful = true });
            Add("Grounded", "Grounded", "Grounded", new Color(0.55f, 0.65f, 1f), "Defense", false, new BlockStatuses { statuses = new[] { statuses["Stun"] } });
            Add("Might", "Might", "Mighty!", new Color(1f, 0.45f, 0.2f), "Empower", false, Modify(StatType.Damage, multiply: 0.3f));
            Add("Hallowed", "Hallowed", "Hallowed", new Color(1f, 0.85f, 0.45f), "Heal", false, new BlockStatuses { statuses = new[] { statuses["Burn"] } });
            Add("Oath", "Blood Oath", "Sworn in blood!", new Color(0.7f, 0.08f, 0.1f), "Empower", false, Modify(StatType.Damage, multiply: 0.5f));
            Add("Shadow", "Shadow", "In shadow", new Color(0.35f, 0.25f, 0.5f), "Defense", false, new Evade(), new Retaliate());
            Add("IronWall", "Iron Wall", "Iron Wall!", new Color(0.6f, 0.68f, 0.8f), "Shield", false, new AbsorbDamage(), new ShatterBack { damage = 20 });
            Add("Taunted", "Taunted", "Taunted!", new Color(1f, 0.45f, 0.3f), "Taunt", true, new AimAtSource());
            Add("Inspired", "Inspired", "Inspired!", new Color(1f, 0.68f, 0.2f), "Empower", false, Modify(StatType.Damage, multiply: 0.6f));
            Add("Broken", "Broken", "Broken!", new Color(0.85f, 0.35f, 0.3f), "Weaken", true, Modify(StatType.DamageTaken, multiply: 0.25f));
            Add("Veiled", "Veiled", "Veiled", new Color(0.6f, 0.72f, 0.95f), "Defense", false, new Hide());
            Add("Breathless", "Breathless", "Breathless!", new Color(0.7f, 0.3f, 0.32f), "Weaken", true, Modify(StatType.RageGain, multiply: -1f));
            Add("Sacked", "In the Sack", "In the sack!", new Color(0.55f, 0.42f, 0.25f), "Stun", true, new SkipTurn(), new Hide(), new LeaveField(), new EndWithSource());
            AddMarshes();
            return (statuses, visuals.ToArray());

            void AddMarshes()
            {
                AddFull("Submerged", "Submerged", "Under the water!", new Color(0.25f, 0.45f, 0.5f), "Defense", false, 1, 0.7f, new Hide(), Modify(StatType.Damage, multiply: 0.8f), new ConsumeOnAttack());
                Add("Astray", "Led Astray", "Led astray!", new Color(0.56f, 0.88f, 0.78f), "Weaken", true, new Misdirect(), new ConsumeOnAttack());
                Add("Asleep", "Asleep", "Asleep...", new Color(0.6f, 0.6f, 0.9f), "Stun", true, new SkipTurn(), new ConsumeOnDamage());
                Add("Bargain", "Devil's Bargain", "It's a deal!", new Color(0.85f, 0.3f, 0.1f), "Rage", true, Modify(StatType.Damage, multiply: 0.5f), Modify(StatType.DamageTaken, multiply: 0.5f));
            }
        }
    }
}
