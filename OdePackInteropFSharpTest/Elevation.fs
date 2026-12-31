namespace OdePackInteropFSharpTest

open System

// The mark the elevation analyzers match by full name, as .elevation-analyzers.json names it. Copied from
// Softellect.Sys (Sys/Elevation.fs), so that this program takes no dependency on Softellect.


/// The kinds of genuine elevation boundary. An attribute site writes `nameof IoBoundary`, never a string.
type ElevationBoundaryKind =
    /// Files, the console and the process entry point.
    | IoBoundary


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
