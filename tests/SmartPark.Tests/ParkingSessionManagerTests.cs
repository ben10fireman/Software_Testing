using Moq;
using SmartPark.Core.Interfaces;
using SmartPark.Core.Models;
using SmartPark.Core.Services;

namespace SmartPark.Tests;

public class ParkingSessionManagerTests
{
    // ────────────────────────────────────────────────────────────
    //  SHARED SETUP — create test doubles and the system-under-test.
    //  Moq's Mock<T> creates test doubles that can act as:
    //    - Stubs: .Setup().Returns() — provide canned answers
    //    - Mocks: .Verify()         — assert interactions happened
    //  You can use a constructor, or duplicate this in each test.
    // ────────────────────────────────────────────────────────────

    private readonly Mock<IPaymentGateway> _paymentStub = new();
    private readonly Mock<INotificationService> _notificationStub = new();
    private readonly Mock<IMembershipService> _membershipStub = new();
    private readonly Mock<IParkingRepository> _repoStub = new();
    private readonly Mock<IDateTimeProvider> _dateTimeStub = new();
    private readonly ParkingFeeCalculator _feeCalculator = new();
    private readonly ParkingSessionManager _manager;

    public ParkingSessionManagerTests()
    {
        _manager = new ParkingSessionManager(
            _feeCalculator,
            _paymentStub.Object,
            _notificationStub.Object,
            _membershipStub.Object,
            _repoStub.Object,
            _dateTimeStub.Object);
    }

    // ────────────────────────────────────────────────────────────
    //  EXAMPLE TEST — shows stub setup + mock verification pattern.
    //  .Setup().Returns() = STUB behavior (canned answer)
    //  .Verify()          = MOCK behavior (interaction assertion)
    //  Delete or keep this; it does not count toward your grade.
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task CheckInAsync_NewVehicle_LookUpMembership()
    {
        // Arrange — configure stubs (canned return values)
        _membershipStub.Setup(m => m.GetMembershipTier("PP-9999")).Returns(MembershipTier.Guest);
        _repoStub.Setup(r => r.GetActiveTicketByPlateAsync("PP-9999")).ReturnsAsync((ParkingTicket?)null);
        _dateTimeStub.Setup(d => d.Now).Returns(new DateTime(2026, 3, 16, 10, 0, 0));

        // Act
        var ticket = await _manager.CheckInAsync("PP-9999", VehicleType.Car);

        // Assert — verify as mock (was this interaction called?)
        _membershipStub.Verify(m => m.GetMembershipTier("PP-9999"), Times.Once);
        Assert.Equal("PP-9999", ticket.Vehicle.LicensePlate);
    }

    #region CheckIn — Happy Path
    // Test successful vehicle check-in and verify correct interactions
        [Fact]
        public async Task CheckInAsync_ValidVehicle_ReturnsTicket()
        {
            // Arrange
            _membershipStub
                .Setup(m => m.GetMembershipTier("AA-1111"))
                .Returns(MembershipTier.Gold);

            _repoStub
                .Setup(r => r.GetActiveTicketByPlateAsync("AA-1111"))
                .ReturnsAsync((ParkingTicket?)null);

            _dateTimeStub
                .Setup(d => d.Now)
                .Returns(new DateTime(2026, 3, 16, 10, 0, 0));

            // Act
            var ticket = await _manager.CheckInAsync(
                "AA-1111",
                VehicleType.Car);

            // Assert
            Assert.NotNull(ticket);

            Assert.Equal("AA-1111", ticket.Vehicle.LicensePlate);

            _membershipStub.Verify(
                m => m.GetMembershipTier("AA-1111"),
                Times.Once);
        }
    #endregion

    #region CheckIn — Validation
    // Test check-in error scenarios and verify side effects
    [Fact]
        public async Task CheckInAsync_VehicleAlreadyCheckedIn_ThrowsException()
        {
            // Arrange
            var existingTicket = new ParkingTicket
            {
                TicketId = "T-001"
            };

            _repoStub
                .Setup(r => r.GetActiveTicketByPlateAsync("AA-1111"))
                .ReturnsAsync(existingTicket);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _manager.CheckInAsync(
                    "AA-1111",
                    VehicleType.Car));
        }
    #endregion

    #region CheckOut — Happy Path
    // Test successful check-out with payment and notification
    [Fact]
