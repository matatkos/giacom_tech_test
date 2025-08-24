using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using NUnit.Framework;
using Order.Data;
using Order.Data.Entities;
using System;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using Order.Model.DTOs.Responses;
using System.Collections.Generic;
using Order.Model.DTOs.Requests;

namespace Order.Service.Tests
{
    public class OrderServiceTests
    {
        private IOrderService _orderService;
        private IOrderRepository _orderRepository;
        private OrderContext _orderContext;
        private DbConnection _connection;

        private readonly byte[] _orderStatusCreatedId = Guid.NewGuid().ToByteArray();
        private readonly byte[] _orderStatusDeliveredId = Guid.NewGuid().ToByteArray();
        private readonly byte[] _orderServiceEmailId = Guid.NewGuid().ToByteArray();
        private readonly byte[] _orderProductEmailId = Guid.NewGuid().ToByteArray();


        [SetUp]
        public async Task Setup()
        {
            var options = new DbContextOptionsBuilder<OrderContext>()
                .UseSqlite(CreateInMemoryDatabase())
                .EnableDetailedErrors(true)
                .EnableSensitiveDataLogging(true)
                .Options;

            _connection = RelationalOptionsExtension.Extract(options).Connection;

            _orderContext = new OrderContext(options);
            _orderContext.Database.EnsureDeleted();
            _orderContext.Database.EnsureCreated();

            _orderRepository = new OrderRepository(_orderContext);
            _orderService = new OrderService(_orderRepository);

            await AddReferenceDataAsync(_orderContext);
        }

        [TearDown]
        public void TearDown()
        {
            _connection.Dispose();
            _orderContext.Dispose();
        }


        private static DbConnection CreateInMemoryDatabase()
        {
            var connection = new SqliteConnection("Filename=:memory:");
            connection.Open();

            return connection;
        }

        [Test]
        public async Task GetOrdersAsync_ReturnsCorrectNumberOfOrders()
        {
            // Arrange
            var orderId1 = Guid.NewGuid();
            await AddOrder(orderId1, 1, _orderStatusDeliveredId);

            var orderId2 = Guid.NewGuid();
            await AddOrder(orderId2, 2, _orderStatusDeliveredId);

            var orderId3 = Guid.NewGuid();
            await AddOrder(orderId3, 3, _orderStatusDeliveredId);

            // Act
            var orders = await _orderService.GetOrdersAsync();

            // Assert
            Assert.AreEqual(3, orders.Count());
        }

        [Test]
        public async Task GetOrdersAsync_ReturnsOrdersWithCorrectTotals()
        {
            // Arrange
            var orderId1 = Guid.NewGuid();
            await AddOrder(orderId1, 1, _orderStatusDeliveredId);

            var orderId2 = Guid.NewGuid();
            await AddOrder(orderId2, 2, _orderStatusDeliveredId);

            var orderId3 = Guid.NewGuid();
            await AddOrder(orderId3, 3, _orderStatusDeliveredId);

            // Act
            var orders = await _orderService.GetOrdersAsync();

            // Assert
            var order1 = orders.SingleOrDefault(x => x.Id == orderId1);
            var order2 = orders.SingleOrDefault(x => x.Id == orderId2);
            var order3 = orders.SingleOrDefault(x => x.Id == orderId3);

            Assert.AreEqual(0.8m, order1.TotalCost);
            Assert.AreEqual(0.9m, order1.TotalPrice);

            Assert.AreEqual(1.6m, order2.TotalCost);
            Assert.AreEqual(1.8m, order2.TotalPrice);

            Assert.AreEqual(2.4m, order3.TotalCost);
            Assert.AreEqual(2.7m, order3.TotalPrice);
        }

        [Test]
        public async Task GetOrderByIdAsync_ReturnsCorrectOrder()
        {
            // Arrange
            var orderId1 = Guid.NewGuid();
            await AddOrder(orderId1, 1, _orderStatusCreatedId);

            // Act
            var order = await _orderService.GetOrderByIdAsync(orderId1);

            // Assert
            Assert.AreEqual(orderId1, order.Id);
        }

        [Test]
        public async Task GetOrderByIdAsync_ReturnsCorrectOrderItemCount()
        {
            // Arrange
            var orderId1 = Guid.NewGuid();
            await AddOrder(orderId1, 1, _orderStatusDeliveredId);

            // Act
            var order = await _orderService.GetOrderByIdAsync(orderId1);

            // Assert
            Assert.AreEqual(1, order.Items.Count());
        }

        //GetOrderByStatus Endpoint tests
        
