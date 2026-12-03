namespace Game.Upgrades
{
    public enum UpgradeRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    public enum UpgradeEffectType
    {
        CastleMaxHealthPercent,
        CastleMaxHealthFlat,
        CastleHealPercent,
        BuildSlotAdd,

        RangedDamagePercent,
        MeleeDamagePercent,
        AttackSpeedPercent,
        WeaponDamagePercent,
        WeaponCooldownPercent,

        UnitHealthPercent,
        UnitRespawnPercent,
        BuildingHealthPercent,

        CoinPerKill,
        DiamondDropChanceAdd,
        EconomicSpeedPercent,

        SlowOnHitPercent,
        TrapDamagePercent,
        BombDamagePercent,

        SpellDamagePercent,
        BuildingCostDiscountPercent,
        SupportEffectivenessPercent,
        AggroLimitAdd,
        RepairAllBuildingsPercent
    }
}
