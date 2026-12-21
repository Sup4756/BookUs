param([Parameter(Mandatory=$true)][string]$SettingsPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Data
$settings=Get-Content -LiteralPath $SettingsPath -Raw|ConvertFrom-Json
if($settings.database -notmatch '^BookUs_ApiSmoke_[A-Za-z0-9_]+$'){throw 'Only isolated API smoke databases are permitted.'}
$connection=New-Object System.Data.SqlClient.SqlConnection("Server=(localdb)\MSSQLLocalDB;Database=$($settings.database);Trusted_Connection=True;TrustServerCertificate=True")
function Table([string]$sql){$c=$connection.CreateCommand();$c.CommandText=$sql;$a=New-Object System.Data.SqlClient.SqlDataAdapter($c);$t=New-Object System.Data.DataTable;[void]$a.Fill($t);return ,$t}
function Name([string]$s){return '['+$s.Replace(']',']]')+']'}
try {
    $connection.Open();$parts=@()
    $tables=Table 'SELECT s.name AS SchemaName,t.name AS TableName,t.object_id FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name'
    foreach($entry in $tables.Rows){
        $columns=Table "SELECT name FROM sys.columns WHERE object_id=$($entry.object_id) ORDER BY column_id"
        $keys=Table "SELECT c.name FROM sys.indexes i JOIN sys.index_columns ic ON i.object_id=ic.object_id AND i.index_id=ic.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.is_primary_key=1 AND i.object_id=$($entry.object_id) ORDER BY ic.key_ordinal"
        $columnSql=(@($columns.Rows)|ForEach-Object{Name $_.name}) -join ',';$keySql=(@($keys.Rows)|ForEach-Object{Name $_.name}) -join ','
        $ordering=if($keySql){' ORDER BY '+$keySql}else{''}
        $c=$connection.CreateCommand();$c.CommandText='SELECT (SELECT '+$columnSql+' FROM '+(Name $entry.SchemaName)+'.'+(Name $entry.TableName)+$ordering+' FOR JSON PATH,INCLUDE_NULL_VALUES)'
        $parts+=$entry.TableName+':'+[string]$c.ExecuteScalar()
    }
    $sha=[Security.Cryptography.SHA256]::Create()
    try {[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes(($parts -join "`n")))).Replace('-','')}finally{$sha.Dispose()}
} finally {$connection.Dispose()}
