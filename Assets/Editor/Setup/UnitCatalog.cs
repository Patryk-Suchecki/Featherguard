using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using UnityEditor;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class UnitCatalog
    {
        public static (Dictionary<string, UnitDefinition> Units, UnitVisuals[] Visuals) Build(Seeder seeder, IReadOnlyDictionary<string, AbilityDefinition> abilities, IReadOnlyDictionary<string, TalentTier[]> talents, PresentationAssets art)
        {
            var units = new Dictionary<string, UnitDefinition>();
            var visuals = new List<UnitVisuals>();

            void Add(string id, string name, Team team, int health, float height, float scale, string attack, string support, string special,
                System.Action<UnitDefinition> extra = null, string model = null, HeroClass heroClass = HeroClass.None)
            {
                model ??= id;
                var unit = seeder.Seed<UnitDefinition>($"{ContentPaths.Units}/{id}.asset", u =>
                {
                    u.displayName = name;
                    u.team = team;
                    u.heroClass = heroClass;
                    u.maxHealth = health;
                    u.attack = abilities[attack];
                    u.support = support != null ? abilities[support] : null;
                    u.special = special != null ? abilities[special] : null;
                    u.ai = new EnemyAiProfile();
                    u.boss = new BossProfile();
                    u.talents = talents.TryGetValue(id, out var tiers) ? tiers : new TalentTier[0];
                    extra?.Invoke(u);
                });
                units[id] = unit;
                visuals.Add(seeder.Seed<UnitVisuals>($"{ContentPaths.UnitVisuals}/{id}.asset", v =>
                {
                    v.height = height;
                    v.modelScale = scale;
                }, v =>
                {
                    v.unit = unit;
                    v.model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ContentPaths.Characters}/{model}.fbx");
                    v.portrait = art.Portrait(model);
                    v.animator = AnimatorBuilder.Build(model);
                }));
            }

            Add("Warrior", "Egon", Team.Heroes, 140, 1.45f, 1f, "WarriorAttack", "WarriorSupport", "WarriorSpecial", model: "Egon", heroClass: HeroClass.Warrior);
            Add("ThornWarden", "Wynn", Team.Heroes, 165, 1.6f, 1f, "ThornWardenAttack", "ThornWardenSupport", "ThornWardenSpecial", model: "Wynn", heroClass: HeroClass.Defender);
            Add("Healer", "Healer", Team.Heroes, 110, 1.4f, 1f, "HealerAttack", "HealerSupport", "HealerSpecial", model: "Owl", heroClass: HeroClass.Support);
            Add("Thundercaller", "Reina", Team.Heroes, 100, 1.45f, 1f, "ThundercallerAttack", "ThundercallerSupport", "ThundercallerSpecial", model: "Reina", heroClass: HeroClass.Mage);
            Add("Berserker", "Berserker", Team.Heroes, 125, 1.4f, 1.1f, "BerserkerAttack", "BerserkerSupport", "BerserkerSpecial", model: "Knight", heroClass: HeroClass.Warrior);
            Add("Assassin", "Assassin", Team.Heroes, 95, 1.4f, 0.95f, "AssassinAttack", "AssassinSupport", "AssassinSpecial", u => u.extraCritChance = 0.05f, model: "Archer", heroClass: HeroClass.Warrior);
            Add("Shielder", "Shielder", Team.Heroes, 150, 1.4f, 1.2f, "ShielderAttack", "ShielderSupport", "ShielderSpecial", model: "Knight", heroClass: HeroClass.Defender);
            Add("Grunt", "Thug", Team.Enemies, 80, 1.5f, 1f, "GruntAttack", null, null);
            Add("Shaman", "Shaman", Team.Enemies, 70, 1.5f, 1f, "ShamanAttack", "ShamanSupport", null);
            Add("Brute", "Brute", Team.Enemies, 170, 1.5f, 1.4f, "BruteAttack", null, null);
            Add("Spitter", "Spitter", Team.Enemies, 65, 1.5f, 1f, "SpitterAttack", null, null);
            Add("Guard", "Shieldbearer", Team.Enemies, 110, 1.5f, 1.1f, "GuardAttack", "GuardSupport", null);
            Add("Chieftain", "Chieftain", Team.Enemies, 460, 1.5f, 1.6f, "ChieftainAttack", null, "ChieftainSpecial", u =>
            {
                u.ai.specialEvery = 3;
                u.boss.enrageAt = 0.5f;
                u.boss.enrageSummons = new[] { units["Grunt"], units["Grunt"] };
            });
            Add("Bies", "Bies", Team.Enemies, 260, 2.26f, 1f, "BiesAttack", null, "BiesSpecial", u =>
            {
                u.ai.actionsPerTurn = 2;
                u.ai.specialEvery = 3;
            });
            Add("Wolf", "Wolf", Team.Enemies, 140, 1.1f, 1f, "WolfAttack", null, "WolfSpecial", u =>
            {
                u.ai.specialEvery = 3;
                u.ai.sharedSpecial = true;
            });
            Add("Klobuk", "Kłobuk", Team.Enemies, 800, 2.4f, 1f, "KlobukAttack", null, null, u => u.slotSize = 2);
            Add("Skrzat", "Skrzat", Team.Enemies, 100, 1.05f, 0.7f, "SkrzatAttack", null, null, model: "Grunt");
            AddRyeFields();
            AddMarshes();
            return (units, visuals.ToArray());

            void AddMarshes()
            {
                Add("DrownedMan", "Drowned Man", Team.Enemies, 160, 1.5f, 1.1f, "DrownedManAttack", null, "DrownedManSpecial", u =>
                {
                    u.ai.specialEvery = 3;
                    u.ai.firstSpecialAfter = 1;
                }, model: "Grunt");
                Add("Wisp", "Will-o'-the-Wisp", Team.Enemies, 80, 1.5f, 0.5f, "WispAttack", null, null, model: "Spitter");
                Add("BogHag", "Bog Hag", Team.Enemies, 140, 1.5f, 1.1f, "BogHagAttack", null, "BogHagSpecial", u =>
                {
                    u.ai.specialEvery = 3;
                    u.ai.firstSpecialAfter = 1;
                }, model: "Spitter");
                Add("Rusalka", "Rusalka", Team.Enemies, 130, 1.5f, 0.9f, "RusalkaAttack", null, "RusalkaSpecial", u =>
                {
                    u.ai.specialEvery = 2;
                    u.ai.firstSpecialAfter = 1;
                }, model: "Shaman");
                Add("Kikimora", "Kikimora", Team.Enemies, 130, 1.5f, 0.8f, "KikimoraAttack", null, null, model: "Guard");
                Add("Rokita", "Rokita", Team.Enemies, 320, 2.26f, 0.9f, "RokitaAttack", null, "RokitaSpecial", u =>
                {
                    u.ai.actionsPerTurn = 2;
                    u.ai.specialEvery = 3;
                    u.ai.firstSpecialAfter = 1;
                }, model: "Bies");
                Add("Wodnik", "Wodnik", Team.Enemies, 380, 1.5f, 1.6f, "WodnikAttack", null, null, u =>
                {
                    u.slotSize = 2;
                    u.traits = new ItemTrait[] { new SoulKeeperTrait { heal = 60, damageBonus = 0.2f } };
                }, model: "Chieftain");
            }

            void AddRyeFields()
            {
                Add("Polevik", "Polevik", Team.Enemies, 110, 1.5f, 0.85f, "PolevikAttack", "PolevikSupport", null, model: "Spitter");
                Add("Werewolf", "Werewolf", Team.Enemies, 220, 1.1f, 1.4f, "WerewolfAttack", null, null, u =>
                {
                    u.boss.enrageAt = 0.5f;
                    u.boss.enrageDamageBonus = 0.5f;
                }, model: "Wolf");
                Add("RyeCrone", "Rye Crone", Team.Enemies, 150, 1.5f, 1.2f, "RyeCroneAttack", null, "RyeCroneSpecial", u =>
                {
                    u.ai.specialEvery = 2;
                    u.ai.firstSpecialAfter = 1;
                }, model: "Shaman");
                Add("Dusiolek", "Dusiołek", Team.Enemies, 120, 1.5f, 0.6f, "DusiolekAttack", null, null, model: "Brute");
                Add("Wapierz", "Wąpierz", Team.Enemies, 170, 1.5f, 1.1f, "WapierzAttack", null, null, model: "Guard");
                Add("Bebok", "Bebok", Team.Enemies, 320, 1.5f, 1.7f, "BebokAttack", null, "BebokSpecial", u =>
                {
                    u.slotSize = 2;
                    u.ai.specialEvery = 4;
                    u.ai.firstSpecialAfter = 1;
                }, model: "Brute");
                Add("Bandit", "Bandit", Team.Enemies, 100, 1.5f, 1f, "BanditAttack", null, "BanditSpecial", u =>
                {
                    u.ai.specialEvery = 3;
                    u.ai.firstSpecialAfter = 2;
                    u.ai.sharedSpecial = true;
                }, model: "Grunt");
                foreach (var call in abilities["BanditSpecial"].effects.OfType<SummonEffect>().Where(e => e.unit == null))
                {
                    call.unit = units["Bandit"];
                    EditorUtility.SetDirty(abilities["BanditSpecial"]);
                }
            }
        }
    }
}
