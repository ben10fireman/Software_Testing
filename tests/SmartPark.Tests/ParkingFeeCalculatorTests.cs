using SmartPark.Core.Models;
using SmartPark.Core.Services;
using FsCheck;
using FsCheck.Xunit;

namespace SmartPark.Tests;

public class ParkingFeeCalculatorTests
{
    private readonly ParkingFeeCalculator _calculator = new();

    // ────────────────────────────────────────────────────────────
    //  EXAMPLE TEST — shows the naming convention and AAA pattern.
    //  Delete or keep this; it does not count toward your grade.
    // ────────────────────────────────────────────────────────────

    [Fact]
    public void CalculateFee_ZeroDuration_ReturnsFree()
    {
        // Arrange
        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);  // Monday
        var checkOut = checkIn; // same time = 0 duration

        // Act
        var result = _calculator.CalculateFee(VehicleType.Car, MembershipTier.Guest, checkIn, checkOut);

        // Assert
        Assert.Equal(0m, result.TotalFee);
    }
    [Fact]
public void CalculateFee_30Minutes_ReturnsFree()
{
    // Arrange
    var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
    var checkOut = checkIn.AddMinutes(30);

    // Act
    var result = _calculator.CalculateFee(
        VehicleType.Car,
        MembershipTier.Guest,
        checkIn,
        checkOut);

    // Assert
    Assert.Equal(0m, result.TotalFee);
}

    
    #region Basic Fee Calculation
    // Test basic hourly rates for each vehicle type
    // Consider using [Theory] with [InlineData] for multiple scenarios
    [Fact]
    public void CalculateFee_CarTwoHours_Returns2000()
    {
        // Arrange
        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(2);

        // Act
        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        // Assert
        Assert.Equal(2000m, result.TotalFee);
    }
    [Fact]
    public void CalculateFee_MotorcycleTwoHours_Returns1000()
    {
        // Arrange
        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(2);

        // Act
        var result = _calculator.CalculateFee(
            VehicleType.Motorcycle,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        // Assert
        Assert.Equal(1000m, result.TotalFee);
    }
    #endregion

    #region Grace Period
    // Test the free parking window and its boundaries
    #endregion

    #region Duration Rounding
    // Test how partial hours are rounded for billing
    [Fact]
    public void CalculateFee_OneHourOneMinute_RoundsUpToTwoHours()
    {
        // Arrange
        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);

        // 2h 31m total
        // minus 30m grace = 2h 1m billable
        var checkOut = checkIn.AddHours(2).AddMinutes(31);

        // Act
        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        // Assert
        Assert.Equal(3000m, result.TotalFee);
    }
    #endregion

    #region Daily Cap
    // Test that fees respect maximum daily limits per vehicle type
    [Fact]
    public void CalculateFee_CarTenHours_RespectsDailyCap()
    {
        // Arrange
        var checkIn = new DateTime(2026, 3, 16, 8, 0, 0);
        var checkOut = checkIn.AddHours(10);

        // Act
        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        // Assert
        Assert.Equal(8000m, result.TotalFee);
    }
    #endregion

    #region Overnight Fee
    // Test the flat fee applied for sessions that extend into late hours
    [Fact]
    public void CalculateFee_Past10PM_AddsOvernightFee()
    {
        // Arrange
        var checkIn = new DateTime(2026, 3, 16, 20, 0, 0); // 8 PM
        var checkOut = new DateTime(2026, 3, 16, 23, 0, 0); // 11 PM

        // Act
        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        // Assert
        Assert.Equal(5000m, result.TotalFee);
    }
    #endregion

    #region Weekend Surcharge
    // Test the percentage-based surcharge on specific days
    [Fact]
    public void CalculateFee_Weekend_Adds20Percent()
    {
        var checkIn = new DateTime(2026, 3, 21, 10, 0, 0); // Saturday
        var checkOut = checkIn.AddHours(2);

        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        Assert.Equal(2400m, result.TotalFee);
    }
    #endregion

    #region Holiday Surcharge
    // Test holiday pricing and its interaction with weekend pricing
    [Fact]
    public void CalculateFee_Holiday_Adds50Percent()
    {
        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(2);

        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut,
            false,
            true);

        Assert.Equal(3000m, result.TotalFee);
    }
    #endregion

    #region Membership Discounts
    // Test discount tiers and what amounts they apply to
    [Fact]
    public void CalculateFee_GoldMember_Gets25PercentDiscount()
    {
        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(2);

        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Gold,
            checkIn,
            checkOut);

        Assert.Equal(1500m, result.TotalFee);
    }
    #endregion

    #region Lost Ticket
    // Test the penalty and how it interacts with other fee modifiers
    [Fact]
    public void CalculateFee_LostTicket_AddsPenalty()
    {
        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(2);

        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut,
            true);

        Assert.Equal(22000m, result.TotalFee);
    }
    #endregion

    #region Edge Cases
    // Test invalid inputs and boundary conditions
    [Fact]
    public void CalculateFee_CheckOutBeforeCheckIn_ThrowsException()
    {
        var checkIn = new DateTime(2026, 3, 16, 12, 0, 0);
        var checkOut = new DateTime(2026, 3, 16, 10, 0, 0);

        Assert.Throws<ArgumentException>(() =>
            _calculator.CalculateFee(
                VehicleType.Car,
                MembershipTier.Guest,
                checkIn,
                checkOut));
    }
    #endregion

    #region Property-Based Tests
    // Write at least 5 FsCheck properties that must hold for ALL valid inputs
    // You may need custom Arbitrary<T> for generating valid DateTime pairs
    [Property]//Fee Never Negative
    public void CalculateFee_FeeIsNeverNegative(int hours)
    {
        hours = Math.Abs(hours % 24);

        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(hours);

        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        Assert.True(result.TotalFee >= 0);
    }

    [Property]//SUV Costs >= Car
    public void CalculateFee_SUVCostsAtLeastCar(int hours)
    {
        hours = Math.Abs(hours % 24);

        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(hours);

        var carFee = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        var suvFee = _calculator.CalculateFee(
            VehicleType.SUV,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        Assert.True(suvFee.TotalFee >= carFee.TotalFee);
    }
    [Property]//Gold Discount Never Higher Than Guest
    public void CalculateFee_GoldMemberPaysLessOrEqual(int hours)
    {
        hours = Math.Abs(hours % 24);

        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(hours);

        var guestFee = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        var goldFee = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Gold,
            checkIn,
            checkOut);

        Assert.True(goldFee.TotalFee <= guestFee.TotalFee);
    }
    [Property]//Lost Ticket Always Costs More
    public void CalculateFee_LostTicketAlwaysHigher(int hours)
    {
        hours = Math.Abs(hours % 24);

        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(hours);

        var normal = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        var lost = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut,
            true);

        Assert.True(lost.TotalFee >= normal.TotalFee);
    }
    [Property]//Fee Never Exceeds Daily Cap Before Penalties
    public void CalculateFee_CarFeeRespectsDailyCap(int hours)
    {
        hours = Math.Abs(hours % 48);

        var checkIn = new DateTime(2026, 3, 16, 10, 0, 0);
        var checkOut = checkIn.AddHours(hours);

        var result = _calculator.CalculateFee(
            VehicleType.Car,
            MembershipTier.Guest,
            checkIn,
            checkOut);

        Assert.True(result.TotalFee <= 30000m);
    }
    #endregion
}