        [Test]
        public async Task GetOrdersByStatusAsync_ReturnsCorrectOrderItemCount()
        {
            //Arrange
            var orderId1 = Guid.NewGuid();
            await AddOrder(orderId1, 1, _orderStatusCreatedId);

            var orderId2 = Guid.NewGuid();
            await AddOrder(orderId2, 1, _orderStatusCreatedId);

            var orderId3 = Guid.NewGuid();
            await AddOrder(orderId3, 1, _orderStatusDeliveredId);

            //Act
            var statusId = new Guid(_orderStatusCreatedId);

            var orders = await _orderService.GetOrdersByStatusAsync(statusId);

            //Assert
            Assert.AreEqual(2, orders.Count());
        }
        
        [Test]
        public async Task GetOrdersByStatusAsync_NoOrdersForStatus_ReturnsEmpty()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            await AddOrder(orderId, 1, _orderStatusDeliveredId); 

            var statusId = new Guid(_orderStatusCreatedId);

            // Act
            var orders = await _orderService.GetOrdersByStatusAsync(statusId);

            // Assert
            Assert.IsNotNull(orders);
            Assert.IsEmpty(orders);
        }

        //--------------IMPLEMENTED TESTS---------------------------------//
        
        //UpdateOrderStatus endpoint tests
        
        [Test]
        public async Task UpdateOrderStatusAsync_UpdatesSuccessfully()
        {
            //Arrange
            var orderId = Guid.NewGuid();
            await AddOrder(orderId, 1, _orderStatusDeliveredId);

            var newStatusId = new Guid(_orderStatusDeliveredId);
            
            //Act
            var response = await _orderService.UpdateOrderStatusAsync(orderId, newStatusId);
            
            //Assert
            Assert.AreEqual(response.Result, UpdateOrderStatusResult.Success);
            Assert.NotNull(response.Order);
            Assert.AreEqual(response.Order.StatusId, newStatusId);
        }
        
        [Test]
        public async Task UpdateOrderStatusAsync_OrderNotFound()
        {
            //Arrange
            var orderId = Guid.NewGuid();
            var newStatusId = new Guid(_orderStatusDeliveredId);
            
            //Act
            var response = await _orderService.UpdateOrderStatusAsync(orderId, newStatusId);
            
            //Assert
            Assert.AreEqual(response.Result, UpdateOrderStatusResult.OrderNotFound);
            Assert.Null(response.Order);
        }
        
        [Test]
        public async Task UpdateOrderStatusAsync_StatusNotFound()
        {
            //Arrange
            var orderId = Guid.NewGuid();
            await AddOrder(orderId, 1, _orderStatusCreatedId);
            
            var nonExistentStatusId = new Guid();
            
            //Act
            var response = await _orderService.UpdateOrderStatusAsync(orderId, nonExistentStatusId);
            
            //Assert
            Assert.AreEqual(response.Result, UpdateOrderStatusResult.StatusNotFound);
            Assert.Null(response.Order);
        }
        
        [Test]
        public async Task GetOrderByIdAsync_ReturnsOrderWithCorrectTotals()
        {
            // Arrange
            var orderId1 = Guid.NewGuid();
            await AddOrder(orderId1, 2, _orderStatusCreatedId);

            // Act
            var order = await _orderService.GetOrderByIdAsync(orderId1);

            // Assert
            Assert.AreEqual(1.6m, order.TotalCost);
            Assert.AreEqual(1.8m, order.TotalPrice);
        }
        
        //------------------------------------------------------//
        
        // CreateOrder endpoint tests
        
