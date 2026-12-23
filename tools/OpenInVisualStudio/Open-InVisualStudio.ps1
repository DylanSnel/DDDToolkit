# Opens a branch of a GitHub repository in Visual Studio, or a pull request in VS Code, in a clone that already exists
# on this PC. Windows starts this script for two forms of link:
# - dts-vs://open?repo=<owner>/<name>&branch=<branch> opens the branch in Visual Studio.
# - dts-vs://code?repo=<owner>/<name>&pr=<number> opens the clone in VS Code and then the pull request, through the
#   extension GitHub Pull Requests.
# Install-OpenInVisualStudio.ps1 registers the scheme dts-vs for the current Windows user.
#
# For a Visual Studio link the script:
# 1. finds the clone below the folders in roots.txt whose remote origin is https://github.com/<owner>/<name>.
#    With more than one such clone, the clone in the folder <owner>\<name> wins, then a clone in a folder <name>,
#    then any other clone.
# 2. stops when the clone has uncommitted changes and another branch is checked out,
# 3. fetches the branch, checks it out and fast-forwards it, and updates the submodules,
# 4. opens the solution in the root of the clone, unless a Visual Studio window shows that solution already.
#
# The script runs in Windows PowerShell 5.1 and in PowerShell 7.

param(
    [Parameter(Mandatory = $true)][string] $Link,
    # Prints the steps and changes nothing. Used by the tests.
    [switch] $WhatIf
)

$ErrorActionPreference = 'Stop'

function Stop-WithMessage([string] $Message) {
    Write-Host ''
    Write-Host $Message -ForegroundColor Red
    if (-not $WhatIf) { Read-Host 'Press Enter to close' | Out-Null }
    exit 1
}

function Invoke-Git([string] $Clone, [string[]] $Arguments) {
    Write-Host "git $($Arguments -join ' ')" -ForegroundColor DarkGray
    if ($WhatIf) { return }
    & git -C $Clone @Arguments
    if ($LASTEXITCODE -ne 0) { Stop-WithMessage "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE." }
}

# Reads the query of the link. System.Web is not loaded in every PowerShell, so the script splits the query itself.
function Read-Query([string] $Text) {
    $values = @{}
    $query = ($Text -split '\?', 2)[1]
    if (-not $query) { return $values }
    foreach ($pair in $query -split '&') {
        $parts = $pair -split '=', 2
        if ($parts.Count -eq 2) {
            $values[[Uri]::UnescapeDataString($parts[0])] = [Uri]::UnescapeDataString($parts[1].Replace('+', ' '))
        }
    }
    return $values
}

if (-not $Link.StartsWith('dts-vs://', [StringComparison]::OrdinalIgnoreCase)) {
    Stop-WithMessage "The link does not start with dts-vs://: $Link"
}

$action = ($Link.Substring('dts-vs://'.Length) -split '[/?]', 2)[0].ToLowerInvariant()
if ($action -notin 'open', 'code') { Stop-WithMessage "The link has no known action (open or code): $Link" }

$query = Read-Query $Link
$repository = $query['repo']
$branch = $query['branch']
$pullRequest = $query['pr']

# The pattern allows the characters of a GitHub owner and repository name only.
if ($repository -notmatch '^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$') { Stop-WithMessage "The repository '$repository' is not valid." }
if ($action -eq 'code') {
    if ($pullRequest -notmatch '^[1-9][0-9]{0,8}$') {
        Stop-WithMessage "The pull request number '$pullRequest' is not valid."
    }
    Write-Host "Open pull request $pullRequest of $repository in VS Code" -ForegroundColor Cyan
} else {
    # A branch name with only these characters and no leading '-' cannot become an option of git.
    if ($branch -notmatch '^[A-Za-z0-9._][A-Za-z0-9._/-]*$' -or $branch.Contains('..')) {
        Stop-WithMessage "The branch '$branch' is not valid."
    }
    Write-Host "Open $repository on branch $branch" -ForegroundColor Cyan
}

$settingsFolder = $PSScriptRoot
$rootsFile = Join-Path $settingsFolder 'roots.txt'
if (-not (Test-Path $rootsFile)) { Stop-WithMessage "$rootsFile is missing. Run Install-OpenInVisualStudio.ps1 again." }
$roots = Get-Content $rootsFile | Where-Object { $_.Trim() -ne '' }

function ConvertTo-RepositoryKey([string] $Url) {
    return $Url.Trim().TrimEnd('/') -replace '\.git$', '' -replace '^git@github\.com:', 'https://github.com/'
}

