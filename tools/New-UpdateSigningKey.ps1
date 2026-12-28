param(
    [Parameter(Mandatory = $true)]
    [string]$KeyDirectory
)

$ErrorActionPreference = "Stop"
$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..")).TrimEnd("\")
$keyDirectoryFullPath = [System.IO.Path]::GetFullPath($KeyDirectory).TrimEnd("\")
if ($keyDirectoryFullPath.StartsWith("$repositoryRoot\", [System.StringComparison]::OrdinalIgnoreCase) -or
    $keyDirectoryFullPath.Equals($repositoryRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "秘密鍵の保存先にはリポジトリ外のディレクトリを指定してください。"
}
if (Test-Path -LiteralPath $keyDirectoryFullPath) {
    throw "指定した鍵ディレクトリは既に存在します。"
}

New-Item -ItemType Directory -Path $keyDirectoryFullPath | Out-Null
$currentSid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
$directoryAcl = New-Object System.Security.AccessControl.DirectorySecurity
$directoryAcl.SetAccessRuleProtection($true, $false)
$inheritanceFlags = [System.Security.AccessControl.InheritanceFlags]::ContainerInherit -bor [System.Security.AccessControl.InheritanceFlags]::ObjectInherit
$directoryAcl.AddAccessRule(
    (New-Object System.Security.AccessControl.FileSystemAccessRule(
        $currentSid,
        [System.Security.AccessControl.FileSystemRights]::FullControl,
        $inheritanceFlags,
        [System.Security.AccessControl.PropagationFlags]::None,
        [System.Security.AccessControl.AccessControlType]::Allow
    ))
)
Set-Acl -LiteralPath $keyDirectoryFullPath -AclObject $directoryAcl

$rsa = [System.Security.Cryptography.RSA]::Create(3072)
try {
    $privateKeyPath = Join-Path $keyDirectoryFullPath "update-signing-private.pem"
    $publicKeyPath = Join-Path $keyDirectoryFullPath "update-signing-public.pem"
    [System.IO.File]::WriteAllText($privateKeyPath, $rsa.ExportPkcs8PrivateKeyPem())
    [System.IO.File]::WriteAllText($publicKeyPath, $rsa.ExportSubjectPublicKeyInfoPem())
    Write-Output "公開鍵: $publicKeyPath"
    Write-Output "秘密鍵: $privateKeyPath (リポジトリに追加しないでください)"
}
finally {
    $rsa.Dispose()
}
