[CmdletBinding()]
param(
    [ValidatePattern('^demo_(admin|merch|seller)_[1-4]$')]
    [string] $Login = 'demo_admin_1',
    [string] $MySqlExe = 'mysql.exe',
    [string] $MySqlUser = 'root',
    [string] $Server = 'localhost',
    [ValidateRange(1, 65535)]
    [int] $Port = 3306
)

$ErrorActionPreference = 'Stop'
$password = Read-Host "New application password for $Login" -AsSecureString
if ($password.Length -lt 8 -or $password.Length -gt 64) {
    throw 'The password must contain 8 to 64 characters.'
}

$salt = [byte[]]::new(16)
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    $random.GetBytes($salt)
} finally {
    $random.Dispose()
}

$credential = [System.Management.Automation.PSCredential]::new($Login, $password)
$iterations = 100000
$derivation = [System.Security.Cryptography.Rfc2898DeriveBytes]::new(
    $credential.GetNetworkCredential().Password,
    $salt,
    $iterations,
    [System.Security.Cryptography.HashAlgorithmName]::SHA256
)
try {
    $saltText = [Convert]::ToBase64String($salt)
    $keyText = [Convert]::ToBase64String($derivation.GetBytes(32))
    $hash = "$iterations.$saltText.$keyText"
} finally {
    $derivation.Dispose()
}

$statement = "UPDATE users SET password_hash = '$hash' WHERE login = '$Login'; SELECT ROW_COUNT();"
$updated = & $MySqlExe --host=$Server --port=$Port --user=$MySqlUser --password --database=souvenir_shop --batch --skip-column-names --execute=$statement
if ($LASTEXITCODE -ne 0) {
    throw "mysql exited with code $LASTEXITCODE."
}
if ($updated -ne '1') {
    throw "Application user $Login was not found. Import souvenir_shop.sql first."
}
Write-Output "Application password set for $Login."
