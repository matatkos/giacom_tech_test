using Microsoft.EntityFrameworkCore;
using Order.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MySqlX.XDevAPI.Common;
using Order.Model.DTOs;
using Order.Model.DTOs.Requests;
using Order.Model.DTOs.Responses;
using OrderItem = Order.Data.Entities.OrderItem;

#nullable enable

namespace Order.Data
{
    public class OrderRepository : IOrderRepository
    {
        private readonly OrderContext _orderContext;

        public OrderRepository(OrderContext orderContext)
        {
            _orderContext = orderContext;
        }

        public async Task<IEnumerable<OrderSummary>> GetOrdersAsync()
        {
            var orders = await _orderContext.Order
                .Include(x => x.Items)
                .Include(x => x.Status)
                .Select(x => new OrderSummary
                {
                    Id = new Guid(x.Id),
                    ResellerId = new Guid(x.ResellerId),
                    CustomerId = new Guid(x.CustomerId),
                    StatusId = new Guid(x.StatusId),
                    StatusName = x.Status.Name,
                    ItemCount = x.Items.Count,
                    TotalCost = x.Items.Sum(i => i.Quantity * i.Product.UnitCost).Value,
                    TotalPrice = x.Items.Sum(i => i.Quantity * i.Product.UnitPrice).Value,
                    CreatedDate = x.CreatedDate
                })
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            return orders;
        }

        public async Task<OrderDetail> GetOrderByIdAsync(Guid orderId)
        {
            var orderIdBytes = orderId.ToByteArray();

            var order = await _orderContext.Order
                .Where(x => _orderContext.Database.IsInMemory()
                    ? x.Id.SequenceEqual(orderIdBytes)
                    : x.Id == orderIdBytes)
                .Select(x => new OrderDetail
                {
                    Id = new Guid(x.Id),
                    ResellerId = new Guid(x.ResellerId),
                    CustomerId = new Guid(x.CustomerId),
                    StatusId = new Guid(x.StatusId),
                    StatusName = x.Status.Name,
                    CreatedDate = x.CreatedDate,
                    TotalCost = x.Items.Sum(i => i.Quantity * i.Product.UnitCost).Value,
                    TotalPrice = x.Items.Sum(i => i.Quantity * i.Product.UnitPrice).Value,
                    Items = x.Items.Select(i => new Model.OrderItem
                    {
                        Id = new Guid(i.Id),
                        OrderId = new Guid(i.OrderId),
                        ServiceId = new Guid(i.ServiceId),
                        ServiceName = i.Service.Name,
                        ProductId = new Guid(i.ProductId),
                        ProductName = i.Product.Name,
                        UnitCost = i.Product.UnitCost,
                        UnitPrice = i.Product.UnitPrice,
                        TotalCost = i.Product.UnitCost * i.Quantity.Value,
                        TotalPrice = i.Product.UnitPrice * i.Quantity.Value,
                        Quantity = i.Quantity.Value
                    })
                }).SingleOrDefaultAsync();

            return order;
        }

        public async Task<IEnumerable<OrderSummary>> GetOrdersByStatusAsync(Guid statusId)
        {
            var orderByStatus = await _orderContext.Order
                .Include(x => x.Items)
                .Include(x => x.Status)
                .Where(x => x.StatusId == statusId.ToByteArray())
                .Select(x => new OrderSummary
                {
                    Id = new Guid(x.Id),
                    ResellerId = new Guid(x.ResellerId),
                    CustomerId = new Guid(x.CustomerId),
                    StatusId = new Guid(x.StatusId),
                    StatusName = x.Status.Name,
                    ItemCount = x.Items.Count,
                    TotalCost = x.Items.Sum(i => i.Quantity * i.Product.UnitCost).Value,
                    TotalPrice = x.Items.Sum(i => i.Quantity * i.Product.UnitPrice).Value,
                    CreatedDate = x.CreatedDate
                })
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            return orderByStatus;
        }

