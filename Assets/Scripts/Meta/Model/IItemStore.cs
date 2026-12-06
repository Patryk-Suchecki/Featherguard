using Featherguard.Battle;

namespace Featherguard.Meta
{
    public interface IItemStore
    {
        int Count(ItemDefinition item);
        void Add(ItemDefinition item, int count);
    }
}
