# Run ONCE on your own Windows computer. Creates the release key outside the repository
# and stores it as GitHub Actions secrets (needs the GitHub CLI, "gh auth login").
param([string]$Dir = "$HOME\afinner-signing")
$ErrorActionPreference = 'Stop'

$keytool = (Get-Command keytool -ErrorAction SilentlyContinue).Source
if (-not $keytool) {
    $keytool = Get-ChildItem "$env:JAVA_HOME\bin\keytool.exe", "$env:ProgramFiles\Android\openjdk\*\bin\keytool.exe",
        "$env:ProgramFiles\Microsoft\jdk*\bin\keytool.exe" -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $keytool) { throw 'keytool not found: install a JDK (21).' }

# .NET file APIs need a full path.
$Dir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Dir)
$keystore = Join-Path $Dir 'afinner-release.keystore'
if (Test-Path $keystore) { throw "$keystore already exists. Never replace a release key." }
New-Item -ItemType Directory -Force $Dir | Out-Null

$bytes = New-Object byte[] 24
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$env:AFINNER_PASS = [Convert]::ToBase64String($bytes).Replace('+', 'A').Replace('/', 'B')
& $keytool -genkeypair -keystore $keystore -storetype PKCS12 -alias afinner -keyalg RSA -keysize 4096 `
    -validity 10000 -dname 'CN=A-Finner' '-storepass:env' AFINNER_PASS '-keypass:env' AFINNER_PASS
if ($LASTEXITCODE -ne 0) { throw 'keytool failed.' }

$base64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($keystore))
# WriteAllText takes (path, text) with no parameter guessing, and adds no newline or BOM.
[IO.File]::WriteAllText((Join-Path $Dir 'password.txt'), $env:AFINNER_PASS)
[IO.File]::WriteAllText((Join-Path $Dir 'keystore.base64.txt'), $base64)

$signedIn = $false
if (Get-Command gh -ErrorAction SilentlyContinue) {
    $ErrorActionPreference = 'Continue'
    gh auth status | Out-Null
    $signedIn = $LASTEXITCODE -eq 0
    $ErrorActionPreference = 'Stop'
}
if ($signedIn) {
    gh secret set ANDROID_KEYSTORE_BASE64 --body $base64
    if ($LASTEXITCODE -ne 0) { throw 'gh failed. Add the secrets by hand from the files in the folder.' }
    gh secret set ANDROID_KEYSTORE_PASSWORD --body $env:AFINNER_PASS
    if ($LASTEXITCODE -ne 0) { throw 'gh failed. Add the secrets by hand from the files in the folder.' }
    Write-Host 'GitHub secrets set.'
} else {
    Write-Host "Add ANDROID_KEYSTORE_BASE64 and ANDROID_KEYSTORE_PASSWORD in GitHub > Settings > Secrets and variables > Actions, using the files in $Dir."
}
Remove-Item Env:AFINNER_PASS
Write-Host "BACK UP $Dir somewhere safe. Without this key you cannot update installed apps."
