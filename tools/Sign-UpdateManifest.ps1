param(
    [Parameter(Mandatory = $true)]
    [string]$ManifestPath,

    [Parameter(Mandatory = $true)]
    [string]$PrivateKeyPath,

    [Parameter(Mandatory = $true)]
    [string]$PublicKeyPath
)

$ErrorActionPreference = "Stop"
$manifestFullPath = (Resolve-Path -LiteralPath $ManifestPath).Path
$privateKeyFullPath = (Resolve-Path -LiteralPath $PrivateKeyPath).Path
$publicKeyFullPath = (Resolve-Path -LiteralPath $PublicKeyPath).Path
$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..")).TrimEnd("\")
if ($privateKeyFullPath.StartsWith("$repositoryRoot\", [System.StringComparison]::OrdinalIgnoreCase) -or
    $privateKeyFullPath.Equals($repositoryRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "秘密鍵はリポジトリ外に保存してください。"
}
$manifestBytes = [System.IO.File]::ReadAllBytes($manifestFullPath)
if ($manifestBytes.Length -eq 0 -or $manifestBytes.Length -gt 1MB) {
    throw "アップデート定義のサイズが許容範囲外です。"
}

$rsa = [System.Security.Cryptography.RSA]::Create()
$verificationRsa = [System.Security.Cryptography.RSA]::Create()
try {
    $rsa.ImportFromPem([System.IO.File]::ReadAllText($privateKeyFullPath))
    if ($rsa.KeySize -lt 3072) {
        throw "アップデート署名鍵は3072ビット以上である必要があります。"
    }
    $verificationRsa.ImportFromPem([System.IO.File]::ReadAllText($publicKeyFullPath))
    if ($verificationRsa.KeySize -ne $rsa.KeySize) {
        throw "公開鍵と秘密鍵のサイズが一致しません。"
    }

    $signature = $rsa.SignData(
        $manifestBytes,
        [System.Security.Cryptography.HashAlgorithmName]::SHA256,
        [System.Security.Cryptography.RSASignaturePadding]::Pss
    )
    if (-not $verificationRsa.VerifyData(
        $manifestBytes,
        $signature,
        [System.Security.Cryptography.HashAlgorithmName]::SHA256,
        [System.Security.Cryptography.RSASignaturePadding]::Pss
    )) {
        throw "指定された公開鍵と秘密鍵の組み合わせが一致しません。"
    }
    [System.IO.File]::WriteAllBytes("$manifestFullPath.sig", $signature)
}
finally {
    $verificationRsa.Dispose()
    $rsa.Dispose()
}
