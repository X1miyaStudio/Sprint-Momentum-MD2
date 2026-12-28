using NeoRune;

namespace SprintMomentum;

/// <summary>Pure simulation state for sprint momentum and stamina.</summary>
public struct SprintState
{
    public double Momentum;
    public double Stamina;
    public bool Exhausted;
    public bool IsSprinting;
    public double SpeedMultiplier;
}

/// <summary>Pure sprint math and decision logic (unit-tested outside the game).</summary>
public static class SprintMath
{
    public const int ModeInstantRam = 0;
    public const int ModeClassicInstant = 1;
    public const int ModeGradualRam = 2;

    public const int HudAlways = 0;
    public const int HudAuto = 1;
    public const int HudHidden = 2;

    public const int DesignStoneSegmented = 0;
    public const int DesignEmeraldBar = 1;
    public const int DesignSoulRunes = 2;
    public const int DesignCompactPill = 3;
    public const int DesignTwinVertical = 4;

    public const int PosAboveHotbar = 0;
    public const int PosBelowHero = 1;
    public const int PosBesideHero = 2;
    public const int PosTopCenter = 3;
    public const int PosTopLeft = 4;
    public const int PosBottomLeft = 5;
    public const int PosBottomRight = 6;

    public static double Clamp(double v, double min, double max) => v < min ? min : (v > max ? max : v);

    public static SprintState InitialState() => new SprintState
    {
        Momentum = 0.0,
        Stamina = 1.0,
        Exhausted = false,
        IsSprinting = false,
        SpeedMultiplier = 1.0,
    };

    public static SprintState Step(
        SprintState state,
        double dt,
        bool wantsSprint,
        bool isMoving,
        int sprintMode,
        double maxSpeedMult,
        double rampSeconds,
        double drainPerSec,
        double regenPerSec)
    {
        dt = Clamp(dt, 0.0, 0.1);
        if (maxSpeedMult < 1.0) maxSpeedMult = 1.0;

        bool infiniteStamina = drainPerSec <= 0.0001;
        if (infiniteStamina)
        {
            state.Stamina = 1.0;
            state.Exhausted = false;
            state.IsSprinting = wantsSprint && isMoving;
        }
        else
        {
            if (wantsSprint && isMoving && !state.Exhausted && state.Stamina > 0.0)
            {
                state.IsSprinting = true;
                state.Stamina -= drainPerSec * dt;
                if (state.Stamina <= 0.0)
                {
                    state.Stamina = 0.0;
                    state.Exhausted = true;
                    state.IsSprinting = false;
                }
            }
            else
            {
                state.IsSprinting = false;
                double regenRate = isMoving ? regenPerSec * 0.65 : regenPerSec;
                state.Stamina = Clamp(state.Stamina + regenRate * dt, 0.0, 1.0);
                if (state.Exhausted && state.Stamina >= 0.30)
                {
                    state.Exhausted = false;
                }
            }
        }

        if (sprintMode == ModeClassicInstant)
        {
            state.Momentum = state.IsSprinting ? 1.0 : 0.0;
            state.SpeedMultiplier = state.IsSprinting ? maxSpeedMult : 1.0;
        }
        else
        {
            if (state.IsSprinting)
            {
                double safeRamp = rampSeconds < 0.1 ? 0.1 : rampSeconds;
                state.Momentum = Clamp(state.Momentum + dt / safeRamp, 0.0, 1.0);
            }
            else
            {
                state.Momentum = Clamp(state.Momentum - dt * 1.6, 0.0, 1.0);
            }

            if (sprintMode == ModeInstantRam)
            {
                // Sharp instant sprint speed immediately; momentum only charges the ram.
                state.SpeedMultiplier = state.IsSprinting ? maxSpeedMult : 1.0;
            }
            else
            {
                state.SpeedMultiplier = 1.0 + (maxSpeedMult - 1.0) * state.Momentum;
            }
        }

        return state;
    }

