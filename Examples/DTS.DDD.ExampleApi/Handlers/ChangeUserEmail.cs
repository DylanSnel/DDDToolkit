using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.ExampleApi.Context;
using DTS.DDD.ExampleApi.Domain.UserAggregate;
using DTS.DDD.ExampleApi.Domain.UserAggregate.ValueObjects;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using DTS.DDD.Mediator;
using DTS.DDD.Results;
using DTS.DDD.Validation;
using Microsoft.EntityFrameworkCore;

namespace DTS.DDD.ExampleApi.Handlers;

public sealed partial record ChangeUserEmailCommand(UserId User, [MaskEmail] string Email) : IResultCommand<User>;

/// <summary>
/// A request handler that returns a <see cref="Result{T}"/>. <c>ToValidResult()</c> returns the
/// <c>Validation.Value-Invalid</c> error for an invalid address, so the handler throws nothing for bad input.
/// </summary>
public sealed class ChangeUserEmailHandler(ExampleContext context) : IResultCommandHandler<ChangeUserEmailCommand, User>
{
    public async ValueTask<Result<User>> Handle(ChangeUserEmailCommand command, CancellationToken cancellationToken)
    {
        var email = EmailAddress.Create(command.Email).ToValidResult();
        if (!email.TryGetValue(out var address))
        {
            return email.Error;
        }

        var user = await context.Users.SingleOrDefaultAsync(u => u.Id == command.User, cancellationToken);
        if (user is null)
        {
            return new NotFound<User>(command.User);
        }

        user.ChangeEmail(address);
        await context.SaveChangesAsync(cancellationToken);
        return user;
    }
}
