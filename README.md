Kendiniz build almak için: Rar'ı klasöre çıkartıp klasörün içinde bir powershell başlatın. Powershell'e bu kodu yazmanız yeterli.

& "$env:USERPROFILE\.dotnet\dotnet.exe" build -c Debug


Build şuraya çıkarılmış olacak: bin>Debug>net8.0-windows>win-x64

////////////////////////////////////////////////////////////////////

To build it yourself: Extract the RAR file to a folder and launch PowerShell from within that folder. Simply enter the following code into PowerShell.

& ”$env:USERPROFILE\.dotnet\dotnet.exe“ build -c Debug


The build will be moved here: bin>Debug>net8.0-windows>win-x64
