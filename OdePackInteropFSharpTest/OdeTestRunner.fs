namespace OdePackInteropFSharpTest

open System
open System.Diagnostics

#nowarn "9"

open Microsoft.FSharp.NativeInterop
open Softellect.OdePackInterop
open Softellect.OdePackInterop.Sets
open Softellect.OdePackInterop.SolverDescriptors

module OdeTestRunner =

    [<NumericCarrier("the values of all variables, handed to the native solver as one array of doubles")>]
    type StateVector =
        | StateVector of float[]

        member this.value = let (StateVector v) = this in v


    type NumberOfEquations =
        | NumberOfEquations of int

        member this.value = let (NumberOfEquations v) = this in v

        member this.initialValues : StateVector =
            StateVector [| for i in 0 .. this.value - 1 -> if i = 0 then 10.0 else 0.0 |]


    /// The number of reversible reactions y[2i] <-> y[2i + 1] + y[2i + 2] in the chain.
    type NumberOfPairs =
        | NumberOfPairs of int

        member this.value = let (NumberOfPairs v) = this in v
        member this.numberOfEquations : NumberOfEquations = NumberOfEquations (2 * this.value + 1)


    /// What the derivative does with the values that the solver drove below zero.
    type NegativeValueTreatment =
        | NegativeAsZero
        | NegativeAsIs

        /// The answer to "make non-negative" as the program prints it.
        member this.makeNonNegativeText : string =
            match this with
            | NegativeAsZero -> "True"
            | NegativeAsIs -> "False"


    type RateCoefficient =
        | RateCoefficient of float

        member this.value = let (RateCoefficient v) = this in v


    type SolverTime =
        | SolverTime of float

        member this.value = let (SolverTime v) = this in v


    /// The wall clock time that one run of the solver took.
    type ElapsedTime =
        | ElapsedTime of TimeSpan

        member this.value = let (ElapsedTime v) = this in v


    let defaultNumberOfPairs = NumberOfPairs 50_000
    let defaultNegativeValueTreatment = NegativeAsZero
    let fwdCoeff = RateCoefficient 1.0
    let bkwCoeff = RateCoefficient 0.1
    let startTime = SolverTime 0.0
    let endTime = SolverTime 1.0e06


    type SolverType =
        | Adams
        | Bdf

        member t.value =
            match t with
            | Adams -> 1
            | Bdf -> 2


    type CorrectorIteratorType =
        | Functional
        | ChordWithDiagonalJacobian

        member t.value =
            match t with
            | Functional -> 0
            | ChordWithDiagonalJacobian -> 3


    [<ElevationBoundary(nameof InteropBoundary, "reads the native state vector the DLSODE callback receives")>]
    let private readState (neq : int) (x : nativeptr<double>) : float[] =
        [| for i in 0.. neq - 1 -> NativePtr.get x i |]


    [<ElevationBoundary(nameof InteropBoundary, "reads the native state vector the DLSODE callback receives")>]
    let private readNonNegativeState (neq : int) (x : nativeptr<double>) : float[] =
        [| for i in 0.. neq - 1 -> max 0.0 (NativePtr.get x i) |]


    let private f (y : float[], dx : nativeptr<double>) : unit =
        let numberOfPairs = (y.Length / 2) - 1
        let fwdCoeff = fwdCoeff.value
        let bkwCoeff = bkwCoeff.value
        let s i v = NativePtr.set dx i v

        s 0 (2.0 * (-fwdCoeff * y.[0] + bkwCoeff * y.[1] * y.[2]))
        s 1 (fwdCoeff * y.[0] - bkwCoeff * y.[1] * y.[2])

        for i in 1 .. numberOfPairs do
            s (2 * i) (fwdCoeff * y.[2 * i - 2] - bkwCoeff * y.[2 * i - 1] * y.[2 * i] + 2.0 * (-fwdCoeff * y.[2 * i] + bkwCoeff * y.[2 * i + 1] * y.[2 * i + 2]))
            s (2 * i + 1) (fwdCoeff * y.[2 * i] - bkwCoeff * y.[2 * i + 1] * y.[2 * i + 2])

        s (2 * numberOfPairs + 2) (fwdCoeff * y.[2 * numberOfPairs] - bkwCoeff * y.[2 * numberOfPairs + 1] * y.[2 * numberOfPairs + 2])


    type NegativeValueTreatment with

        /// A new callback for the native solver on every call.
        member this.createInterop () : Interop.F =
            match this with
            | NegativeAsZero -> Interop.F(fun n _ y dy -> f(readNonNegativeState n y, dy))
            | NegativeAsIs -> Interop.F(fun n _ y dy -> f(readState n y, dy))


    let outputResult (r : SolverResult) (e : ElapsedTime) : unit =
        let n = if r.NumberOfEquations <= 1001 then r.NumberOfEquations else 100
        printfn $"At t = {r.EndTime:N2}\n    Total = {r.X |> Array.sum}"

        let s = r.X |> Array.take n |> Array.mapi(fun i e -> $"    y[{i}] = {e}") |> String.concat "\n"
        printfn $"{s}"

        let steps = if r.Steps > 0 then $"{r.Steps:N0}" else "<unknown>"
        printfn $"No. steps = {steps}, No. f-s = {r.FuncCalls:N0}, No. J-s = {r.JacobianCalls:N0}"

        printfn $"Elapsed: {e.value}\n\n"