    public static bool IsActuallyMoving(double velocitySpeed2D, double positionSpeed2D, bool runningIntoWall)
    {
        if (runningIntoWall) return false;
        if (velocitySpeed2D < 100.0) return false;
        if (positionSpeed2D > 5000.0) return velocitySpeed2D >= 100.0;
        return positionSpeed2D >= 100.0;
    }

    public static bool CanRam(SprintState state, int sprintMode, bool ramEnabled, double ramThreshold, double speed2D) =>
        sprintMode != ModeClassicInstant && ramEnabled && state.IsSprinting && state.Momentum >= ramThreshold && speed2D >= 150.0;

    public static bool CanRamWithGrace(SprintState state, int sprintMode, bool ramEnabled, double ramThreshold, double speed2D, bool withinGrace) =>
        sprintMode != ModeClassicInstant && ramEnabled && state.Momentum >= ramThreshold && ((state.IsSprinting && speed2D >= 150.0) || withinGrace);

    public static float ResolveBaselineWalkSpeed(
        float currentMax,
        bool speedWasModified,
        float baselineWalkSpeed,
        float unboostedWalkSpeed,
        float lastAppliedWalkSpeed,
        float lastAppliedMultiplier)
    {
        if (currentMax <= 10.0f) return baselineWalkSpeed;
        if (!speedWasModified) return currentMax;
        if (System.Math.Abs(currentMax - lastAppliedWalkSpeed) <= 1.5f) return baselineWalkSpeed;

        if (lastAppliedMultiplier > 1.005f)
        {
            float divided = currentMax / lastAppliedMultiplier;
            if (currentMax > lastAppliedWalkSpeed)
            {
                return divided > 10.0f ? divided : baselineWalkSpeed;
            }
            if (unboostedWalkSpeed > 10.0f && System.Math.Abs(divided - unboostedWalkSpeed) <= 2.0f)
            {
                return unboostedWalkSpeed;
            }
        }

        return currentMax;
    }

    public static bool ShouldShowHud(SprintState state, int hudMode)
    {
        if (hudMode == HudHidden) return false;
        if (hudMode == HudAlways) return true;
        return state.IsSprinting || state.Momentum > 0.01 || state.Stamina < 0.99 || state.Exhausted;
    }

    public static string GetStatusText(SprintState state, int sprintMode, bool ramReady)
    {
        if (state.Exhausted) return "EXHAUSTED";
        if (ramReady && sprintMode != ModeClassicInstant) return "RAM READY!";
        if (state.IsSprinting) return "SPRINT";
        return "STAMINA";
    }

    public static void GetHudPlacement(
        int hudPosition,
        double nudgeX,
        double nudgeY,
        out double anchorX,
        out double anchorY,
        out double offsetX,
        out double offsetY)
    {
        if (hudPosition == PosBelowHero)
        {
            anchorX = 0.5;
            anchorY = 0.5;
            offsetX = nudgeX;
            offsetY = 85.0 + nudgeY;
        }
        else if (hudPosition == PosBesideHero)
        {
            anchorX = 0.5;
            anchorY = 0.5;
            offsetX = 115.0 + nudgeX;
            offsetY = -10.0 + nudgeY;
        }
        else if (hudPosition == PosTopCenter)
        {
            anchorX = 0.5;
            anchorY = 0.0;
            offsetX = nudgeX;
            offsetY = 28.0 + nudgeY;
        }
        else if (hudPosition == PosTopLeft)
        {
            anchorX = 0.0;
            anchorY = 0.0;
            offsetX = 24.0 + nudgeX;
            offsetY = 28.0 + nudgeY;
        }
        else if (hudPosition == PosBottomLeft)
        {
            anchorX = 0.0;
            anchorY = 1.0;
            offsetX = 24.0 + nudgeX;
            offsetY = -48.0 + nudgeY;
        }
        else if (hudPosition == PosBottomRight)
        {
            anchorX = 1.0;
            anchorY = 1.0;
            offsetX = -24.0 + nudgeX;
            offsetY = -48.0 + nudgeY;
        }
        else // PosAboveHotbar (default: 300px above bottom edge, clear of MD2 hotbar)
        {
            anchorX = 0.5;
            anchorY = 1.0;
            offsetX = nudgeX;
            offsetY = -300.0 + nudgeY;
        }
    }
}

