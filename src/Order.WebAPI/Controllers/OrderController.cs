using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Order.Service;
using System;
using System.Linq;
using System.Threading.Tasks;
using Order.Data.Entities;
using Order.Model.DTOs;
using Order.Model.DTOs.Requests;
using Order.Model.DTOs.Responses;

namespace OrderService.WebAPI.Controllers
{
    [ApiController]
    [Route("orders")]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> Get()
        {
            var orders = await _orderService.GetOrdersAsync();
            return Ok(orders);
        }

        [HttpGet("{orderId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetOrderById(Guid orderId)
        {
            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order != null)
            {
                return Ok(order);
            }
            else
            {
                return NotFound();
            }
        }

        [HttpGet("status/{statusId}")]
        [ProducesResponseType((StatusCodes.Status200OK))]
        public async Task<IActionResult> GetOrdersByStatus(Guid statusId)
        {
            var orders = await _orderService.GetOrdersByStatusAsync(statusId);
            return Ok(orders);
        }

        [HttpPut("{orderId}/status")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateOrderStatus(Guid orderId, [FromBody] Guid statusId)
        {
            var response = await _orderService.UpdateOrderStatusAsync(orderId, statusId);

            return response.Result switch
            {
                UpdateOrderStatusResult.Success => Ok(response.Order),
                UpdateOrderStatusResult.OrderNotFound => NotFound("Order not found."),
                UpdateOrderStatusResult.StatusNotFound => BadRequest("Invalid status"),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
        {
            var response = await _orderService.CreateOrderAsync(request);

            return response.Result switch
            {
                CreateOrderResult.Success => Ok(response.Order),
                CreateOrderResult.ProductNotFound => BadRequest("Invalid product ID."),
                CreateOrderResult.ServiceNotFound => BadRequest("Invalid Service ID."),
                CreateOrderResult.StatusNotFound => BadRequest("Invalid status ID."),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }

        [HttpGet("profit/monthly/{year}/{month}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetMonthlyProfit(int year, int month)
        {
            if (year < 1900 || year > 2100)
                return BadRequest("Invalid year. Must be between 1900 and 2100.");

            if (month < 1 || month > 12)
                return BadRequest("Invalid month. Must be between 1 and 12.");

            var profit = await _orderService.CalculateMonthlyProfit(year, month);
            var date = new DateTime(year, month, 1);
            
            var response = new MonthlyProfitResponse
            {
                Year = year,
                Month = month,
                Profit = profit,
                MonthName = date.ToString("MMMM")
            };

            return Ok(response);
        }
    }
}