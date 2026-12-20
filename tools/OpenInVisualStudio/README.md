# Open a pull request branch in Visual Studio

The workflow `.github/workflows/VisualStudioLink.yml` adds a link to the end of the body of every pull request. Another
repository gets the same link with a copy of the workflow. The link checks out the branch of the pull request in a clone on a Windows PC and opens the solution in Visual Studio.

The link takes three steps:

1. GitHub removes links with a scheme other than `http` and `https` from a pull request. The pull request therefore
   links to `https://dylanstechstack.github.io/DDDToolkit/open-in-visual-studio/?repo=<owner>/<name>&branch=<branch>`.
   The source of that page is `website/static/open-in-visual-studio/index.html`.
2. The page forwards to `dts-vs://open?repo=<owner>/<name>&branch=<branch>`. The browser asks once whether it may open
   the link.
3. Windows starts `Open-InVisualStudio.ps1` for `dts-vs`. The script finds the clone, fetches and checks out the branch,
   updates the submodules and opens the `.slnx` or `.sln` in the root of the clone.

## Install

Run in Windows PowerShell, from this folder:

```powershell
.\Install-OpenInVisualStudio.ps1 -Roots 'E:\Repos'
```

- `-Roots` takes one or more folders. The script looks for a clone in each folder and two levels below it, for example
  `E:\Repos\Owner\Repository`. A clone matches when its `remote.origin.url` is `https://github.com/<owner>/<name>`.
- The installer copies the script to `%LOCALAPPDATA%\DtsOpenInVisualStudio` and writes the scheme to
  `HKEY_CURRENT_USER\Software\Classes\dts-vs`. It needs no administrator.
- Run the installer again after a change to `Open-InVisualStudio.ps1`.
- `.\Install-OpenInVisualStudio.ps1 -Uninstall` removes the scheme and the folder.

## What the script does and does not do

- The script uses a clone that exists. It does not clone a repository.
- The script stops with a message when a tracked file has uncommitted changes and another branch is checked out.
  Untracked files do not stop it. On the branch of the link, the script keeps the changes and skips the fast-forward.
- The script fast-forwards a local branch to `origin/<branch>`. It stops when the local branch has commits that the
  remote branch does not have.
- The script does not start a second Visual Studio when a Visual Studio window title starts with the solution name.
  Visual Studio reloads the solution after the checkout.
- The script accepts a repository name with letters, digits, `-`, `.` and `_` only, and a branch name with those
  characters and `/`. A link with other characters stops the script, so a link on another web page cannot pass options
  to git.
