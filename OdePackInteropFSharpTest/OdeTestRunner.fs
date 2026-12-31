namespace OdePackInteropFSharpTest

open System
open System.Diagnostics

#nowarn "9"

open Microsoft.FSharp.NativeInterop
open Softellect.OdePackInterop
open Softellect.OdePackInterop.Sets
open Softellect.OdePackInterop.SolverDescriptors

module OdeTestRunner =

    /// The values of all variables, one array of doubles, as the native solver takes them.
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


    /// A state vector in the memory of the native solver, as the DLSODE callback receives it.
    [<Struct>]
    type private NativeStateVector =
        | NativeStateVector of nativeptr<double>

        member this.value = let (NativeStateVector v) = this in v

        member this.read (neq : NumberOfEquations) : StateVector =
            let x = this.value
            StateVector [| for i in 0.. neq.value - 1 -> NativePtr.get x i |]

        member this.readNonNegative (neq : NumberOfEquations) : StateVector =
            let x = this.value
            StateVector [| for i in 0.. neq.value - 1 -> max 0.0 (NativePtr.get x i) |]


    /// The memory of the native solver that the DLSODE callback writes the derivative of the state into.
    [<Struct>]
    type private NativeDerivativeVector =
        | NativeDerivativeVector of nativeptr<double>

        member this.value = let (NativeDerivativeVector v) = this in v
        member this.write (i : int) (v : double) : unit = NativePtr.set this.value i v


    let private f (state : StateVector, derivative : NativeDerivativeVector) : unit =
        let y = state.value
        let numberOfPairs = (y.Length / 2) - 1
        let fwdCoeff = fwdCoeff.value
        let bkwCoeff = bkwCoeff.value
        let s i v = derivative.write i v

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
            | NegativeAsZero ->
                Interop.F(fun n _ y dy ->
                    let neq = NumberOfEquations n
                    let state = NativeStateVector y
                    let derivative = NativeDerivativeVector dy
                    f (state.readNonNegative neq, derivative))
            | NegativeAsIs ->
                Interop.F(fun n _ y dy ->
                    let neq = NumberOfEquations n
                    let state = NativeStateVector y
                    let derivative = NativeDerivativeVector dy
                    f (state.read neq, derivative))


    let outputResult (r : SolverResult) (e : ElapsedTime) : unit =
        let n = if r.NumberOfEquations <= 1001 then r.NumberOfEquations else 100
        printfn $"At t = {r.EndTime:N2}\n    Total = {r.X |> Array.sum}"

        let s = r.X |> Array.take n |> Array.mapi(fun i e -> $"    y[{i}] = {e}") |> String.concat "\n"
        printfn $"{s}"

        let steps = if r.Steps > 0 then $"{r.Steps:N0}" else "<unknown>"
        printfn $"No. steps = {steps}, No. f-s = {r.FuncCalls:N0}, No. J-s = {r.JacobianCalls:N0}"

        printfn $"Elapsed: {e.value}\n\n"
