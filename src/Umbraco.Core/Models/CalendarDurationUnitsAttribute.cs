using System.ComponentModel.DataAnnotations;

namespace Umbraco.Cms.Core.Models;

/// <summary>
///     Validates that a <see cref="CalendarDuration" />, or a string containing one, only uses the allowed units.
/// </summary>
/// <remarks>Units that are zero are ignored, so a zero duration is always valid. A <c>null</c> value is valid too.</remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class CalendarDurationUnitsAttribute : ValidationAttribute
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="CalendarDurationUnitsAttribute" /> class.
    /// </summary>
    /// <param name="allowedUnits">The units that are allowed.</param>
    public CalendarDurationUnitsAttribute(CalendarDurationUnits allowedUnits)
        : base(() => "The field {0} must be an ISO 8601 duration that only uses these units: {1}.")
        => AllowedUnits = allowedUnits;

    /// <summary>Gets the units that are allowed.</summary>
    public CalendarDurationUnits AllowedUnits { get; }

    /// <inheritdoc />
    public override bool IsValid(object? value) => value switch
    {
        null => true,
        CalendarDuration duration => duration.HasOnly(AllowedUnits),
        string text => CalendarDuration.TryParse(text, AllowedUnits, out _),
        _ => false,
    };

    /// <inheritdoc />
    public override string FormatErrorMessage(string name)
        => string.Format(System.Globalization.CultureInfo.CurrentCulture, ErrorMessageString, name, AllowedUnits);
}
