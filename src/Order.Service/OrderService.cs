using Order.Model;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Order.Data;
using Order.Model.DTOs;
using Order.Model.DTOs.Requests;
using Order.Model.DTOs.Responses;

namespace Order.Service
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;

        public OrderService(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<IEnumerable<OrderSummary>> GetOrdersAsync()
        {
            var orders = await _orderRepository.GetOrdersAsync();
            return orders;
        }

        public async Task<OrderDetail> GetOrderByIdAsync(Guid orderId)
        {
            var order = await _orderRepository.GetOrderByIdAsync(orderId);
            return order;
        }

        public async Task<IEnumerable<OrderSummary>> GetOrdersByStatusAsync(Guid statusId)
        {
            var orders = await _orderRepository.GetOrdersByStatusAsync(statusId);
            return orders;
        }

        public async Task<UpdateOrderStatusResponse> UpdateOrderStatusAsync(Guid orderId, Guid statusId)
        {
            return await _orderRepository.UpdateOrderStatusAsync(orderId, statusId);
        }



        public async Task<CreateOrderResponse> CreateOrderAsync(CreateOrderRequest request)
        {
            var response = await _orderRepository.CreateOrderAsync(request);
            return response;
        }

        public async Task<decimal> CalculateMonthlyProfit(int year, int month)
        {
            return await _orderRepository.CalculateMonthlyProfit(year, month);
        }
    }
}
