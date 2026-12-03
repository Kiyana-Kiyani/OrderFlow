using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Features.Couriers.GetAvailableJobs;
using OrderFlow.Domain.Entities;
using OrderFlow.Infrastructure.Persistence;

namespace OrderFlow.UnitTests.Features.Couriers
{
    public class GetAvailableJobsQueryHandlerTests : IAsyncDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly GetAvailableJobsQueryHandler _handler;
        private readonly OrderFlow.Domain.Entities.Restaurant _restaurant = new(Guid.NewGuid(), "Taco Place", "Berlin Neukölln 1", 52.48, 13.43);

        public GetAvailableJobsQueryHandlerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"OrderFlow_AvailableJobs_{Guid.NewGuid()}")
                .Options;

            _dbContext = new ApplicationDbContext(options);
            _dbContext.Restaurants.Add(_restaurant);
            _handler = new GetAvailableJobsQueryHandler(_dbContext);
        }

        [Fact]
        public async Task Handle_ShouldNotList_OrdersAnotherCourierHasAlreadyAccepted()
        {
            var ct = TestContext.Current.CancellationToken;

            // Arrange: two orders are ready, but one is already taken by a courier
            var freeOrder = ReadyOrder();
            var takenOrder = ReadyOrder();
            takenOrder.AssignCourier(Guid.NewGuid());

            _dbContext.CustomerOrders.AddRange(freeOrder, takenOrder);
            await _dbContext.SaveChangesAsync(ct);

            // Act
            var jobs = await _handler.Handle(new GetAvailableJobsQuery(), ct);

            // Assert
            jobs.Select(j => j.OrderId).Should().Equal(freeOrder.Id);
        }

        [Fact]
        public async Task Handle_ShouldInclude_PickupAndDeliveryAddresses()
        {
            var ct = TestContext.Current.CancellationToken;

            var order = ReadyOrder();
            _dbContext.CustomerOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);

            var job = (await _handler.Handle(new GetAvailableJobsQuery(), ct)).Single();

            // A courier needs both addresses to decide whether to take the job.
            job.RestaurantAddress.Should().Be(_restaurant.Address);
            job.CustomerAddress.Should().Be(order.CustomerAddress);
        }

        private CustomerOrder ReadyOrder()
        {
            var order = new CustomerOrder(Guid.NewGuid(), _restaurant.Id, _restaurant.Name, "Berlin Mitte 5", 52.5, 13.4);
            order.AddOrderItem(1, 8m, Guid.NewGuid(), "Taco");
            order.MarkPaymentAsSucceeded();
            order.StartPreparing();
            order.TransitionToReadyForPickup();
            return order;
        }

        public async ValueTask DisposeAsync() => await _dbContext.DisposeAsync();
    }
}
