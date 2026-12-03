using FluentValidation;

namespace OrderFlow.Application.Features.Restaurant.RejectOrder
{
    public class RejectOrderCommandValidator : AbstractValidator<RejectOrderCommand>
    {
        public const int MaxReasonLength = 200;

        public RejectOrderCommandValidator()
        {
            RuleFor(x => x.OrderId).NotEmpty();
            RuleFor(x => x.Reason).MaximumLength(MaxReasonLength);
        }
    }
}
