using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class FenixA320ProfileTests
{
    private readonly FenixA320Profile _profile = new();

    [Fact]
    public void StabilizedApproachGates_ImcIs1000ft()
    {
        _profile.StabilizedApproachGates.ImcAltitudeAal.Should().Be(1000f);
    }

    [Fact]
    public void StabilizedApproachGates_VmcIs500ft()
    {
        _profile.StabilizedApproachGates.VmcAltitudeAal.Should().Be(500f);
    }

    [Fact]
    public void SinkRate_CautionAt1000fpm()
    {
        _profile.ExceedanceThresholds.SinkRate.CautionThreshold.Should().Be(1000f);
    }

    [Fact]
    public void SinkRate_WarningAt1200fpm()
    {
        _profile.ExceedanceThresholds.SinkRate.WarningThreshold.Should().Be(1200f);
    }

    [Fact]
    public void PitchHigh_CautionAt10Degrees()
    {
        _profile.ExceedanceThresholds.PitchHigh.CautionThreshold.Should().Be(10.0f);
    }

    [Fact]
    public void PitchLow_CautionAtNegative2Point5()
    {
        _profile.ExceedanceThresholds.PitchLow.CautionThreshold.Should().Be(-2.5f);
    }

    [Fact]
    public void BankAngle_CautionAt7Degrees()
    {
        _profile.ExceedanceThresholds.BankAngle.CautionThreshold.Should().Be(7.0f);
    }

    [Fact]
    public void LandingG_WarningAt2Point6G()
    {
        _profile.ExceedanceThresholds.LandingG.WarningThreshold.Should().Be(2.6f);
    }

    [Fact]
    public void LandingSinkRate_WarningAt540fpm()
    {
        _profile.ExceedanceThresholds.LandingSinkRate.WarningThreshold.Should().Be(540f);
    }

    [Fact]
    public void TargetRotationRate_Is3DegreesPerSecond()
    {
        _profile.ExceedanceThresholds.TargetRotationRate.Should().Be(3.0f);
    }

    [Fact]
    public void CruiseDampening_Is10Seconds()
    {
        _profile.CruiseDampeningConfig.SuppressionDurationSeconds.Should().Be(10.0);
    }

    [Fact]
    public void PhaseTransitionRules_HasTransitionsForAllPhases()
    {
        _profile.PhaseTransitionRules.Should().NotBeEmpty();
        _profile.PhaseTransitionRules.Select(r => r.ToPhase).Distinct()
            .Should().Contain(FlightPhase.TaxiOut)
            .And.Contain(FlightPhase.TakeoffRoll)
            .And.Contain(FlightPhase.Climb);
    }
}
