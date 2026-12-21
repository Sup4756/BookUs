param([Parameter(Mandatory=$true)][string]$SettingsPath,[Parameter(Mandatory=$true)][string]$ContextPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Data
$settings=Get-Content -LiteralPath $SettingsPath -Raw|ConvertFrom-Json
if($settings.database -notmatch '^BookUs_ApiSmoke_[A-Za-z0-9_]+$'){throw 'Only isolated smoke DB is permitted.'}
$context=Get-Content -LiteralPath $ContextPath -Raw|ConvertFrom-Json
$connection=New-Object System.Data.SqlClient.SqlConnection("Server=(localdb)\MSSQLLocalDB;Database=$($settings.database);Trusted_Connection=True;TrustServerCertificate=True")
try{
    $connection.Open();$command=$connection.CreateCommand();$command.CommandText='SELECT COUNT(*) FROM ApiRefreshTokens r JOIN ApiSessions s ON s.Id=r.SessionId WHERE s.UserId=@user AND s.Id<>@excluded AND r.UsedAt IS NOT NULL'
    [void]$command.Parameters.AddWithValue('@user',[string]$context.userId);[void]$command.Parameters.AddWithValue('@excluded',[string]$context.excludeSid)
    $rotated=[int]$command.ExecuteScalar();$command.CommandText='SELECT COUNT(*) FROM ApiSessions WHERE UserId=@user AND Id<>@excluded AND RevokedAt IS NULL'
    @{frontendRotatedRefreshTokens=$rotated;frontendActiveSessions=[int]$command.ExecuteScalar()}|ConvertTo-Json -Compress
}finally{$connection.Dispose()}
