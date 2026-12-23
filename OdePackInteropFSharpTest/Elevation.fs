namespace OdePackInteropFSharpTest

open System

// The marks the elevation analyzers match by full name, as .elevation-analyzers.json names them. Copied from
// Softellect.Sys (Sys/Elevation.fs), so that this program takes no dependency on Softellect.


/// The kinds of genuine elevation boundary. An attribute site writes `nameof IoBoundary`, never a string.
type ElevationBoundaryKind =
    /// Files, the console and the process entry point.
    | IoBoundary

    /// Low-level interop shapes.
    | InteropBoundary


/// Marks a declaration where a bare primitive is legitimate because it is really read or written there.
///
///   kind   - always `nameof <Case>` of `ElevationBoundaryKind`.
///   reason - why this boundary is legitimate; must not be empty.
[<AttributeUsage(AttributeTargets.Class ||| AttributeTargets.Method ||| AttributeTargets.Property, AllowMultiple = false)>]
type ElevationBoundaryAttribute(kind : string, reason : string) =
    inherit Attribute()

    /// The `nameof` of an ElevationBoundaryKind case.
    member this.Kind = kind

    /// Why this boundary is legitimate.
    member this.Reason = reason


/// Declares a numeric carrier: a type that holds primitives on purpose because they are its numbers.
///
///   reason - why this type carries primitives; must not be empty.
[<AttributeUsage(AttributeTargets.Class ||| AttributeTargets.Struct, AllowMultiple = false)>]
type NumericCarrierAttribute(reason : string) =
    inherit Attribute()

    /// Why this type carries primitives.
    member this.Reason = reason
