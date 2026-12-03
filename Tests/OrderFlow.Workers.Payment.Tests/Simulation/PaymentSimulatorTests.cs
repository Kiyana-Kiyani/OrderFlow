using FluentAssertions;
using OrderFlow.Worker.Payment.Consumers;

namespace OrderFlow.Worker.Payment.Tests.Simulation
{
    public class PaymentSimulatorTests
    {
        [Fact]
        public void IsApproved_ShouldGiveTheSameResult_ForTheSameOrder()
        {
            var orderId = Guid.NewGuid();
            var first = PaymentSimulator.IsApproved(orderId);

            Enumerable.Range(0, 100)
                .Select(_ => PaymentSimulator.IsApproved(orderId))
                .Should().AllBeEquivalentTo(first);
        }

        [Fact]
        public void IsApproved_ShouldApproveMostOrders_ButNotAll()
        {
            var results = Enumerable.Range(0, 10_000)
                .Select(_ => PaymentSimulator.IsApproved(Guid.NewGuid()))
                .ToList();

            var approvedShare = results.Count(r => r) / (double)results.Count;
            approvedShare.Should().BeInRange(0.85, 0.95, "the demo should still show some failed payments");
        }
    }
}
