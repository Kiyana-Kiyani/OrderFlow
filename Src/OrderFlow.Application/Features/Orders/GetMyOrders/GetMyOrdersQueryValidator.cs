using FluentValidation;
using OrderFlow.Application.Common.Models;

namespace OrderFlow.Application.Features.Orders.GetMyOrders
{
    public class GetMyOrdersQueryValidator : AbstractValidator<GetMyOrdersQuery>
    {
        public GetMyOrdersQueryValidator()
        {
            this.AddPagingRules();
        }
    }
}
