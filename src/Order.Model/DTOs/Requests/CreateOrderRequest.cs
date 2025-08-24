using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Order.Model.DTOs.Requests;

public class CreateOrderRequest
{
    [Required]
    public byte[] ResellerId { get; set; }
    
    [Required]
    public byte[] CustomerId { get; set; }
    
    [Required]
    public byte[] StatusId { get; set; }
    
    [Required]
    [MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; set; }
}

public class CreateOrderItemRequest
{
    [Required]
    public byte[] ProductId { get; set; }
    
    [Required]
    public byte[] ServiceId { get; set; }
    
    [Range(1,int.MaxValue)] 
    public int Quantity { get; set; }
}