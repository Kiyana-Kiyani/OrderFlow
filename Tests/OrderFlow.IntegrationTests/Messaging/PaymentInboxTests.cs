using FluentAssertions;
using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Contracts.IntegrationEvents;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Fixtures;

namespace OrderFlow.IntegrationTests.Messaging;

public class PaymentInboxTests : BaseIntegrationTest
{
    public PaymentInboxTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ConsumedPaymentMessage_ShouldBeRecordedInTheInbox()
    {
        var ct = TestContext.Current.CancellationToken;

        var order = new CustomerOrder(Guid.NewGuid(), Guid.NewGuid(), "Inbox Grill", "Berlin", 52.5, 13.4);
        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.CustomerOrders.Add(order);
            await dbContext.SaveChangesAsync(ct);
        }

        var messageId = NewId.NextGuid();
        var harness = Factory.Services.GetRequiredService<ITestHarness>();

        // Act: the message is consumed once...
        await harness.Bus.Publish(PaymentSucceededIntegrationEvent.CreateNew(order.Id), c => c.MessageId = messageId, ct);

        // Assert: the inbox remembers it
        (await WaitForInboxAsync(messageId, ct)).Should().BeTrue("consumed messages must be stored in the inbox");

        // ...then RabbitMQ delivers the same message (same MessageId) again
        await harness.Bus.Publish(PaymentSucceededIntegrationEvent.CreateNew(order.Id), c => c.MessageId = messageId, ct);
        await harness.InactivityTask; // wait until the bus has handled it

        (await harness.Published.Any<Fault<PaymentSucceededIntegrationEvent>>(ct)).Should().BeFalse(
            "the redelivered message must be skipped, not fail");

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await dbContext.CustomerOrders.SingleAsync(o => o.Id == order.Id, ct);
            saved.Payment.Should().Be(PaymentStatus.Succeeded);
        }
    }

    private async Task<bool> WaitForInboxAsync(Guid messageId, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            if (await dbContext.Set<InboxState>().AnyAsync(i => i.MessageId == messageId && i.Consumed != null, ct))
                return true;

            await Task.Delay(100, ct);
        }

        return false;
    }
}
