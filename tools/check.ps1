# Everything about a change that needs no thinking: cleanup, nesting, build, tests. Prints only the results.
#   pwsh tools/check.ps1             nesting, build and tests
#   pwsh tools/check.ps1 -Cleanup    the cleanup of the changed files before them
# The build does not copy the mod into the game. The tests are only on Timo's PC (docs/tests).
param([switch]$Cleanup)

Set-Location (Join-Path $PSScriptRoot '..')
$failed = @()

if ($Cleanup) {
	pwsh tools/cleanup.ps1
	if ($LASTEXITCODE -ne 0) { $failed += 'cleanup' }
}

python tools/nesting.py
if ($LASTEXITCODE -ne 0) { $failed += 'nesting' }

$build = dotnet build AuthorTimeHunting.csproj -c Debug -p:SkipZeepkistDeploy=true -v q 2>&1

if ($LASTEXITCODE -ne 0) {
	$build | Select-String ' error ' | Sort-Object -Unique | ForEach-Object { Write-Output "$_" }
	Write-Output 'FAIL build, so no tests'
	exit 1
}

Write-Output 'ok   build'

if (Test-Path docs/tests/run.ps1) {
	pwsh docs/tests/run.ps1
	if ($LASTEXITCODE -ne 0) { $failed += 'tests' }
}

Write-Output ($failed ? "FAIL $($failed -join ', ')" : 'ok   everything')
exit $failed.Count
