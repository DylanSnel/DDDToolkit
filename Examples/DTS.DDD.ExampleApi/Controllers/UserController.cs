using DTS.DDD.Exceptions;
using DTS.DDD.ExampleApi.Context;
using DTS.DDD.ExampleApi.Domain.ProductAggregate;
using DTS.DDD.ExampleApi.Domain.ProductAggregate.ValueObjects;
using DTS.DDD.ExampleApi.Domain.UserAggregate;
using DTS.DDD.ExampleApi.Domain.UserAggregate.Entities;
using DTS.DDD.ExampleApi.Domain.UserAggregate.ValueObjects;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using DTS.DDD.ExampleApi.Users.ChangeUserEmail;
using DTS.DDD.Mediator;
using DTS.DDD.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DTS.DDD.ExampleApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController(ExampleContext context) : ControllerBase
{
    /// <summary>
    /// Creates a product and a user with one order. Saving the user raises UserCreated and OrderPlaced,
    /// which the interceptor dispatches through Mediator before the rows are written (see Program.cs),
    /// and sets User.Version to 1.
    /// </summary>
    [HttpPost(Name = "CreateUser")]
    public async Task<IActionResult> Post(CancellationToken cancellationToken)
    {
        var product = new Product(ProductId.Create())
        {
            Name = "Test",
            Price = 10,
        };
        context.Products.Add(product);

        var user = new User(UserId.Create(), new PersonName("John", "Doe"), EmailAddress.Create("johndoe@gmail.com"));
        user.AddOrder(new Order(OrderId.Create(), [product.Id, ProductId.Create()]));
        context.Users.Add(user);

        await context.SaveChangesAsync(cancellationToken);

        return CreatedAtRoute("GetUser", new { id = user.Id.ToString() }, new { id = user.Id.ToString(), version = user.Version });
    }

    /// <summary>Loads a user by id; the id is accepted with or without its prefix (USER_...).</summary>
    [HttpGet("{id}", Name = "GetUser")]
    public async Task<IActionResult> Get(string id, CancellationToken cancellationToken)
    {
        if (!UserId.TryParse(id, out var userId))
        {
            return BadRequest($"'{id}' is not a valid user id.");
        }

        var user = await context.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return Ok(new
        {
            id = user.Id.ToString(),
            name = user.Name.FullName,
            email = user.Email?.Value,
            version = user.Version,
            orders = user.Orders.Select(o => new { id = o.Id.ToString(), products = o.Products.Select(p => p.ToString()), o.PlacedAt }),
        });
    }

    /// <summary>
    /// Changes the address of a user through <see cref="ChangeUserEmailCommand"/>. The handler returns a
    /// <c>Result&lt;User&gt;</c>. An invalid address returns 400 with the failures. An unknown user returns
    /// 404. Every other error returns 400 with its code and message.
    /// </summary>
    [HttpPut("{id}/email", Name = "ChangeEmail")]
    public async Task<IActionResult> ChangeEmail(string id, [FromBody] string email, [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        if (!UserId.TryParse(id, out var userId))
        {
            return BadRequest($"'{id}' is not a valid user id.");
        }

        var result = await sender.Send(new ChangeUserEmailCommand(userId, email), cancellationToken);
        if (result.IsSuccess)
        {
            return Ok(new { id = result.Value.Id.ToString(), email = result.Value.Email?.Value });
        }

        return result.Error.Kind() switch
        {
            ErrorKind.NotFound => NotFound(),
            _ => BadRequest(new { result.Error.Code, result.Error.Message, failures = result.Error is InvalidError invalid ? invalid.Failures : [] }),
        };
    }

    /// <summary>
    /// Adds an order to an existing user. Saving bumps User.Version; a concurrent change of the same
    /// user surfaces as a ConcurrencyConflictException, translated here into 409 Conflict.
    /// </summary>
    [HttpPost("{id}/orders", Name = "PlaceOrder")]
    public async Task<IActionResult> PlaceOrder(string id, CancellationToken cancellationToken)
    {
        if (!UserId.TryParse(id, out var userId))
        {
            return BadRequest($"'{id}' is not a valid user id.");
        }

        var user = await context.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        user.AddOrder(new Order(OrderId.Create(), [ProductId.Create()]));

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException exception)
        {
            return Conflict(exception.Message);
        }

        return Ok(new { id = user.Id.ToString(), version = user.Version, orders = user.Orders.Count });
    }
}
