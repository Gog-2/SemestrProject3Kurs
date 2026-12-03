namespace Game.Upgrades
{
    public interface IUpgradeEffect
    {
        UpgradeEffectType EffectType { get; }
        void Apply(float value, RunModifierState state);
    }
}
