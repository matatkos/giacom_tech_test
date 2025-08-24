#nullable enable

namespace Order.Model.DTOs.Responses;

public enum UpdateOrderStatusResult
{
    Success,
    OrderNotFound,
    StatusNotFound
}

public class UpdateOrderStatusResponse
{
    public UpdateOrderStatusResult Result { get; set; }
    public OrderDetail? Order { get; set; }
}