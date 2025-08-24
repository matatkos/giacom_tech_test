#nullable enable

namespace Order.Model.DTOs.Responses;

public class CreateOrderResponse
{
    public CreateOrderResult Result { get; set; }
    public OrderDetail? Order { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum CreateOrderResult
{
    Success,
    StatusNotFound,
    ProductNotFound,
    ServiceNotFound,
    WrongQuantity,
    NoItems
}
