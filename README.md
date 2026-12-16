# Folder Size Explorer

Folder Size Explorer is a lightweight Windows desktop app for finding what is
using space inside a folder. Choose a directory to scan, then browse its folder
tree or rank subfolders and files by size.

The scanner works locally and does not modify scanned files. Sizes are calculated
from file lengths (logical sizes), not the amount of disk space allocated by the
filesystem.

## Features

- Browse for a folder or enter a path directly.
- View total size, file and folder counts, skipped items, and scan progress.
- Explore a folder tree and see the selected folder's immediate subfolders and
  files.
- View all subfolders or all files, sorted largest first, with size and
  percentage-of-total columns.
- Cancel an in-progress scan.
- Skip inaccessible entries and file or folder links instead of following links
  or stopping the entire scan.
- Open a listed file's location in File Explorer.
- Accept a folder path as a command-line argument and scan it on launch.

## Requirements

- Windows
- .NET Framework 4 runtime

## Run

Run the included `FolderSizeExplorer.exe`, or build the app from source as
described below. You can optionally pass a folder path to start scanning it
immediately:

```powershell
.\FolderSizeExplorer.exe "C:\Users\you\Documents"
```

In the app, type or paste a path and select **Scan**, or choose **Browse...**.
The keyboard shortcuts are:

| Shortcut | Action |
| --- | --- |
| `F5` | Start a scan |
| `Esc` | Cancel a scan |
| `Ctrl+1` | Show the folder tree |
| `Ctrl+2` | Show largest folders |
| `Ctrl+3` | Show all files |

## Build

The project uses the C# compiler included with .NET Framework and has no
third-party package dependencies. From the project directory, run:

```powershell
.\build.cmd
```

The script builds `FolderSizeExplorer.exe` from `src\` and copies
`app.config` to the executable's runtime configuration file. A Git Bash build
script is also available as `build.sh`; it requires `cygpath` and a Windows
.NET Framework compiler.

## Run scanner tests

`tests\ScannerTests.cs` is a standalone console test harness. In PowerShell,
compile it with the application sources and run it:

```powershell
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $compiler)) {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}

& $compiler -nologo -target:exe -main:FolderSizeExplorer.ScannerTests `
    -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll `
    -out:"$env:TEMP\FolderSizeExplorer.ScannerTests.exe" `
    src\*.cs tests\ScannerTests.cs
if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed."
}

& "$env:TEMP\FolderSizeExplorer.ScannerTests.exe"
```

The tests cover folder and file totals, sorting, path normalization, size and
percentage formatting, cancellation, invalid paths, and link handling when the
environment permits creating a junction.

## Notes

Windows may deny access to some directories. Those entries are skipped and
reported in the results; the app does not elevate privileges automatically.
Reparse points (including directory links) are not followed, which prevents
cycles and duplicate traversal.

## License

No license file is currently included.