[ModTests]
public class SprintMathTests
{
    public void InstantRamModeGivesFullSpeedOnFirstFrameWhileChargingMomentum()
    {
        var s = SprintMath.InitialState();
        s = SprintMath.Step(s, 0.016, true, true, SprintMath.ModeInstantRam, 1.65, 2.0, 0.15, 0.30);
        ModAssert.True(s.IsSprinting);
        ModAssert.Near(1.65, s.SpeedMultiplier, 0.001);
        ModAssert.True(s.Momentum > 0.0 && s.Momentum < 0.05);

        s = SprintMath.Step(s, 0.016, false, true, SprintMath.ModeInstantRam, 1.65, 2.0, 0.15, 0.30);
        ModAssert.False(s.IsSprinting);
        ModAssert.Near(1.0, s.SpeedMultiplier, 0.001);
    }

    public void GradualModeRampsSpeedAndUnlocksRam()
    {
        var s = SprintMath.InitialState();
        for (int i = 0; i < 10; i++)
            s = SprintMath.Step(s, 0.1, true, true, SprintMath.ModeGradualRam, 1.6, 2.0, 0.0, 0.3);

        ModAssert.Near(0.5, s.Momentum, 0.001);
        ModAssert.Near(1.3, s.SpeedMultiplier, 0.001);

        for (int i = 0; i < 10; i++)
            s = SprintMath.Step(s, 0.1, true, true, SprintMath.ModeGradualRam, 1.6, 2.0, 0.0, 0.3);

        ModAssert.Near(1.0, s.Momentum, 0.001);
        ModAssert.Near(1.6, s.SpeedMultiplier, 0.001);
        ModAssert.True(SprintMath.CanRam(s, SprintMath.ModeGradualRam, true, 0.85, 300.0));
        ModAssert.False(SprintMath.CanRam(s, SprintMath.ModeClassicInstant, true, 0.85, 300.0));
    }

    public void StaminaExhaustionLocksSprintUntilThirtyPercentRecovery()
    {
        var s = SprintMath.InitialState();
        for (int i = 0; i < 17; i++)
            s = SprintMath.Step(s, 0.1, true, true, SprintMath.ModeInstantRam, 1.65, 2.0, 0.6, 0.2);

        ModAssert.True(s.Exhausted);
        ModAssert.False(s.IsSprinting);
        ModAssert.Near(0.0, s.Stamina, 0.001);

        // Recover slightly below 30% -> still exhausted
        s = SprintMath.Step(s, 0.1, true, false, SprintMath.ModeInstantRam, 1.65, 2.0, 0.6, 1.0);
        ModAssert.True(s.Exhausted);

        // Cross 30% -> recovered
        s = SprintMath.Step(s, 0.1, false, false, SprintMath.ModeInstantRam, 1.65, 2.0, 0.6, 2.5);
        ModAssert.False(s.Exhausted);
        ModAssert.True(s.Stamina >= 0.30);
    }

    public void HudVisibilityModesWorkCorrectly()
    {
        var idle = SprintMath.InitialState();
        ModAssert.True(SprintMath.ShouldShowHud(idle, SprintMath.HudAlways));
        ModAssert.False(SprintMath.ShouldShowHud(idle, SprintMath.HudAuto));
        ModAssert.False(SprintMath.ShouldShowHud(idle, SprintMath.HudHidden));

        idle.IsSprinting = true;
        ModAssert.True(SprintMath.ShouldShowHud(idle, SprintMath.HudAuto));
    }

