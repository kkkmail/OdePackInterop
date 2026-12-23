open System

open OdePackInteropFSharpTest
open Softellect.OdePackInterop
open Softellect.OdePackInterop.Sets
open Softellect.OdePackInterop.SolverDescriptors
open OdePackInteropFSharpTest.OdeTestRunner

[<EntryPoint>]
[<ElevationBoundary(nameof IoBoundary, "the process entry point: argv in, exit code out, per the .NET contract")>]
let main (argv : string[]) : int =

    let usage i =
        let s =
            "Allowed command line parameters are:\n" +
            $"    Zero command line parameters - default values of the number of pairs: {defaultNumberOfPairs.value} " +
            $"and make non-negative: {defaultNegativeValueTreatment.makeNonNegativeText} will be used.\n" +
            $"    One command line parameter - specify an integer value for the number of pairs.\n" +
            $"    Two command line parameters - specify an integer value for the number of pairs " +
            $"and an integer: 0 (false) or 1 (true) for make non-negative parameter."

        if i then printfn "Invalid command line parameters.\n"
        printfn $"{s}"


    let n() =
        match Int32.TryParse argv.[0] with
        | true, n -> NumberOfPairs n
        | false, _ ->
            usage true
            defaultNumberOfPairs

    let p() =
        match Int32.TryParse argv.[1] with
        | true, n when n = 0  -> NegativeAsIs
        | true, n when n = 1  -> NegativeAsZero
        | _ ->
            usage true
            NegativeAsZero

    let np =
        match argv.Length with
        | 0 ->
            usage false
            Some (defaultNumberOfPairs, defaultNegativeValueTreatment)
        | 1 -> Some (n(), defaultNegativeValueTreatment)
        | 2 -> Some (n(), p())
        | _ ->
            usage true
            None

    match np with
    | Some (n, p) ->
        printfn $"Using number of pairs: {n.value}, make non-negative: {p.makeNonNegativeText}."
        let f() = p.createInterop()
        let neq = n.numberOfEquations

        let output (r : SolverResult) (e : TimeSpan) : unit =
            let elapsed = ElapsedTime e
            outputResult r elapsed

        // !!! The solver must be run completely in C# !!!
        // If run in F#, then it results in: System.InvalidProgramException: Common Language Runtime detected an invalid program.
        // This is probably due to the fact that it is an unsafe code and in C# the whole execution block is wrapped into unsafe {}.
        // However, there is no unsafe in F# and this is what could be causing the exception above.
        // Method OdeSolver.RunFSharp was written explicitly for F# because of this issue.
        // Using F# fixed can't help here because there is nothing to "fix".
        OdeSolver.RunFSharp((fun() -> f()), SolverType.Bdf.value, CorrectorIteratorType.ChordWithDiagonalJacobian.value, startTime.value, endTime.value, neq.initialValues.value, (fun r e -> output r e))
        OdeSolver.RunFSharp((fun() -> f()), SolverType.Adams.value, CorrectorIteratorType.ChordWithDiagonalJacobian.value, startTime.value, endTime.value, neq.initialValues.value, (fun r e -> output r e))
        OdeSolver.RunFSharp((fun() -> f()), SolverType.Bdf.value, CorrectorIteratorType.Functional.value, startTime.value, endTime.value, neq.initialValues.value, (fun r e -> output r e))
        OdeSolver.RunFSharp((fun() -> f()), SolverType.Adams.value, CorrectorIteratorType.Functional.value, startTime.value, endTime.value, neq.initialValues.value, (fun r e -> output r e))
    | None -> ()

    0
