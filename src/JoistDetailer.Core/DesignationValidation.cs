namespace JoistDetailer.Core;

public enum DesignationStatus { ReferenceDataUnavailable, IncompleteInputs, Unsupported, Valid, OutsideLimits }

public sealed record DesignationCheck(DesignationStatus Status, string Reason, string? CatalogVersion);

public interface IDesignationValidator
{
    DesignationCheck Check(JoistDefinition joist);
}

/// <summary>No engineering data is installed. Never report a design as valid.</summary>
public sealed class UnconfiguredDesignationValidator : IDesignationValidator
{
    public DesignationCheck Check(JoistDefinition joist) => new(
        DesignationStatus.ReferenceDataUnavailable,
        "The approved SJI catalogue and validation rules have not been installed.", null);
}
