# Runs the cleanup profile "Strict" of AuthorTimeHunting.sln.DotSettings, the same as Cleanup Code in Rider.
#   pwsh tools/cleanup.ps1          every .cs file changed since the last commit
#   pwsh tools/cleanup.ps1 -All     the whole project, takes about 9 minutes
# Needs once: dotnet tool install -g JetBrains.ReSharper.GlobalTools
param([switch]$All)

Set-Location (Join-Path $PSScriptRoot '..')

$changed = @(git diff HEAD --name-only --diff-filter=d -- '*.cs') + @(git ls-files --others --exclude-standard -- '*.cs')
$files = $All ? 'src/**.cs' : ($changed -join ';')

if (-not $files) {
	Write-Output 'Nothing to clean up.'
	exit 0
}

$sdk = Join-Path (Split-Path (Get-Command dotnet).Source) "sdk/$(dotnet --version)/MSBuild.dll"

# --no-build: a build would copy the mod into the game.
jb cleanupcode AuthorTimeHunting.slnx --profile=Strict --settings=AuthorTimeHunting.sln.DotSettings `
	"--include=$files" "--toolset-path=$sdk" --no-build --no-updates --verbosity=WARN

exit $LASTEXITCODE
