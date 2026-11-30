[CmdletBinding(DefaultParameterSetName = 'Sign')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Initialize')][switch]$Initialize,
    [Parameter(Mandatory, ParameterSetName = 'Sign')][string]$Executable,
    [Parameter(Mandatory, ParameterSetName = 'Sign')][uri]$DownloadUrl,
    [Parameter(Mandatory, ParameterSetName = 'Sign')][string]$ManifestPath
)

$ErrorActionPreference = 'Stop'
$publicPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'assets/update-public.xml'
$csp = New-Object Security.Cryptography.CspParameters(24)
$csp.KeyContainerName = 'NOX.CrosshairPro.Release.Signing'
if ($Initialize) {
    if (Test-Path -LiteralPath $publicPath) { throw 'A chave pública já foi criada para este projeto.' }
    $csp.Flags = [Security.Cryptography.CspProviderFlags]::UseNonExportableKey
} else {
    $csp.Flags = [Security.Cryptography.CspProviderFlags]::UseExistingKey
}

$key = New-Object Security.Cryptography.RSACryptoServiceProvider(3072, $csp)
$utf8 = New-Object Text.UTF8Encoding($false)
try {
    if ($Initialize) {
        [IO.File]::WriteAllText($publicPath, $key.ToXmlString($false), $utf8)
        Write-Output 'Chave pública criada. A chave privada está no perfil criptográfico do Windows.'
        return
    }

    if ($key.ToXmlString($false) -cne [IO.File]::ReadAllText($publicPath)) {
        throw 'A chave de assinatura deste computador não corresponde à chave pública embarcada.'
    }

    if (!$DownloadUrl.IsAbsoluteUri -or $DownloadUrl.Scheme -ne 'https' -or $DownloadUrl.UserInfo -or $DownloadUrl.Fragment) {
        throw 'Informe uma URL HTTPS direta para o executável.'
    }

    $exe = (Get-Item -LiteralPath $Executable).FullName
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($info.ProductName -ne 'NOX Crosshair Pro' -or $info.FileMajorPart -lt 1) {
        throw 'Selecione o executável compilado do NOX Crosshair Pro.'
    }
    $version = '{0}.{1}' -f $info.FileMajorPart,$info.FileMinorPart
    $hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    $nl = [string][char]10
    $payload = @($version, $DownloadUrl.AbsoluteUri, $hash) -join $nl
    $signature = $key.SignData($utf8.GetBytes($payload), [Security.Cryptography.CryptoConfig]::MapNameToOID('SHA256'))
    $destination = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ManifestPath)
    [IO.File]::WriteAllText($destination, ($payload + $nl + [Convert]::ToBase64String($signature) + $nl), $utf8)
    Write-Output $destination
} finally {
    $key.Dispose()
}