using System;
using RPGMod.Common.Config;

namespace RPGMod.Common.Systems;

/// <summary>
/// Цена сброса. Считается от уровня персонажа: базовая цена растёт как
/// level^2.5, поэтому при больших уровнях нужен long (см. docs/BALANCE.md).
/// </summary>
public static class ResetPricing
{
    /// <summary>Какие части древа сбрасываются.</summary>
    public enum ResetScope : byte
    {
        /// <summary>Полный сброс: класс, все узлы, пробуждение.</summary>
        Full = 0,
        /// <summary>Только узлы тира III, класс и тиры I–II остаются.</summary>
        TierThree = 1,
        /// <summary>Узлы тиров II и III, класс и тир I остаются.</summary>
        TierTwoThree = 2,
        /// <summary>Только вложенные очки статов.</summary>
        Stats = 3,
    }

    /// <summary>Множители для частичных сбросов (полный сброс = 1.0).</summary>
    public static float ScopeMultiplier(ResetScope scope) => scope switch
    {
        ResetScope.TierThree => 0.4f,
        ResetScope.TierTwoThree => 0.7f,
        ResetScope.Stats => 0.25f,
        _ => 1.0f,
    };

    /// <summary>
    /// Базовая цена в медных монетах: ResetPriceBase * level^ResetPriceExponent.
    /// </summary>
    public static long BasePrice(int level)
    {
        var cfg = RPGConfig.Instance;
        level = Math.Max(1, level);
        double value = cfg.ResetPriceBase * Math.Pow(level, cfg.ResetPriceExponent);
        return Math.Max(0L, (long)Math.Round(value));
    }

    /// <summary>
    /// Итоговая цена сброса в медных монетах.
    /// Множитель из серверного конфига (0 — бесплатно) применяется к базе,
    /// доля частичного сброса — к результату.
    /// </summary>
    public static long Price(int level, ResetScope scope)
    {
        var cfg = RPGConfig.Instance;
        if (cfg.ResetPriceMultiplier <= 0f)
            return 0L;

        double value = BasePrice(level) * cfg.ResetPriceMultiplier * ScopeMultiplier(scope);
        return Math.Max(0L, (long)Math.Round(value));
    }
}
