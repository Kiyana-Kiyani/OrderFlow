using FluentValidation;
using OrderFlow.Application.Common.Models;

namespace OrderFlow.Application.Features.Restaurant.GetRestaurantOrders
{
    public class GetRestaurantOrdersQueryValidator : AbstractValidator<GetRestaurantOrdersQuery>
    {
        public GetRestaurantOrdersQueryValidator()
        {
            RuleFor(x => x.RestaurantId).NotEmpty();
            RuleFor(x => x.Status).IsInEnum().When(x => x.Status is not null);
            this.AddPagingRules();
        }
    }
}
