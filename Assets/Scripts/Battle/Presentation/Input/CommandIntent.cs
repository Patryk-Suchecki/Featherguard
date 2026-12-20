namespace Featherguard.Battle.Presentation
{
    public static class CommandIntent
    {
        public static bool TryResolve(BattleUnit hero, BattleUnit droppedOn, bool moved, bool specialArmed, out AbilityDefinition ability, out BattleUnit target)
        {
            ability = null;
            target = null;
            if (hero == null) return false;

            bool tap = !moved && (droppedOn == null || droppedOn == hero);
            if (specialArmed)
                ability = hero.Special;
            else if (tap)
                ability = hero.Support;
            else if (droppedOn != null)
                ability = droppedOn.Team == hero.Team ? hero.Support : hero.Attack;
            if (ability == null) return false;

            if (ability.TargetsAll)
                return tap || droppedOn != null && OnSide(ability, hero, droppedOn);

            target = tap ? hero : droppedOn;
            if (target != null && OnSide(ability, hero, target)) return true;
            target = null;
            return false;
        }

        static bool OnSide(AbilityDefinition ability, BattleUnit hero, BattleUnit unit) => ability.TargetsEnemies == (unit.Team != hero.Team);
    }
}