    public void WallCollisionAndStandingStillAreNotCountedAsMoving()
    {
        ModAssert.False(SprintMath.IsActuallyMoving(0.0, 0.0, false));
        ModAssert.False(SprintMath.IsActuallyMoving(700.0, 8.0, false));
        ModAssert.False(SprintMath.IsActuallyMoving(700.0, 700.0, true));
        ModAssert.False(SprintMath.IsActuallyMoving(0.0, 12000.0, false));
        ModAssert.True(SprintMath.IsActuallyMoving(700.0, 695.0, false));
        ModAssert.True(SprintMath.CanRamWithGrace(new SprintState { Momentum = 0.6, IsSprinting = false }, SprintMath.ModeInstantRam, true, 0.55, 0.0, true));
        ModAssert.False(SprintMath.CanRamWithGrace(new SprintState { Momentum = 0.6, IsSprinting = false }, SprintMath.ModeInstantRam, true, 0.55, 0.0, false));
        ModAssert.False(SprintMath.CanRamWithGrace(new SprintState { Momentum = 0.6, IsSprinting = true }, SprintMath.ModeInstantRam, true, 0.55, 120.0, false));
        ModAssert.True(SprintMath.CanRamWithGrace(new SprintState { Momentum = 0.6, IsSprinting = true }, SprintMath.ModeInstantRam, true, 0.55, 150.0, false));
    }

    public void ResolveBaselineWalkSpeedPreventsCompoundingOnExternalBuffs()
    {
        // Unmodified captures directly
        ModAssert.Near(500.0, SprintMath.ResolveBaselineWalkSpeed(500f, false, 0f, 0f, 0f, 1.0f), 0.01);

        // Stable while sprinting (500 * 1.65 = 825)
        ModAssert.Near(500.0, SprintMath.ResolveBaselineWalkSpeed(825f, true, 500f, 500f, 825f, 1.65f), 0.01);

        // External in-place +30% buff on top of sprint (825 * 1.3 = 1072.5) -> divides out 1.65 -> 650 (no compounding)
        ModAssert.Near(650.0, SprintMath.ResolveBaselineWalkSpeed(1072.5f, true, 500f, 500f, 825f, 1.65f), 0.05);

        // External in-place +30% buff expires while sprinting (1072.5 / 1.3 = 825) -> restores 500
        ModAssert.Near(500.0, SprintMath.ResolveBaselineWalkSpeed(825f, true, 650f, 500f, 1072.5f, 1.65f), 0.05);

        // External GAS overwrite (+25% buff from unboosted base -> 625) -> captures 625 directly
        ModAssert.Near(625.0, SprintMath.ResolveBaselineWalkSpeed(625f, true, 500f, 500f, 825f, 1.65f), 0.05);

        // Root/stun (0 speed) keeps previous baseline intact
        ModAssert.Near(500.0, SprintMath.ResolveBaselineWalkSpeed(0f, true, 500f, 500f, 825f, 1.65f), 0.01);
    }

    public void HudPlacementPresetsClearBottomHotbarAndRespectNudges()
    {
        SprintMath.GetHudPlacement(SprintMath.PosAboveHotbar, 0.0, 0.0, out double ax, out double ay, out double ox, out double oy);
        ModAssert.Near(0.5, ax, 0.001);
        ModAssert.Near(1.0, ay, 0.001);
        ModAssert.Near(0.0, ox, 0.001);
        ModAssert.Near(-300.0, oy, 0.001);

        SprintMath.GetHudPlacement(SprintMath.PosBelowHero, 15.0, -10.0, out ax, out ay, out ox, out oy);
        ModAssert.Near(0.5, ax, 0.001);
        ModAssert.Near(0.5, ay, 0.001);
        ModAssert.Near(15.0, ox, 0.001);
        ModAssert.Near(75.0, oy, 0.001);

        SprintMath.GetHudPlacement(SprintMath.PosTopCenter, 0.0, 0.0, out ax, out ay, out ox, out oy);
        ModAssert.Near(0.5, ax, 0.001);
        ModAssert.Near(0.0, ay, 0.001);
        ModAssert.Near(28.0, oy, 0.001);
    }
}