public async Task CheckOutAsync_ValidTicket_ProcessesPayment()
{
    // Arrange
  var ticket = new ParkingTicket
    {
        TicketId = "T-001",
        CheckInTime = new DateTime(2026, 3, 16, 10, 0, 0),
        Vehicle = new Vehicle
        {
            LicensePlate = "AA-1111",
            Type = VehicleType.Car
        }
    };

    _repoStub
        .Setup(r => r.GetTicketByIdAsync("T-001"))
        .ReturnsAsync(ticket);

    _paymentStub
        .Setup(p => p.ProcessPaymentAsync(
            It.IsAny<string>(),
            It.IsAny<decimal>()))
        .ReturnsAsync(true);

    _dateTimeStub
        .Setup(d => d.Now)
        .Returns(new DateTime(2026, 3, 16, 12, 30, 0));

    // Act
    var result = await _manager.CheckOutAsync(
        "T-001",
        "012345678");

    // Assert
    Assert.NotNull(result);

        _paymentStub.Verify(
        p => p.ProcessPaymentAsync(
            "T-001",
            It.IsAny<decimal>()),
        Times.Once);
}
    #endregion

    #region CheckOut — Payment Failure
    // Test behavior when the payment step fails
    [Fact]
        public async Task CheckOutAsync_PaymentFails_ThrowsException()
        {
            // Arrange
            var ticket = new ParkingTicket
            {
                TicketId = "T-001",
                CheckInTime = new DateTime(2026, 3, 16, 10, 0, 0),
                Vehicle = new Vehicle
                {
                    LicensePlate = "AA-1111",
                    Type = VehicleType.Car
                }
            };

            _repoStub
                .Setup(r => r.GetTicketByIdAsync("T-001"))
                .ReturnsAsync(ticket);

            _paymentStub
                .Setup(p => p.ProcessPaymentAsync(
                    It.IsAny<string>(),
                    It.IsAny<decimal>()))
                .ReturnsAsync(false);

            _dateTimeStub
                .Setup(d => d.Now)
                .Returns(new DateTime(2026, 3, 16, 12, 0, 0));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _manager.CheckOutAsync(
                    "T-001",
                    "012345678"));
        }
    #endregion

    #region CheckOut — Notification Failure
    // Test what happens when sending the receipt fails
    [Fact]
public async Task CheckOutAsync_NotificationFails_StillCompletesCheckout()
        {
            // Arrange
            var ticket = new ParkingTicket
            {
                TicketId = "T-001",
                CheckInTime = new DateTime(2026, 3, 16, 10, 0, 0),
                Vehicle = new Vehicle
                {
                    LicensePlate = "AA-1111",
                    Type = VehicleType.Car
                }
            };

            _repoStub
                .Setup(r => r.GetTicketByIdAsync("T-001"))
                .ReturnsAsync(ticket);

            _paymentStub
                .Setup(p => p.ProcessPaymentAsync(
                    It.IsAny<string>(),
                    It.IsAny<decimal>()))
                .ReturnsAsync(true);

            _notificationStub
                .Setup(n => n.SendReceiptAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .ThrowsAsync(new Exception());

            _dateTimeStub
                .Setup(d => d.Now)
                .Returns(new DateTime(2026, 3, 16, 12, 0, 0));

            // Act
            var result = await _manager.CheckOutAsync(
                "T-001",
                "012345678");

            // Assert
            Assert.NotNull(result);
        }
    #endregion

    #region CheckOut — Validation
    // Test check-out error scenarios for missing or invalid tickets
    [Fact]
        public async Task CheckOutAsync_InvalidTicket_ThrowsException()
        {
            // Arrange
            _repoStub
                .Setup(r => r.GetTicketByIdAsync("INVALID"))
                .ReturnsAsync((ParkingTicket?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                _manager.CheckOutAsync(
                    "INVALID",
                    "012345678"));
        }
    #endregion

    #region Verify Interaction Order
    // Verify that dependencies are called in the corr+ect sequence
    [Fact]
        public async Task CheckOutAsync_CallsDependenciesInCorrectOrder()
        {
            // Arrange
            var sequence = new MockSequence();

            var ticket = new ParkingTicket
            {
                TicketId = "T-001",
                CheckInTime = new DateTime(2026, 3, 16, 10, 0, 0),
                Vehicle = new Vehicle
                {
                    LicensePlate = "AA-1111",
                    Type = VehicleType.Car
                }
            };

            _repoStub
                .InSequence(sequence)
                .Setup(r => r.GetTicketByIdAsync("T-001"))
                .ReturnsAsync(ticket);

            _paymentStub
                .InSequence(sequence)
                .Setup(p => p.ProcessPaymentAsync(
                    It.IsAny<string>(),
                    It.IsAny<decimal>()))
                .ReturnsAsync(true);

            _repoStub
                .InSequence(sequence)
                .Setup(r => r.UpdateTicketAsync(It.IsAny<ParkingTicket>()))
                .Returns(Task.CompletedTask);

            _dateTimeStub
                .Setup(d => d.Now)
                .Returns(new DateTime(2026, 3, 16, 12, 0, 0));

            // Act
            await _manager.CheckOutAsync(
                "T-001",
                "012345678");

            // Assert
            _paymentStub.VerifyAll();
            _repoStub.VerifyAll();
        }
    #endregion
}
