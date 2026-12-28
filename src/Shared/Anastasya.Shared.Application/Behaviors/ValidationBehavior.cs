using System.Text.Json;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;
using FluentValidation;

namespace Anastasya.Shared.Application.Behaviors;

// Reports every invalid field at once. The domain still enforces its own rules: this only makes the answer friendlier
internal sealed class ValidationBehavior<TCommand, TResponse> : ICommandPipelineBehavior<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
    where TResponse : Result, IFailureFactory<TResponse>
{
    private readonly IEnumerable<IValidator<TCommand>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TCommand>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TCommand command,
        CommandHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var fields = new Dictionary<string, string[]>();
        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(command, cancellationToken);
            foreach (var group in result.Errors.GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName)))
            {
                fields[group.Key] = group.Select(e => e.ErrorMessage).ToArray();
            }
        }

        return fields.Count == 0 ? await next() : TResponse.Failure(Error.InvalidFields(fields));
    }
}
