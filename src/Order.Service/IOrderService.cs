using Order.Model;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Order.Model.DTOs;
using Order.Model.DTOs.Requests;
using Order.Model.DTOs.Responses;

namespace Order.Service
{
    public interface IOrderService
    {
        Task<IEnumerable<OrderSummary>> GetOrdersAsync();
        
        Task<OrderDetail> GetOrderByIdAsync(Guid orderId);

        Task<IEnumerable<OrderSummary>> GetOrdersByStatusAsync(Guid statusId);

        Task<UpdateOrderStatusResponse> UpdateOrderStatusAsync(Guid orderId, Guid statusId);

        Task<CreateOrderResponse> CreateOrderAsync(CreateOrderRequest request);

        Task<decimal> CalculateMonthlyProfit(int year, int month);
    }
}
