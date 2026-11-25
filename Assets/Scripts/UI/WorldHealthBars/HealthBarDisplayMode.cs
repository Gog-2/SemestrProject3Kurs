namespace Game.UI.WorldHealthBars
{
    /// <summary>
    /// Controls when world-space health bars are shown under enemies, buildings, and ally units.
    /// </summary>
    public enum HealthBarDisplayMode
    {
        OnDamageTimer = 0,
        WhenDamaged = 1,
        Always = 2,
        Hidden = 3
    }
}
