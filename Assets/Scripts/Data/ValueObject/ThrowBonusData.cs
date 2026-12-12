namespace Data.ValueObject
{
    public readonly struct ThrowBonusData
    {
        public readonly int ExploderKills;
        public readonly int ReturnHits;
        public readonly int CloseCalls;
        public readonly int ExploderCoins;
        public readonly int ReturnHitCoins;
        public readonly int CloseCallCoins;
        public int TotalCoins => ExploderCoins + ReturnHitCoins + CloseCallCoins;

        public ThrowBonusData(GainMoneyData rates, int exploderKills, int returnHits, int closeCalls)
        {
            ExploderKills = exploderKills;
            ReturnHits = returnHits;
            CloseCalls = closeCalls;
            ExploderCoins = exploderKills * rates.ExploderCoins;
            ReturnHitCoins = returnHits * rates.ReturnHitCoins;
            CloseCallCoins = closeCalls * rates.CloseCallCoins;
        }
    }
}