        public async Task<UpdateOrderStatusResponse> UpdateOrderStatusAsync(Guid orderId, Guid statusId)
        {
            var byteOrderId = orderId.ToByteArray();
            var byteStatusId = statusId.ToByteArray();

            var order = await _orderContext.Order
                .Include(x => x.Status)
                .FirstOrDefaultAsync(x => x.Id == byteOrderId);

            if (order == null)
                return new UpdateOrderStatusResponse { Result = UpdateOrderStatusResult.OrderNotFound };

            var newStatus = await _orderContext.OrderStatus
                .FirstOrDefaultAsync(x => x.Id == byteStatusId);

            if (newStatus == null)
                return new UpdateOrderStatusResponse { Result = UpdateOrderStatusResult.StatusNotFound };

            order.StatusId = newStatus.Id;
            order.Status = newStatus;

            await _orderContext.SaveChangesAsync();

            var orderDetail = await GetOrderByIdAsync(orderId);

            return new UpdateOrderStatusResponse
            {
                Order = orderDetail,
                Result = UpdateOrderStatusResult.Success
            };
        }

        public async Task<CreateOrderResponse> CreateOrderAsync(CreateOrderRequest request)
        {
            var status = await _orderContext.OrderStatus
                .FirstOrDefaultAsync(x => x.Id == request.StatusId);

            if (status == null)
                return new CreateOrderResponse { Result = CreateOrderResult.StatusNotFound };
            
            var productIds = request.Items.Select(x => x.ProductId).Distinct().ToList();
            var products = await _orderContext.OrderProduct
                .Where(x => productIds.Contains(x.Id))
                .ToListAsync();
            
            if (products.Count != productIds.Count)
                return new CreateOrderResponse { Result = CreateOrderResult.ProductNotFound };

            var serviceIds = request.Items.Select(x => x.ServiceId).Distinct().ToList();
            var services = await _orderContext.OrderService
                .Where(x => serviceIds.Contains(x.Id))
                .ToListAsync();
            
            if (services.Count != serviceIds.Count)
                return new CreateOrderResponse { Result = CreateOrderResult.ServiceNotFound};

            if (request.Items.Count == 0)
                return new CreateOrderResponse { Result = CreateOrderResult.NoItems };

            var newOrder = new Entities.Order
            {
                Id = Guid.NewGuid().ToByteArray(),
                ResellerId = request.ResellerId,
                CustomerId = request.CustomerId,
                StatusId = request.StatusId,
                CreatedDate = DateTime.UtcNow
            };
            
            _orderContext.Order.Add(newOrder);

            foreach (var item in request.Items)
            {
                if (item.Quantity < 1)
                {
                    return new CreateOrderResponse
                    {
                        Result = CreateOrderResult.WrongQuantity,
                        ErrorMessage = $"Wrong quantity in request for item with  product ID: {item.ProductId}." +
                                       $"Quantity: {item.Quantity}."
                    };
                }
                
                var orderItem = new OrderItem
                {
                    Id = Guid.NewGuid().ToByteArray(),
                    OrderId = newOrder.Id,
                    ProductId = item.ProductId,
                    ServiceId = item.ServiceId,
                    Quantity = item.Quantity
                };

                _orderContext.OrderItem.Add(orderItem);
            }

            await _orderContext.SaveChangesAsync();

            var newOrderDetail = await GetOrderByIdAsync(new Guid(newOrder.Id));

            return new CreateOrderResponse { Result = CreateOrderResult.Success, Order = newOrderDetail };
        }

        public async Task<decimal> CalculateMonthlyProfit(int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var completedOrders = await _orderContext.Order
                .Include(x => x.Items)
                    .ThenInclude(i => i.Product)
                .Include(x => x.Status)
                .Where(x => x.Status.Name == "Delivered" && 
                           x.CreatedDate >= startDate && 
                           x.CreatedDate <= endDate)
                .ToListAsync();

            decimal totalProfit = 0;

            foreach (var order in completedOrders)
            {
                foreach (var item in order.Items)
                {
                    var revenue = item.Product.UnitPrice * item.Quantity.Value;
                    var cost = item.Product.UnitCost * item.Quantity.Value;
                    var profit = revenue - cost;
                    totalProfit += profit;
                }
            }

            return totalProfit;
        }

        public async Task<decimal> CalculateMonthlyProfit()
        {
            var currentDate = DateTime.UtcNow;
            return await CalculateMonthlyProfit(currentDate.Year, currentDate.Month);
        }
    }
}