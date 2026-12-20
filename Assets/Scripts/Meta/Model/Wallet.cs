namespace Featherguard.Meta
{
    public sealed class Wallet
    {
        readonly SaveData data;
        readonly ISaveStore store;

        public Wallet(SaveData data, ISaveStore store)
        {
            this.data = data;
            this.store = store;
        }

        public int Gold => data.gold;

        public void Add(int gold)
        {
            if (gold <= 0) return;
            data.gold += gold;
            store.Save(data);
        }

        public void Clear()
        {
            data.gold = 0;
            store.Save(data);
        }
    }
}
