# Publishes what is committed on dev as a beta on mod.io, live at once. Only after Timo's yes.
#   pwsh tools/beta.ps1 2.20.13 "What is new, in a few words"
#   pwsh tools/beta.ps1 2.20.13 "..." -DryRun     only says what it would do
param(
	[Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
	[Parameter(Mandatory)][string]$News,
	[switch]$DryRun
)

Set-Location (Join-Path $PSScriptRoot '..')

function Stop-With([string]$why) {
	Write-Output "FAIL $why, nothing was published"
	exit 1
}

function Invoke-Step([string[]]$command) {
	Write-Output "  $($command -join ' ')"
	if ($DryRun) { return }
	& $command[0] $command[1..($command.Count - 1)]
	if ($LASTEXITCODE -ne 0) { Write-Output "FAIL at this step, the ones above are done"; exit 1 }
}

$props = 'Directory.Build.props'
$tag = "beta-$Version"
$text = Get-Content $props -Raw
$last = [regex]::Match($text, '<MinVerVersionOverride>(.+?)</MinVerVersionOverride>').Groups[1].Value
$released = (git tag --list 'v*' --sort=-v:refname | Select-Object -First 1).TrimStart('v')

if ((git branch --show-current) -ne 'dev') { Stop-With 'not on dev' }
if (git status --porcelain) { Stop-With 'there are changes that are not committed' }
if (-not $last) { Stop-With "$props has no MinVerVersionOverride" }
if (git tag --list $tag) { Stop-With "$tag exists already" }
if ([version]$Version -le [version]$last) { Stop-With "$Version is not newer than $last" }
if ([version]$Version -ge [version]$released) { Stop-With "$Version is not below the released $released" }

pwsh tools/check.ps1
if ($LASTEXITCODE -ne 0) { Stop-With 'the check failed' }

Write-Output "$($DryRun ? 'Would do' : 'Does'):"
Write-Output "  $props says $Version instead of $last"

if (-not $DryRun) {
	[IO.File]::WriteAllText((Resolve-Path $props), $text.Replace("<MinVerVersionOverride>$last<", "<MinVerVersionOverride>$Version<"))
}

Invoke-Step git, commit, '-am', "Beta ${Version}: $News`n`nCo-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>"
Invoke-Step git, push, origin, dev
Invoke-Step git, tag, $tag
Invoke-Step git, branch, '-f', beta, $tag
Invoke-Step git, push, '--atomic', origin, beta, $tag

if ($DryRun) { exit 0 }

Start-Sleep 10
$run = gh run list --workflow beta.yml --branch $tag --limit 1 --json databaseId --jq '.[0].databaseId'
gh run watch $run --exit-status | Select-Object -Last 5
Write-Output ($LASTEXITCODE -eq 0 ? "ok   $tag is live" : "FAIL the upload, see: gh run view $run")
exit $LASTEXITCODE
