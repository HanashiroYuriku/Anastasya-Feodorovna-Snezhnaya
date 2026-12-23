namespace Anastasya.Shared.Domain.Entities;

// Records already compare by value. Derive as a sealed record with a private constructor and a Create method
// that returns a Result, so an invalid value can never exist
public abstract record ValueObject;
