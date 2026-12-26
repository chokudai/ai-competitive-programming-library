#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/.."
dotnet run --project tests -c Release
temp=$(mktemp -d)
trap 'rm -rf "$temp"' EXIT
sed '/<ItemGroup>/,/<\/ItemGroup>/d' tests/Tests.csproj > "$temp/Example.csproj"
check_example() {
    local name="$1"
    shift
    local sources=()
    for class in "$@"; do sources+=("snippets/$class.cs"); done
    sed -n '1p;2,$ { /^\/\/ Source:/,$p; }' "examples/$name.cs" | tail -n +2 > "$temp/embedded.txt"
    cat "${sources[@]}" | diff - "$temp/embedded.txt"
    cp "examples/$name.cs" "$temp/Program.cs"
    dotnet build "$temp/Example.csproj" -c Release --nologo
}
check_example Beam BeamSearch
dll="$temp/bin/Release/net9.0/Example.dll"
test "$(printf '2 2 2\n1 2\n3 4\n' | dotnet "$dll")" = '2 3'
sed -i 's/const BeamSearch.Mode Mode = BeamSearch.Mode.Tree;/const BeamSearch.Mode Mode = BeamSearch.Mode.Copy;/' "$temp/Program.cs"
dotnet build "$temp/Example.csproj" -c Release --nologo
test "$(printf '2 2 2\n1 2\n3 4\n' | dotnet "$dll")" = '2 3'
check_example Anneal Annealing SearchTimer AhcRandom TwoOpt RouteOrder
test "$(printf '4\n0 0\n1 1\n0 1\n1 0\n' | dotnet "$dll")" != '0 1 2 3'
sed -i "s/Closed = true/Closed = false/;s/Start = -1, End = -1/Start = 3, End = 0/;s/Before = \[\]/Before = [(2, 1)]/;s/LimitMs = 1800/LimitMs = 50/" "$temp/Program.cs"
dotnet build "$temp/Example.csproj" -c Release --nologo
test "$(printf '4\n0 0\n1 1\n0 1\n1 0\n' | dotnet "$dll")" = "3 2 1 0"
echo 'Examples passed'
