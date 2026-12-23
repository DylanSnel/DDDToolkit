# Open a pull request branch in Visual Studio

The workflow `.github/workflows/VisualStudioLink.yml` adds a line with two links to the end of the body of every pull
request. Another repository gets the same links with a copy of the workflow.

- The Visual Studio link checks out the branch of the pull request in a clone on a Windows PC and opens the solution in
  Visual Studio.
- The VS Code link opens the clone in VS Code, checks out the pull request and shows its description, comments and
  changes. See "VS Code link".

The Visual Studio link takes three steps:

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

## VS Code link

The VS Code link uses the extension [GitHub Pull Requests][extension] (`github.vscode-pull-request-github`). The link
takes three steps:

1. The pull request links to
   `https://dylanstechstack.github.io/DDDToolkit/open-in-vs-code/?repo=<owner>/<name>&pr=<number>`. The source of
   that page is `website/static/open-in-vs-code/index.html`.
2. The page forwards to `dts-vs://code?repo=<owner>/<name>&pr=<number>`. The browser asks once whether it may open the
   link.
3. `Open-InVisualStudio.ps1` finds the clone in the same way as for Visual Studio and runs `code <clone>`. The script
   waits 3 seconds when VS Code runs, and 15 seconds when VS Code has to start. Then the script opens
   `vscode://github.vscode-pull-request-github/checkout-pull-request?uri=https://github.com/<owner>/<name>/pull/<number>`.
4. The script waits 2 seconds and opens the link `open-pull-request-webview` of the extension with the same `uri`.
   That link opens the description, the comments and the files of the pull request in an editor tab.

The extension shows a dialog that offers to check out the pull request. When you confirm, the extension checks out
the branch and shows the pull request in the sidebar. VS Code needs the extension, signed in with a GitHub account
that can read the repository. An organization that requires single sign-on (SSO) also needs SSO access for the token of
VS Code. Sign in at `https://github.com/orgs/<organization>/sso`, sign out of GitHub in VS Code and sign in again.

The page also shows the link of the extension without `dts-vs`. With that link, the extension takes the folder that
VS Code has open with the repository, or a folder that the Git extension of VS Code opened before. When the Git
extension has no such folder, the extension offers to clone the repository. The script in step 3 opens the clone
first, so the link through `dts-vs` does not depend on these folders.

[extension]: https://marketplace.visualstudio.com/items?itemName=GitHub.vscode-pull-request-github
