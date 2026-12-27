# Run locally with Windows PowerShell 5.1 / .NET Framework 4.7.2+.
# The connection string must already be configured; no passwords are written to disk.
param([string]$Username = "admin")
$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($env:YUGIOHSHOP_CONNECTION_STRING)) {
    throw "Temporarily set YUGIOHSHOP_CONNECTION_STRING first."
}
if ([string]::IsNullOrWhiteSpace($Username) -or $Username.Length -gt 100) {
    throw "Invalid username."
}
$secret = Read-Host "Choose a new local admin password (8+ characters)" -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    if ($password.Length -lt 8 -or $password.Trim() -cne $password) { throw "Use 8+ characters without surrounding whitespace." }
    $salt = New-Object byte[] 16
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($salt) } finally { $rng.Dispose() }
    $pbkdf2 = [Security.Cryptography.Rfc2898DeriveBytes]::new(
        $password, $salt, 600000, [Security.Cryptography.HashAlgorithmName]::SHA256)
    try { $hash = $pbkdf2.GetBytes(32) } finally { $pbkdf2.Dispose() }
    $encoded = 'pbkdf2-sha256$600000$' + [Convert]::ToBase64String($salt) + '$' + [Convert]::ToBase64String($hash)
    $conn = [System.Data.SqlClient.SqlConnection]::new($env:YUGIOHSHOP_CONNECTION_STRING)
    try {
        $conn.Open()
        $cmd = $conn.CreateCommand()
        try {
            $cmd.CommandText = "INSERT dbo.Users(Username, PasswordHash, Role, IsActive) VALUES(@user, @hash, N'admin', 1)"
            $null = $cmd.Parameters.Add("@user", [System.Data.SqlDbType]::NVarChar, 100)
            $cmd.Parameters["@user"].Value = $Username
            $null = $cmd.Parameters.Add("@hash", [System.Data.SqlDbType]::NVarChar, 255)
            $cmd.Parameters["@hash"].Value = $encoded
            $null = $cmd.ExecuteNonQuery()
            Write-Host "Local admin created."
        } finally { $cmd.Dispose() }
    } finally { $conn.Dispose() }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    $secret.Dispose()
    $password = $null
}
