// Takes the next version of this repository, on the scheme of Softellect's slow ring (its PreBuild/IncrementBuildNumber.fsx):
// <FSharp.Core version>.<build>. The first part is derived: it is FSharpCoreImplicitPackageVersion in the root
// Directory.Build.props. The build number only goes up; nothing resets it.
//
//   rm OdePackInterop/.version-update-lock          # ask for a bump
//   dotnet fsi PreBuild/IncrementBuildNumber.fsx    # take it, before the build
//
// The script skips while the lock exists and re-creates it after bumping, so one request is one bump. It writes
// OdePackInterop/BuildInfo.ps1 and the lock, and nothing else.

open System
open System.IO
open System.Text.RegularExpressions

let repoRoot = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, ".."))
let propsPath = Path.Combine(repoRoot, "Directory.Build.props")
let mirrorPath = Path.Combine(repoRoot, "OdePackInterop", "BuildInfo.ps1")
let lockPath = Path.Combine(repoRoot, "OdePackInterop", ".version-update-lock")

let fail (message : string) : 'T =
    eprintfn $"ERROR: %s{message}"
    exit 1

/// Group 1 of the one match of `pattern` in the file, or a failure naming `what`.
let read (path : string) (pattern : string) (what : string) : string =
    let m = Regex.Match(File.ReadAllText path, pattern)
    if m.Success then m.Groups[1].Value else fail $"No {what} in {path}."

if not (fsi.CommandLineArgs |> Array.skip 1 |> Array.isEmpty) then
    fail "This script takes no arguments. Usage: dotnet fsi PreBuild/IncrementBuildNumber.fsx"
elif File.Exists lockPath then
    printfn $"{lockPath} exists, so no bump was asked for. Delete it to ask for one."
else
    let prefix = read propsPath @"<FSharpCoreImplicitPackageVersion>(\d+\.\d+\.\d+)</FSharpCoreImplicitPackageVersion>" "three-part FSharpCoreImplicitPackageVersion"
    let current = read mirrorPath "\\$global:odePackBuildNumber\\s*=\\s*\"(\\d+(?:\\.\\d+){3})\"" "four-part odePackBuildNumber"
    let next = $"{prefix}.{int (current.Split('.')[3]) + 1}"

    File.WriteAllText(mirrorPath, (File.ReadAllText mirrorPath).Replace($"\"{current}\"", $"\"{next}\""))
    File.WriteAllText(lockPath, DateTime.Now.ToString "o")
    printfn $"Version {current} -> {next}; {lockPath} re-created."