$wanted = "https://github.com/$repository".ToLowerInvariant()
$owner, $name = $repository.Split('/')
# More than one clone can have the same origin, for example E:\Repos\Owner\Repository and E:\Repos\Repository-review.
# The script takes the clone in the folder <owner>\<name> first, then a clone in a folder <name>, then any other clone.
# A tie goes to the clone below the root that comes first in roots.txt.
$found = @()
$rootIndex = 0
foreach ($root in $roots) {
    if (Test-Path $root) {
        # A clone sits in a root or one or two folders below it, for example E:\Repos\Owner\Repository.
        $candidates = @(Get-Item $root) + @(Get-ChildItem $root -Directory -Depth 1 -ErrorAction SilentlyContinue)
        foreach ($folder in $candidates) {
            if (-not (Test-Path (Join-Path $folder.FullName '.git'))) { continue }
            $origin = & git -C $folder.FullName config --get remote.origin.url 2>$null
            if ($LASTEXITCODE -ne 0 -or (ConvertTo-RepositoryKey $origin).ToLowerInvariant() -ne $wanted) { continue }
            $rank = 2
            if ($folder.Name -ieq $name) {
                $rank = 1
                if ($folder.Parent -and $folder.Parent.Name -ieq $owner) { $rank = 0 }
            }
            $found += [pscustomobject]@{ Path = $folder.FullName; Rank = $rank; Root = $rootIndex }
        }
    }
    $rootIndex++
}
$clone = ($found | Sort-Object Rank, Root, Path | Select-Object -First 1).Path
if (-not $clone) { Stop-WithMessage "No clone of $repository found below: $($roots -join ', ')." }
Write-Host "Clone: $clone"

if ($action -eq 'code') {
    # The extension checks out a pull request only in a folder that a VS Code window has open. The script opens the
    # clone first, so the extension does not depend on the folders that VS Code has opened before.
    $code = (Get-Command code -ErrorAction SilentlyContinue).Source
    if (-not $code -and $env:LOCALAPPDATA) { $code = Join-Path $env:LOCALAPPDATA 'Programs\Microsoft VS Code\bin\code.cmd' }
    if (-not $code -or -not (Test-Path $code)) { Stop-WithMessage 'VS Code was not found. Install VS Code or add code to PATH.' }
    # A VS Code that is not running needs time to start and to load the repository before it takes the link.
    $running = [bool](Get-Process Code -ErrorAction SilentlyContinue)
    $wait = if ($running) { 3 } else { 15 }
    $uri = [Uri]::EscapeDataString("https://github.com/$repository/pull/$pullRequest")
    $checkoutLink = "vscode://github.vscode-pull-request-github/checkout-pull-request?uri=$uri"
    # The checkout link only checks out the branch. The webview link opens the description, the comments and the
    # files of the pull request in an editor tab.
    $webviewLink = "vscode://github.vscode-pull-request-github/open-pull-request-webview?uri=$uri"
    Write-Host "Start $code $clone"
    Write-Host "Wait $wait seconds, then open $checkoutLink"
    Write-Host "Wait 2 seconds, then open $webviewLink"
    if (-not $WhatIf) {
        & $code $clone
        Start-Sleep -Seconds $wait
        Start-Process $checkoutLink
        Start-Sleep -Seconds 2
        Start-Process $webviewLink
        Start-Sleep -Seconds 2
    }
    exit 0
}

$current = "$(& git -C $clone branch --show-current)".Trim()
$changes = & git -C $clone status --porcelain --untracked-files=no
if ($changes -and $current -ne $branch) {
    Write-Host ($changes -join [Environment]::NewLine)
    Stop-WithMessage "The clone has uncommitted changes on branch '$current'. Commit or stash them, and open the link again."
}

Invoke-Git $clone @('fetch', 'origin', "+refs/heads/${branch}:refs/remotes/origin/${branch}")

& git -C $clone show-ref --verify --quiet "refs/heads/$branch"
$exists = $LASTEXITCODE -eq 0
if ($current -eq $branch) {
    if (-not $changes) { Invoke-Git $clone @('merge', '--ff-only', "origin/$branch") }
} elseif ($exists) {
    Invoke-Git $clone @('switch', $branch)
    Invoke-Git $clone @('merge', '--ff-only', "origin/$branch")
} else {
    Invoke-Git $clone @('switch', '--create', $branch, '--track', "origin/$branch")
}

if (Test-Path (Join-Path $clone '.gitmodules')) {
    Invoke-Git $clone @('submodule', 'update', '--init', '--recursive')
}

$solution = Get-ChildItem $clone -File | Where-Object { $_.Extension -in '.slnx', '.sln' } | Sort-Object Extension -Descending | Select-Object -First 1
$target = if ($solution) { $solution.FullName } else { $clone }
$title = if ($solution) { $solution.BaseName } else { Split-Path $clone -Leaf }

# Visual Studio shows the solution name at the start of its window title. An open Visual Studio reloads the
# solution after the checkout, so the script does not start a second one.
$open = Get-Process devenv -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like "$title*" }
if ($open) {
    Write-Host "Visual Studio has $title open already. It shows branch $branch after the reload."
    if (-not $WhatIf) { Start-Sleep -Seconds 3 }
    exit 0
}

$devenv = $null
$programFiles = ${env:ProgramFiles(x86)}
$vswhere = if ($programFiles) { Join-Path $programFiles 'Microsoft Visual Studio\Installer\vswhere.exe' }
if ($vswhere -and (Test-Path $vswhere)) { $devenv = & $vswhere -latest -prerelease -property productPath }
if (-not $devenv) { Stop-WithMessage 'vswhere.exe found no Visual Studio.' }

Write-Host "Start $devenv $target"
if (-not $WhatIf) {
    Start-Process -FilePath $devenv -ArgumentList "`"$target`""
    Start-Sleep -Seconds 3
}
