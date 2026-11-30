namespace NexusForever.Game.Static.Item
{
    /// <summary>
    /// Flags of an item instance, as sent by ServerItemFlags. Not to be confused with <c>NexusForever.GameTable.Static.ItemFlags</c>, the flags of the Item2 table row.
    /// </summary>
    [Flags]
    public enum ItemInstanceFlags
    {
        Soulbound        = 0x01,
        Unknown02        = 0x02,
        Unknown04        = 0x04,
        NotReturnable    = 0x08,
        NotSalvageable   = 0x10,
        VendorWontBuy    = 0x20,
        AccountTradeable = 0x40,
        NotTradeable     = 0x80,
    }
}
