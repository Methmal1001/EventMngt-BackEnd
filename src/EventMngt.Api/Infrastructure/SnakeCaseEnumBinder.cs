using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EventMngt.Api.Infrastructure;

/// <summary>Lets query strings use the same enum spelling as JSON: ?status=pending_review (also PendingReview or pendingreview).</summary>
public sealed class SnakeCaseEnumBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        return type.IsEnum ? new SnakeCaseEnumBinder(type) : null;
    }
}

public sealed class SnakeCaseEnumBinder(Type enumType) : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        var raw = context.ValueProvider.GetValue(context.ModelName).FirstValue;
        if (string.IsNullOrWhiteSpace(raw)) return Task.CompletedTask;
        if (Enum.TryParse(enumType, raw.Replace("_", string.Empty), ignoreCase: true, out var value) && Enum.IsDefined(enumType, value!))
            context.Result = ModelBindingResult.Success(value);
        else
            context.ModelState.TryAddModelError(context.ModelName, $"'{raw}' is not a valid value. Allowed: {string.Join(", ", Enum.GetNames(enumType).Select(ToSnake))}.");
        return Task.CompletedTask;
    }

    private static string ToSnake(string name) => string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
}
