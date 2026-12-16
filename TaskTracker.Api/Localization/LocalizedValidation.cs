using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace TaskTracker.Api.Localization;

/// <summary>
/// Gives the validation attributes without a message of their own (Required, StringLength and so on) one in the
/// request's language. MVC and <see cref="Validator"/> each read their own copies of the attributes, so both are
/// covered: MVC's through its metadata, the other by walking the request types once at startup.
/// </summary>
public sealed class LocalizedValidation : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
            Word(attribute);
    }

    private static void Word(ValidationAttribute attribute)
    {
        if (attribute.ErrorMessage is not null || attribute.ErrorMessageResourceName is not null) return;

        var message = attribute switch
        {
            RequiredAttribute => nameof(Messages.RequiredField),
            StringLengthAttribute => nameof(Messages.StringLengthField),
            MaxLengthAttribute => nameof(Messages.MaxLengthField),
            MinLengthAttribute => nameof(Messages.MinLengthField),
            RangeAttribute => nameof(Messages.RangeField),
            EnumDataTypeAttribute => nameof(Messages.InvalidField),
            _ => null,
        };
        if (message is null) return;

        attribute.ErrorMessageResourceType = typeof(Messages);
        attribute.ErrorMessageResourceName = message;
    }

    // The instances Validator.TryValidateObject uses, for a body the server built itself (a PATCH or an import).
    private static readonly Lazy<bool> RequestTypes = new(() =>
    {
        var types = typeof(LocalizedValidation).Assembly.GetTypes().Where(t => t.IsClass && t.Namespace == "TaskTracker.Api.Dtos");
        foreach (var type in types)
            foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(type))
                foreach (var attribute in property.Attributes.OfType<ValidationAttribute>())
                    Word(attribute);
        return true;
    });

    public static void Add(MvcOptions options)
    {
        _ = RequestTypes.Value;
        options.ModelMetadataDetailsProviders.Add(new LocalizedValidation());
    }
}