        [Test]
        public async Task CreateOrderAsync_ValidRequest_CreatesOrderSuccessfully()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = 2
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.Success, response.Result);
            Assert.NotNull(response.Order);
            Assert.AreEqual(new Guid(request.StatusId), response.Order.StatusId);
            Assert.AreEqual(new Guid(request.ResellerId), response.Order.ResellerId);
            Assert.AreEqual(new Guid(request.CustomerId), response.Order.CustomerId);
            Assert.AreEqual(1, response.Order.Items.Count());
            
            var orderItem = response.Order.Items.First();
            Assert.AreEqual(new Guid(_orderProductEmailId), orderItem.ProductId);
            Assert.AreEqual(new Guid(_orderServiceEmailId), orderItem.ServiceId);
            Assert.AreEqual(2, orderItem.Quantity);
        }

        [Test]
        public async Task CreateOrderAsync_ValidRequestWithMultipleItems_CreatesOrderSuccessfully()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = 3
                    },
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = 1
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.Success, response.Result);
            Assert.NotNull(response.Order);
            Assert.AreEqual(2, response.Order.Items.Count());
            
            var firstItem = response.Order.Items.First();
            Assert.AreEqual(1, firstItem.Quantity);
            
            var secondItem = response.Order.Items.Skip(1).First();
            Assert.AreEqual(3, secondItem.Quantity);
        }

        [Test]
        public async Task CreateOrderAsync_MultipleItemsWithSameProductAndService_CreatesOrderSuccessfully()
        {
            // Arrange - This test specifically validates that multiple items can share the same product and service
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId, // Same product
                        ServiceId = _orderServiceEmailId, // Same service
                        Quantity = 2
                    },
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId, // Same product
                        ServiceId = _orderServiceEmailId, // Same service
                        Quantity = 5
                    },
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId, // Same product
                        ServiceId = _orderServiceEmailId, // Same service
                        Quantity = 1
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.Success, response.Result);
            Assert.NotNull(response.Order);
            Assert.AreEqual(3, response.Order.Items.Count());
            
            // Verify all items have the same product and service
            foreach (var item in response.Order.Items)
            {
                Assert.AreEqual(new Guid(_orderProductEmailId), item.ProductId);
                Assert.AreEqual(new Guid(_orderServiceEmailId), item.ServiceId);
            }
            
            // Verify quantities are correct
            var quantities = response.Order.Items.Select(i => i.Quantity).OrderBy(q => q).ToList();
            Assert.AreEqual(1, quantities[0]);
            Assert.AreEqual(2, quantities[1]);
            Assert.AreEqual(5, quantities[2]);
        }

        [Test]
        public async Task CreateOrderAsync_InvalidStatusId_ReturnsStatusNotFound()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = Guid.NewGuid().ToByteArray(), // Non-existent status
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = 1
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.StatusNotFound, response.Result);
            Assert.Null(response.Order);
        }

        [Test]
        public async Task CreateOrderAsync_InvalidProductId_ReturnsProductNotFound()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = Guid.NewGuid().ToByteArray(), // Non-existent product
                        ServiceId = _orderServiceEmailId,
                        Quantity = 1
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.ProductNotFound, response.Result);
            Assert.Null(response.Order);
        }

        [Test]
        public async Task CreateOrderAsync_InvalidServiceId_ReturnsServiceNotFound()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = Guid.NewGuid().ToByteArray(), // Non-existent service
                        Quantity = 1
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.ServiceNotFound, response.Result);
            Assert.Null(response.Order);
        }

        [Test]
        public async Task CreateOrderAsync_EmptyItemsList_ReturnsNoItem()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>() // Empty items list
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.NoItems, response.Result);
            Assert.Null(response.Order);
        }

        [Test]
        public async Task CreateOrderAsync_ZeroQuantity_ReturnsWrongQuantity()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = 0 // Invalid quantity
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.WrongQuantity, response.Result);
            Assert.Null(response.Order);
        }

        [Test]
        public async Task CreateOrderAsync_NegativeQuantity_ReturnsWrongQuantity()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = -1 // Invalid quantity
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.WrongQuantity, response.Result);
            Assert.Null(response.Order);
        }

        [Test]
        public async Task CreateOrderAsync_ValidRequest_CalculatesCorrectTotals()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = 5
                    }
                }
            };

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            // Assert
            Assert.AreEqual(CreateOrderResult.Success, response.Result);
            Assert.NotNull(response.Order);
            
            Assert.AreEqual(4.0m, response.Order.TotalCost);
            Assert.AreEqual(4.5m, response.Order.TotalPrice);
        }

        [Test]
        public async Task CreateOrderAsync_ValidRequest_SetsCorrectCreatedDate()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                StatusId = _orderStatusCreatedId,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = _orderProductEmailId,
                        ServiceId = _orderServiceEmailId,
                        Quantity = 1
                    }
                }
            };

            var beforeCreation = DateTime.UtcNow;

            // Act
            var response = await _orderService.CreateOrderAsync(request);

            var afterCreation = DateTime.UtcNow;

            // Assert
            Assert.AreEqual(CreateOrderResult.Success, response.Result);
            Assert.NotNull(response.Order);
            Assert.GreaterOrEqual(response.Order.CreatedDate, beforeCreation);
            Assert.LessOrEqual(response.Order.CreatedDate, afterCreation);
        }

        //------------------------------------------------------//
        
        // Monthly Profit Calculation Tests

        [Test]
        public async Task CalculateMonthlyProfit_WithSpecificYearAndMonth_ReturnsCorrectProfit()
        {
            // Arrange
            var targetYear = 2023;
            var targetMonth = 6;
            var orderId1 = Guid.NewGuid();
            var orderId2 = Guid.NewGuid();

            await AddOrderWithDate(orderId1, 2, _orderStatusDeliveredId, new DateTime(targetYear, targetMonth, 15));
            await AddOrderWithDate(orderId2, 3, _orderStatusDeliveredId, new DateTime(targetYear, targetMonth, 20));

            // Act
            var profit = await _orderService.CalculateMonthlyProfit(targetYear, targetMonth);

            // Assert
            Assert.AreEqual(0.5m, profit);
        }

        [Test]
        public async Task CalculateMonthlyProfit_OrdersInDifferentMonths_OnlyCountsTargetMonth()
        {
            // Arrange
            var targetYear = 2023;
            var targetMonth = 6;
            var orderId1 = Guid.NewGuid();
            var orderId2 = Guid.NewGuid();
            var orderId3 = Guid.NewGuid();

            await AddOrderWithDate(orderId1, 2, _orderStatusDeliveredId, new DateTime(targetYear, targetMonth, 15));
            await AddOrderWithDate(orderId2, 3, _orderStatusDeliveredId, new DateTime(targetYear, targetMonth, 20));

            await AddOrderWithDate(orderId3, 5, _orderStatusDeliveredId, new DateTime(targetYear, targetMonth + 1, 1));

            // Act
            var profit = await _orderService.CalculateMonthlyProfit(targetYear, targetMonth);

            // Assert
            Assert.AreEqual(0.5m, profit);
        }

        [Test]
        public async Task CalculateMonthlyProfit_EdgeCaseFirstDayOfMonth_IncludesOrder()
        {
            // Arrange
            var targetYear = 2023;
            var targetMonth = 6;
            var orderId = Guid.NewGuid();

            await AddOrderWithDate(orderId, 2, _orderStatusDeliveredId, new DateTime(targetYear, targetMonth, 1));

            // Act
            var profit = await _orderService.CalculateMonthlyProfit(targetYear, targetMonth);

            // Assert
            Assert.AreEqual(0.2m, profit);
        }

        [Test]
        public async Task CalculateMonthlyProfit_EdgeCaseLastDayOfMonth_IncludesOrder()
        {
            // Arrange
            var targetYear = 2023;
            var targetMonth = 6;
            var orderId = Guid.NewGuid();
            var lastDayOfMonth = new DateTime(targetYear, targetMonth, 1).AddMonths(1).AddDays(-1);

            await AddOrderWithDate(orderId, 2, _orderStatusDeliveredId, lastDayOfMonth);

            // Act
            var profit = await _orderService.CalculateMonthlyProfit(targetYear, targetMonth);

            // Assert
            Assert.AreEqual(0.2m, profit);
        }

        //------------------------------------------------------//
        
        private async Task AddOrder(Guid orderId, int quantity, byte[] orderStatus)
        {
            var orderIdBytes = orderId.ToByteArray();
            _orderContext.Order.Add(new Data.Entities.Order
            {
                Id = orderIdBytes,
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                CreatedDate = DateTime.Now,
                StatusId = orderStatus,
            });

            _orderContext.OrderItem.Add(new OrderItem
            {
                Id = Guid.NewGuid().ToByteArray(),
                OrderId = orderIdBytes,
                ServiceId = _orderServiceEmailId,
                ProductId = _orderProductEmailId,
                Quantity = quantity
            });

            await _orderContext.SaveChangesAsync();
        }

        private async Task AddOrderWithDate(Guid orderId, int quantity, byte[] orderStatus, DateTime createdDate)
        {
            var orderIdBytes = orderId.ToByteArray();
            _orderContext.Order.Add(new Data.Entities.Order
            {
                Id = orderIdBytes,
                ResellerId = Guid.NewGuid().ToByteArray(),
                CustomerId = Guid.NewGuid().ToByteArray(),
                CreatedDate = createdDate,
                StatusId = orderStatus,
            });

            _orderContext.OrderItem.Add(new OrderItem
            {
                Id = Guid.NewGuid().ToByteArray(),
                OrderId = orderIdBytes,
                ServiceId = _orderServiceEmailId,
                ProductId = _orderProductEmailId,
                Quantity = quantity
            });

            await _orderContext.SaveChangesAsync();
        }

        private async Task AddReferenceDataAsync(OrderContext orderContext)
        {
            orderContext.OrderStatus.Add(new OrderStatus
            {
                Id = _orderStatusCreatedId,
                Name = "Created",
            });

            orderContext.OrderStatus.Add(new OrderStatus
            {
                Id = _orderStatusDeliveredId,
                Name = "Delivered",
            });

            orderContext.OrderService.Add(new Data.Entities.OrderService
            {
                Id = _orderServiceEmailId,
                Name = "Email"
            });

            orderContext.OrderProduct.Add(new OrderProduct
            {
                Id = _orderProductEmailId,
                Name = "100GB Mailbox",
                UnitCost = 0.8m,
                UnitPrice = 0.9m,
                ServiceId = _orderServiceEmailId
            });

            await orderContext.SaveChangesAsync();
        }
    }
}